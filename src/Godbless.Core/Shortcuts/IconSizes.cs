namespace Godbless.Core.Shortcuts;

// Uygulama logosu boyutu: bildirim kartinda 16 px gosterilir (32 yeter); CarPlay kisayol karesi 56 px ve ustu
// (DPI ile daha buyuk), 32 px'ten buyutulunce bulaniklasiyordu (son inceleme).
public static class IconSizes
{
    public const string ShortcutPrefix = "shortcut:";

    public static int For(string key) => key.StartsWith(ShortcutPrefix, StringComparison.Ordinal) ? 128 : 32;
}
