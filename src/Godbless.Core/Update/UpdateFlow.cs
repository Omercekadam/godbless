using Godbless.Core.Bridge;

namespace Godbless.Core.Update;

// Guncellemenin geldigi yer. Supported false: kurulumla yuklenmemis kopya (gelistirme, zip).
public interface IUpdateFeed
{
    bool Supported { get; }

    string Current { get; }

    // Yeni surum varsa indirir ve surumunu dondurur; yoksa null. Indirme baslarken downloading cagrilir.
    Task<string?> FetchAsync(Action downloading);
}

// Guncelleme denetiminin durumu ve zamani. Uygulamayi kapatmaz: hazir surumu yalnizca bildirir, kurmaya
// kullanici karar verir. Tek is parcacigindan (arayuz) cagrilir.
public sealed class UpdateFlow(IUpdateFeed feed, Action<UpdateStateEvent> send, Action<string> warn, DateTimeOffset start)
{
    public static readonly TimeSpan FirstCheck = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    private DateTimeOffset _next = start + FirstCheck;
    private bool _busy;
    private bool _failureLogged;
    private string? _found;

    // Arayuz ayari bildirene kadar kapali.
    public bool Auto { get; set; }

    public string Status { get; private set; } = feed.Supported ? "idle" : "unsupported";

    public bool CanApply => Status == "ready";

    public Task TickAsync(DateTimeOffset now, bool gameMode) =>
        Auto && !gameMode && now >= _next ? CheckAsync(now) : Task.CompletedTask;

    public async Task CheckAsync(DateTimeOffset now)
    {
        if (!feed.Supported || _busy || CanApply) return;
        _busy = true;
        _next = now + Interval;
        Set("checking");
        try
        {
            _found = await feed.FetchAsync(() => Set("downloading"));
            _failureLogged = false;
            Set(_found is null ? "current" : "ready");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Ayrinti (adres, yol) kayda gecmez.
            if (!_failureLogged) warn($"Guncelleme denetlenemedi ({ex.GetType().Name})");
            _failureLogged = true;
            Set("failed");
        }
        finally
        {
            _busy = false;
        }
    }

    public void Resend() => send(new UpdateStateEvent(Status, feed.Current, CanApply ? _found : null));

    private void Set(string status)
    {
        Status = status;
        Resend();
    }
}