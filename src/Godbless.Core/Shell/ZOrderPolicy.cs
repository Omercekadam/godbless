namespace Godbless.Core.Shell;

public enum ZOrderAction { None, Raise, Lower }

// Seridin pencere sirasi; saniyelik yoklamada degerlendirilir.
// - Serit normalde en usttedir (TOPMOST). Dogrudan seritte acilista TOPMOST'un kayboldugu goruldu (2026-11-24),
//   o yuzden kontrol edilip gerekirse yeniden verilir.
// - Seridin ekranini bir pencere tamamen kapliyorsa (tam ekran video, cercevesiz oyun) serit, gorev cubugu gibi
//   geri cekilir; pencere kapaninca ya da tam ekrandan cikinca yine en uste doner (ekran goruntusu 2026-11-25).
public static class ZOrderPolicy
{
    public static ZOrderAction Decide(ShellLayout layout, bool visible, bool isTopmost, bool fullscreenOnScreen)
    {
        if (layout != ShellLayout.Strip || !visible) return ZOrderAction.None;
        if (fullscreenOnScreen) return isTopmost ? ZOrderAction.Lower : ZOrderAction.None;
        return isTopmost ? ZOrderAction.None : ZOrderAction.Raise;
    }

    // Pencere ekranin tamamini kapliyor mu? Buyutulmus pencere yalnizca calisma alanini kaplar, sayilmaz.
    public static bool Covers(Rect window, Rect screen) =>
        window.X <= screen.X
        && window.Y <= screen.Y
        && window.X + window.Width >= screen.X + screen.Width
        && window.Y + window.Height >= screen.Y + screen.Height;
}
