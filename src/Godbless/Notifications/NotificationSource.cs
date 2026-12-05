using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Core.Notifications;
using Godbless.Shell;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace Godbless.Notifications;

// Bildirim merkezini saniyede bir okur (paketsiz uygulamada "yeni bildirim" olayi yok; olculdu) ve farki arayuze yollar.
// Mesaj icerigi yalnizca bellekte ve kopruden gecer; kayda yazilmaz.
internal sealed class NotificationSource(KnownAumids known, IEventSink events, RollingLog log) : IDisposable
{
    public const string OwnAumid = "godbless.panel";

    private readonly NotificationDiffer _differ = new(OwnAumid);
    private readonly CancellationTokenSource _cts = new();
    private readonly Lock _lock = new();
    private readonly LogThrottle _throttle = new(TimeSpan.FromMinutes(1));
    private string _access = "unspecified";
    private bool _primed;
    private bool _uiReady;

    public void Start() => _ = Task.Run(() => LoopAsync(_cts.Token));

    public void OnUiReady()
    {
        lock (_lock)
        {
            _uiReady = true;
            events.Send("notifications.access", new NotificationsAccessEvent(_access));
            // Ilk okuma henuz olmadiysa anlik goruntu ilk okumada gonderilir.
            if (_primed) events.Send("notifications.snapshot", new NotificationsSnapshotEvent(_differ.Snapshot));
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        var listener = UserNotificationListener.Current;
        var nextAccessCheck = DateTime.MinValue;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                try
                {
                    if (_access != "allowed")
                    {
                        if (DateTime.UtcNow < nextAccessCheck) continue;
                        UpdateAccess(await ReadAccessAsync(listener));
                        if (_access != "allowed")
                        {
                            nextAccessCheck = DateTime.UtcNow.AddSeconds(30);
                            continue;
                        }
                    }

                    var list = await listener.GetNotificationsAsync(NotificationKinds.Toast);
                    // Okunamayan tek bildirim tum yoklamayi bozmasin (inceleme M10): atlanir, digerleri gelir.
                    var raws = new List<RawNotification>(list.Count);
                    var skipped = 0;
                    foreach (var n in list)
                    {
                        try { raws.Add(Map(n)); }
                        catch (Exception ex) when (ex is not OperationCanceledException) { skipped++; }
                    }
                    if (skipped > 0 && _throttle.Allow("atlandi", DateTimeOffset.Now))
                        log.Warn($"Okunamayan {skipped} bildirim atlandi");
                    foreach (var raw in raws) known.Add(raw.Aumid);

                    lock (_lock)
                    {
                        var tick = _differ.Update(raws);
                        if (!_primed)
                        {
                            _primed = true;
                            if (_uiReady) events.Send("notifications.snapshot", new NotificationsSnapshotEvent(_differ.Snapshot));
                        }
                        else if (tick is not null)
                        {
                            events.Send("notifications.tick", new NotificationsTickEvent(tick.Added, tick.Removed));
                        }
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    if (_throttle.Allow("okuma", DateTimeOffset.Now)) log.Error("Bildirimler okunamadi", ex);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // kapanis
        }
    }

    private static async Task<string> ReadAccessAsync(UserNotificationListener listener)
    {
        var status = listener.GetAccessStatus();
        if (status == UserNotificationListenerAccessStatus.Unspecified) status = await listener.RequestAccessAsync();
        return status switch
        {
            UserNotificationListenerAccessStatus.Allowed => "allowed",
            UserNotificationListenerAccessStatus.Denied => "denied",
            _ => "unspecified",
        };
    }

    private void UpdateAccess(string access)
    {
        lock (_lock)
        {
            if (access == _access) return;
            _access = access;
            log.Info($"Bildirim erisimi: {access}");
            if (_uiReady) events.Send("notifications.access", new NotificationsAccessEvent(access));
        }
    }

    private static RawNotification Map(UserNotification n)
    {
        var aumid = string.Empty;
        var app = "Bilinmeyen uygulama";
        try { aumid = n.AppInfo.AppUserModelId ?? string.Empty; } catch { /* bazi uygulamalarda AppInfo okunamiyor (olculdu) */ }
        try { app = n.AppInfo.DisplayInfo.DisplayName; } catch { /* ayni */ }

        var binding = n.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric)
                      ?? n.Notification.Visual.Bindings.FirstOrDefault();
        var texts = binding?.GetTextElements().Select(t => t.Text).ToList() ?? [];
        return new RawNotification(n.Id, aumid, app, binding?.Template ?? string.Empty, texts, n.CreationTime);
    }
}
