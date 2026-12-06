using Godbless.Core.Shortcuts;
using Shortcut = Godbless.Core.Shortcuts.Shortcut;

namespace Godbless.Shortcuts;

// Ilk acilista bir kez eklenen hazir kisayollar (Faz 5, kullanici istegi 2026-12-06). Yalnizca bu makinede
// Baslat menusunde bulunan uygulamalar eklenir; sonradan Ayarlar'dan silinebilir, silinenler geri gelmez.
internal static class ShortcutPresets
{
    public static void Apply(ShortcutList list, IReadOnlyList<StartMenu.App> apps)
    {
        var claude = apps.FirstOrDefault(a => a.Name == "Claude" && a.AppId.StartsWith("Claude_", StringComparison.Ordinal));

        list.Add(ShortcutKind.Site, "https://www.youtube.com", "YouTube");
        if (claude is not null) list.AddStartApp("Claude", claude.AppId);
        if (FindApp(apps, null, "Spotify") is { } spotify) list.AddStartApp("Spotify", spotify.AppId);
    }

    private static StartMenu.App? FindApp(IReadOnlyList<StartMenu.App> apps, string? appId, string name) =>
        apps.FirstOrDefault(a => appId is not null && string.Equals(a.AppId, appId, StringComparison.OrdinalIgnoreCase))
        ?? apps.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.CurrentCultureIgnoreCase));
}
