using System.Net;
using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Core.Media;
using Godbless.Shell;

namespace Godbless.Media;

// Calan parcanin senkron sozlerini LRCLIB'den alir. Yalnizca sozler modulu gorunurken calisir;
// lrclib.net'e yalnizca parca adi, sanatci, album ve sure gider. Sozler bellekte tutulur, diske ve kayda
// yazilmaz; kayda parca adi da gecmez.
internal sealed class LyricsService : IDisposable
{
    private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(800);
    private const int CacheSize = 30;

    private readonly IEventSink _events;
    private readonly RollingLog _log;
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private readonly LogThrottle _throttle = new(TimeSpan.FromMinutes(30));
    private readonly object _lock = new();
    private readonly Dictionary<string, LyricsResult> _cache = new(StringComparer.Ordinal);
    private readonly Queue<string> _order = new();
    private readonly CancellationTokenSource _life = new();
    private CancellationTokenSource? _pending;
    private MediaTrack? _target;
    private DateTimeOffset _targetSeen;
    private string? _failedKey;
    private DateTimeOffset _failedAt;
    private string? _sentKey;
    private volatile bool _active;

    public LyricsService(IEventSink events, RollingLog log)
    {
        _events = events;
        _log = log;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("godbless/1.0");
        _http.DefaultRequestHeaders.Add("Lrclib-Client", "godbless/1.0 (yerel masaustu paneli)");
    }

    public bool Active => _active;

    public void Subscribe(bool on)
    {
        _active = on;
        if (!on)
        {
            lock (_lock) { _pending?.Cancel(); _sentKey = null; }
            return;
        }
        MediaTrack? t;
        lock (_lock) { t = _target; _sentKey = null; }
        if (t is not null) Schedule(t, TimeSpan.Zero);
    }

    // MediaAdapter her durum gonderiminde cagirir. Hedef: calan oturum; ikisi de caliyorsa Windows'un su anki oturumu.
    // Arayuzdeki sozler modulu ayni sirayla secer.
    public void OnTrack(MediaTrack track)
    {
        if (string.IsNullOrWhiteSpace(track.Title) || string.IsNullOrWhiteSpace(track.Artist)) return;
        var now = DateTimeOffset.UtcNow;
        bool changed, schedule;
        lock (_lock)
        {
            // Baska oturum ancak daha oncelikliyse ya da hedef 10 sn'dir guncellenmiyorsa (kapanmis) hedef olur;
            // esit oncelikli iki oturum arasinda gidip gelinmez.
            if (_target is { } cur && cur.SessionId != track.SessionId && Score(track) <= Score(cur)
                && now - _targetSeen < TimeSpan.FromSeconds(10)) return;
            var prev = _target;
            _target = track;
            _targetSeen = now;
            changed = prev is null || prev.SessionId != track.SessionId || prev.Playing != track.Playing;
            // Ag hatasindan sonra ayni parca 60 sn tekrar denenmez (konum guncellemeleri sik gelir).
            schedule = track.Key != _sentKey && !(track.Key == _failedKey && now - _failedAt < TimeSpan.FromSeconds(60));
        }
        // Vurus yakalama hedefi izler (oturum ya da calma durumu degisince).
        if (changed) TargetChanged?.Invoke(track);
        if (schedule && _active) Schedule(track, Debounce);
    }

    public event Action<MediaTrack?>? TargetChanged;

    public MediaTrack? Target
    {
        get { lock (_lock) return _target; }
    }

    private static int Score(MediaTrack t) => (t.Playing ? 2 : 0) + (t.IsCurrent ? 1 : 0);

    public void OnUiReady()
    {
        MediaTrack? t;
        lock (_lock) { _sentKey = null; t = _target; }
        if (_active && t is not null) Schedule(t, TimeSpan.Zero);
    }

    private void Warn(string key, string message)
    {
        lock (_throttle) if (_throttle.Allow(key, DateTimeOffset.Now)) _log.Warn(message);
    }

    public void Dispose()
    {
        _life.Cancel();
        _http.Dispose();
    }

    private void Schedule(MediaTrack track, TimeSpan delay)
    {
        CancellationTokenSource cts;
        lock (_lock)
        {
            _pending?.Cancel();
            _pending = cts = CancellationTokenSource.CreateLinkedTokenSource(_life.Token);
            _sentKey = track.Key;
        }
        _ = Task.Run(async () =>
        {
            try
            {
                if (delay > TimeSpan.Zero) await Task.Delay(delay, cts.Token).ConfigureAwait(false);
                LyricsResult? cached;
                lock (_lock) _cache.TryGetValue(track.Key, out cached);
                if (cached is null) _events.Send("media.lyrics", new LyricsEvent(track.Title, track.Artist, "loading", null, null));
                var result = cached ?? await FetchAsync(track, cts.Token).ConfigureAwait(false);
                if (cts.IsCancellationRequested) return;
                if (cached is null && result.Status != "error") Remember(track.Key, result);
                if (result.Status == "error")
                    lock (_lock)
                    {
                        if (_sentKey == track.Key) _sentKey = null; // 60 sn sonra yeniden denensin
                        _failedKey = track.Key;
                        _failedAt = DateTimeOffset.UtcNow;
                    }
                _events.Send("media.lyrics", new LyricsEvent(track.Title, track.Artist, result.Status, result.Lines, result.Plain));
            }
            catch (OperationCanceledException)
            {
                // yeni parca ya da kapanis
            }
        });
    }

    private void Remember(string key, LyricsResult r)
    {
        lock (_lock)
        {
            if (_cache.TryAdd(key, r)) _order.Enqueue(key);
            while (_order.Count > CacheSize) _cache.Remove(_order.Dequeue());
        }
    }

    // Sirayla: albumlu tam eslesme, albumsuz, temizlenmis adla arama, ilk sanatciyla arama.
    private async Task<LyricsResult> FetchAsync(MediaTrack t, CancellationToken ct)
    {
        var album = string.IsNullOrWhiteSpace(t.Album) ? null : t.Album;
        var steps = new List<(Uri Uri, bool Search)>();
        if (album is not null) steps.Add((LrcLib.GetUri(t.Title, t.Artist, album, t.DurationMs), false));
        steps.Add((LrcLib.GetUri(t.Title, t.Artist, null, t.DurationMs), false));
        var clean = LrcLib.CleanTitle(t.Title);
        steps.Add((LrcLib.SearchUri(clean, t.Artist), true));
        var first = LrcLib.FirstArtist(t.Artist);
        if (first != t.Artist && first.Length > 0) steps.Add((LrcLib.SearchUri(clean, first), true));

        LyricsResult? plain = null;
        foreach (var (uri, search) in steps)
        {
            string? body;
            try
            {
                using var res = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                if (res.StatusCode == HttpStatusCode.NotFound) continue;
                if (!res.IsSuccessStatusCode)
                {
                    Warn("http", $"Sarki sozu alinamadi (HTTP {(int)res.StatusCode})");
                    return plain ?? LyricsResult.Error;
                }
                if (res.Content.Headers.ContentLength > LrcLib.MaxBody) continue;
                body = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                if (body.Length > LrcLib.MaxBody) continue;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                Warn("net", "Sarki sozu alinamadi (ag)");
                return plain ?? LyricsResult.Error;
            }
            var r = search ? LrcLib.FromSearch(body, t.Title, t.DurationMs) : LrcLib.FromGet(body);
            if (r is null) continue;
            if (r.Status is "ok" or "instrumental") return r;
            plain ??= r; // senkron olani aramaya devam
        }
        return plain ?? LyricsResult.None;
    }
}
