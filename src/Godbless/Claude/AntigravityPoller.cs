using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using Godbless.Core.Bridge;
using Godbless.Core.Claude;
using Godbless.Core.Logging;

namespace Godbless.Claude;

// Antigravity kullanimi: calisan Antigravity'nin bu bilgisayardaki servisine sorulur (internete ve Google hesabina
// dokunulmaz). Yalnizca kullanim kartinda gorunurken, 5 dakikada bir. Kapaliyken son deger durur.
internal sealed class AntigravityPoller : IDisposable
{
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Retry = TimeSpan.FromMinutes(1);
    private static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini", "antigravity");

    // Vekil sunucu ayari yerel istegi disari tasimasin.
    private readonly HttpClient _http = new(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(10),
        MaxResponseContentBufferSize = 256 * 1024,
    };
    private readonly RollingLog _log;
    private readonly Action<AntigravityUsageEvent> _publish;
    private readonly LogThrottle _throttle = new(TimeSpan.FromHours(6));
    private readonly CancellationTokenSource _cts = new();
    private readonly SemaphoreSlim _wake = new(0, 1);
    private volatile bool _active;
    private DateTimeOffset _next = DateTimeOffset.MinValue;

    public AntigravityPoller(RollingLog log, Action<AntigravityUsageEvent> publish)
    {
        _log = log;
        _publish = publish;
        Last = new AntigravityUsageEvent(Directory.Exists(Root), [], 0, null);
        if (Last.Installed) _ = Task.Run(() => LoopAsync(_cts.Token));
    }

    public AntigravityUsageEvent Last { get; private set; }

    public void SetActive(bool on)
    {
        var was = _active;
        _active = on;
        if (on && !was && _wake.CurrentCount == 0) _wake.Release();
    }

    public void Dispose()
    {
        _cts.Cancel();
        _http.Dispose();
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                if (_active && DateTimeOffset.UtcNow >= _next)
                {
                    Last = await AskAsync(ct).ConfigureAwait(false);
                    _next = DateTimeOffset.UtcNow + (Last.Error is null ? Every : Retry);
                    _publish(Last);
                }
                // Kart gizliyken uyandirilana kadar hic calismaz.
                await _wake.WaitAsync(_active ? TimeSpan.FromSeconds(30) : Timeout.InfiniteTimeSpan, ct).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // kapanis
        }
    }

    private async Task<AntigravityUsageEvent> AskAsync(CancellationToken ct)
    {
        if (FindHub() is not { } hub) return Last with { Error = "closed" };
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{hub.Port}{AntigravityQuota.Path}")
            {
                Content = new StringContent("{}", Encoding.UTF8, new MediaTypeHeaderValue("application/json")),
            };
            req.Headers.Add("Connect-Protocol-Version", "1");
            req.Headers.Add("X-Codeium-Csrf-Token", hub.Token);
            using var res = await _http.SendAsync(req, ct).ConfigureAwait(false);
            var groups = res.IsSuccessStatusCode ? AntigravityQuota.Parse(await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false)) : null;
            if (groups is not null) return new AntigravityUsageEvent(true, groups, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), null);
            if (_throttle.Allow("format", DateTimeOffset.Now)) _log.Warn($"Antigravity kullanim cevabi taninmadi (HTTP {(int)res.StatusCode})");
            return Last with { Error = "format" };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return Last with { Error = "closed" };
        }
    }

    // En yeni bilgi dosyasi, islemi hala calisiyorsa.
    private static AntigravityHub? FindHub()
    {
        try
        {
            var dir = new DirectoryInfo(Path.Combine(Root, "daemon"));
            if (!dir.Exists) return null;
            foreach (var f in dir.GetFiles("hub_*.json").OrderByDescending(f => f.LastWriteTimeUtc).Take(5))
            {
                if (f.Length > 16 * 1024 || AntigravityHub.Parse(File.ReadAllText(f.FullName)) is not { } hub) continue;
                try
                {
                    using var p = Process.GetProcessById(hub.Pid);
                    if (!p.HasExited) return hub;
                }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    // o Antigravity kapanmis
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // okunamadi: kapali sayilir
        }
        return null;
    }
}
