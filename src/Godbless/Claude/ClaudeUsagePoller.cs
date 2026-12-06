using System.Net;
using System.Net.Http.Headers;
using Godbless.Core.Claude;
using Godbless.Core.Logging;

namespace Godbless.Claude;

// statusLine verisi gelmezse (ornegin masaustu Code sekmesi) Claude Code'un giris dosyasindaki erisim
// anahtariyla kullanim adresi sorgulanir. Anahtar yalnizca okunur: yazilmaz, yenilenmez, kayda gecmez.
// Yalnizca modul gorunurken ve en fazla 5 dakikada bir sorulur. Anahtarin suresi dolmussa
// kullanicinin claude programi penceresiz calistirilir ve yenilemeyi o yapar (LoginRefresh).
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
    private long? _lastRefreshMs;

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
        var (found, cred) = await ReadCredAsync(ct).ConfigureAwait(false);
        if (!found) return; // Claude Code kurulu degil ya da dosya okunamadi: sessiz
        if (cred is not { } c)
        {
            _publish(null, "login");
            return;
        }
        var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (c.ExpiresAtMs > 0 && c.ExpiresAtMs <= nowMs)
        {
            var renewed = await TryRefreshAsync(c.ExpiresAtMs, nowMs, ct).ConfigureAwait(false);
            if (renewed is not { } r)
            {
                _publish(null, "login");
                return;
            }
            c = r;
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

    // Found=false: dosya yok ya da okunamadi; Cred=null: dosya var ama anahtar yok.
    private static async Task<(bool Found, (string Token, long ExpiresAtMs)? Cred)> ReadCredAsync(CancellationToken ct)
    {
        string json;
        try
        {
            var path = CredentialsPath;
            if (!File.Exists(path)) return (false, null);
            if (new FileInfo(path).Length > 64 * 1024) return (false, null);
            json = await File.ReadAllTextAsync(path, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (false, null);
        }
        return (true, ClaudeUsage.ReadOAuthToken(json));
    }

    private async Task<(string Token, long ExpiresAtMs)?> TryRefreshAsync(long expiredAtMs, long nowMs, CancellationToken ct)
    {
        if (!LoginRefresh.ShouldTry(expiredAtMs, nowMs, _lastRefreshMs)) return null;
        _lastRefreshMs = nowMs;
        var exe = LoginRefresh.FindCli(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetEnvironmentVariable("PATH"),
            File.Exists);
        if (exe is null)
        {
            if (_throttle.Allow("cli", DateTimeOffset.Now)) _log.Warn("Claude girisi yenilenemedi: claude.exe bulunamadi");
            return null;
        }
        foreach (var (args, what) in new[] { (LoginRefresh.StatusArgs, "durum sorgusu"), (LoginRefresh.PingArgs, "kisa istek") })
        {
            int? code;
            try
            {
                code = await ClaudeCliRunner.RunAsync(exe, args, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
            {
                _log.Warn($"Claude girisi yenilenemedi: program baslatilamadi ({ex.GetType().Name})");
                return null;
            }
            var (_, after) = await ReadCredAsync(ct).ConfigureAwait(false);
            if (after is { } a && LoginRefresh.Refreshed(expiredAtMs, a.ExpiresAtMs, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()))
            {
                _log.Info($"Claude girisi yenilendi ({what})");
                return a;
            }
            _log.Info($"Claude girisi {what} ile yenilenmedi (cikis {code?.ToString() ?? "zaman asimi"})");
        }
        return null;
    }
}
