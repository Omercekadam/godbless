namespace Godbless.Core.Shell;

// Arayuz (WebView2) cokerse yeniden yuklenir; ayni pencere suresi icinde maxCrashes'inci cokuste durulur.
public sealed class CrashReloadPolicy(int maxCrashes = 3, TimeSpan? window = null)
{
    private readonly TimeSpan _window = window ?? TimeSpan.FromSeconds(60);
    private readonly Queue<DateTimeOffset> _crashes = new();

    public bool ShouldReload(DateTimeOffset now)
    {
        while (_crashes.Count > 0 && now - _crashes.Peek() > _window) _crashes.Dequeue();
        _crashes.Enqueue(now);
        return _crashes.Count < maxCrashes;
    }
}
