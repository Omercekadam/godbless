namespace Godbless.Core.Shell;

public enum FailureKind { BrowserExited, RenderExited, RenderUnresponsive, Other }

public enum FailureAction { LogOnly, Reload, Recreate, Stop }

// WebView2 surec hatalarina ture gore karar (final inceleme I3). Yalnizca gercek arayuz cokmeleri
// (tarayici ya da arayuz sureci kapandi, ya da arayuz 30 sn boyunca yanit vermedi) yeniden yukler ve
// cokme sinirina sayilir. GPU/yardimci sureclerin kapanmasi (WebView2 onlari kendisi yeniden baslatir) ve
// kisa takilmalar (oyun modunda dusuk oncelikle sistem yogunken beklenir) yalnizca kayda yazilir.
public sealed class ProcessFailurePolicy(CrashReloadPolicy? crashes = null)
{
    public static readonly TimeSpan HangLimit = TimeSpan.FromSeconds(30);

    // Yanitsizlik olaylari takilma surdukce birkac saniyede bir gelir; bu kadar sessizlik yeni bir takilmadir.
    private static readonly TimeSpan HangGap = TimeSpan.FromSeconds(15);

    private readonly CrashReloadPolicy _crashes = crashes ?? new CrashReloadPolicy();
    private DateTimeOffset? _hangSince;
    private DateTimeOffset _lastHang;

    // Arayuzden mesaj geldi: arayuz canli, suren takilma bitti.
    public void NoteAlive() => _hangSince = null;

    public FailureAction Decide(FailureKind kind, DateTimeOffset now)
    {
        switch (kind)
        {
            case FailureKind.BrowserExited:
                _hangSince = null;
                return _crashes.ShouldReload(now) ? FailureAction.Recreate : FailureAction.Stop;
            case FailureKind.RenderExited:
                _hangSince = null;
                return _crashes.ShouldReload(now) ? FailureAction.Reload : FailureAction.Stop;
            case FailureKind.RenderUnresponsive:
                if (_hangSince is null || now - _lastHang > HangGap) _hangSince = now;
                _lastHang = now;
                if (now - _hangSince < HangLimit) return FailureAction.LogOnly;
                _hangSince = null;
                return _crashes.ShouldReload(now) ? FailureAction.Reload : FailureAction.Stop;
            default:
                return FailureAction.LogOnly;
        }
    }
}
