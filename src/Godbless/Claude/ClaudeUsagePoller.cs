using System.Net;
using System.Net.Http.Headers;
using Godbless.Core.Claude;
using Godbless.Core.Logging;

namespace Godbless.Claude;

// statusLine verisi gelmezse (ornegin masaustu Code sekmesi) Claude Code'un giris dosyasindaki erisim
// anahtariyla kullanim adresi sorgulanir. Anahtar yalnizca okunur: yazilmaz, yenilenmez, kayda gecmez.
// Yalnizca modul gorunurken ve en fazla 5 dakikada bir sorulur.
internal sealed class ClaudeUsagePoller : IDisposable
{
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(5);
    private static readonly Uri Endpoint = new("https://api.anthropic.com/api/oauth/usage");
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private readonly RollingLog _log;
    private readonly Func<long?> _lastStatusLineMs;
    private readonly Action<ClaudeUsage?, string?> _publish;
    private readonly LogThrottle _throttle = new(TimeSpan.FromMinutes(30));
    private readonly CancellationTokenSource _cts = new();
    private readonly SemaphoreSlim _wake = new(0, 1);
    private volatile bool _active;
    private DateTimeOffset _lastFetch = DateTimeOffset.MinValue;

    public ClaudeUsagePoller(RollingLog log, Func<long?> lastStatusLineMs, Action<ClaudeUsage?, string?> publish)
    {
        _log = log;
        _lastStatusLineMs = lastStatusLineMs;
        _publish = publish;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("godbless");
        _ = Task.Run(() => LoopAsync(_cts.Token));
    }

    public static string CredentialsPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", ".credentials.json");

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
                if (_active && DateTimeOffset.UtcNow - _lastFetch >= Every) await TickAsync(ct).ConfigureAwait(false);
                await _wake.WaitAsync(TimeSpan.FromSeconds(30), ct).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // kapanis
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        _lastFetch = DateTimeOffset.UtcNow;
        // statusLine taze veri veriyorsa ag istegi yapilmaz.
        if (_lastStatusLineMs() is { } ms && DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - ms < Every.TotalMilliseconds) return;
        string json;
        try
        {
            var path = CredentialsPath;
            if (!File.Exists(path)) return; // Claude Code kurulu degil: sessiz
            var info = new FileInfo(path);
            if (info.Length > 64 * 1024) return;
            json = await File.ReadAllTextAsync(path, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }
        var cred = ClaudeUsage.ReadOAuthToken(json);
        json = "";
        if (cred is not { } c)
        {
            _publish(null, "login");
            return;
        }
        if (c.ExpiresAtMs > 0 && c.ExpiresAtMs < DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
        {
            _publish(null, "login");
            return;
        }
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, Endpoint);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", c.Token);
            req.Headers.Add("anthropic-beta", "oauth-2025-04-20");
            using var res = await _http.SendAsync(req, ct).ConfigureAwait(false);
            if (res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                _publish(null, "login");
                return;
            }
            if (!res.IsSuccessStatusCode)
            {
                if (_throttle.Allow("http", DateTimeOffset.Now)) _log.Warn($"Claude kullanimi alinamadi (HTTP {(int)res.StatusCode})");
                _publish(null, "network");
                return;
            }
            var body = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            var usage = body.Length <= 64 * 1024 ? ClaudeUsage.FromOAuthUsage(body) : null;
            if (usage is null || usage.IsEmpty)
            {
                if (_throttle.Allow("format", DateTimeOffset.Now)) _log.Warn("Claude kullanim cevabi taninmadi");
                _publish(null, "network");
                return;
            }
            _publish(usage, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            _publish(null, "network");
        }
    }
}
