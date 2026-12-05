namespace Godbless.Core.Media;

// Medya oturumu yardimcilari. Bazi teknikler PhoneBox MediaMonitor.cs'teki yaklasimdan uyarlandi (bkz. THIRD-PARTY-NOTICES.md).
public static class MediaStatusMapper
{
    // GlobalSystemMediaTransportControlsSessionPlaybackStatus: 4 = Playing, 5 = Paused, digerleri durmus sayilir.
    public static string Map(int playbackStatus) => playbackStatus switch
    {
        4 => "playing",
        5 => "paused",
        _ => "stopped",
    };

    private static readonly (string Needle, string Name)[] KnownApps =
    [
        ("spotify", "Spotify"), ("chrome", "Chrome"), ("msedge", "Edge"), ("opera", "Opera"),
        ("firefox", "Firefox"), ("brave", "Brave"), ("zunemusic", "Medya Oynatıcı"),
    ];

    // AUMID'den okunur uygulama adi: bilinenler icin sabit ad, digerleri icin "!" oncesi ve ".exe"siz hali.
    public static string FriendlyApp(string aumid)
    {
        foreach (var (needle, name) in KnownApps)
            if (aumid.Contains(needle, StringComparison.OrdinalIgnoreCase)) return name;
        var head = aumid.Split('!')[0];
        return head.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? head[..^4] : head;
    }
}

public static class MediaTimeline
{
    // Calan parcada konum, son guncellemeden bu yana gecen sureyle ilerletilir; tarih bos ise (yil <= 2000) ilerletilmez.
    public static long PositionMs(long positionMs, DateTimeOffset lastUpdated, bool playing, long durationMs, DateTimeOffset now)
    {
        var pos = positionMs;
        if (playing && lastUpdated.Year > 2000) pos += (long)(now - lastUpdated).TotalMilliseconds;
        if (durationMs > 0) pos = Math.Min(pos, durationMs);
        return Math.Max(0, pos);
    }
}

// Spotify kapagi gec verir: parca basina en fazla maxAttempts deneme; parca degisince sifirlanir, yuklenince durur.
public sealed class ArtRetryPolicy(int maxAttempts = 8)
{
    private string? _key;
    private int _attempts;
    private bool _loaded;

    public bool ShouldTry(string trackKey)
    {
        if (trackKey != _key)
        {
            _key = trackKey;
            _attempts = 0;
            _loaded = false;
        }
        if (_loaded || _attempts >= maxAttempts) return false;
        _attempts++;
        return true;
    }

    public void Loaded(string trackKey)
    {
        if (trackKey == _key) _loaded = true;
    }
}
