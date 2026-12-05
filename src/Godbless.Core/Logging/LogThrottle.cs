namespace Godbless.Core.Logging;

// Tekrarlayan hata satirlarini seyreltir: ayni anahtar en fazla "interval"de bir yazilir (inceleme M10).
public sealed class LogThrottle(TimeSpan interval)
{
    private readonly Dictionary<string, DateTimeOffset> _last = [];

    public bool Allow(string key, DateTimeOffset now)
    {
        if (_last.TryGetValue(key, out var last) && now - last < interval) return false;
        _last[key] = now;
        return true;
    }
}
