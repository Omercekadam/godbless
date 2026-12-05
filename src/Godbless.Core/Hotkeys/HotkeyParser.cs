namespace Godbless.Core.Hotkeys;

// Degerler Win32 MOD_* sabitleriyle aynidir.
[Flags]
public enum HotkeyModifiers { None = 0, Alt = 1, Control = 2, Shift = 4, Win = 8 }

public sealed record Hotkey(HotkeyModifiers Modifiers, int VirtualKey);

// "Ctrl+Alt+H" bicimi: en az bir Ctrl/Alt/Win, tek tus (A–Z, 0–9, F1–F12), buyuk/kucuk harf ve sira serbest.
public static class HotkeyParser
{
    public static bool TryParse(string text, out Hotkey hotkey)
    {
        hotkey = new Hotkey(HotkeyModifiers.None, 0);
        var modifiers = HotkeyModifiers.None;
        int? key = null;

        foreach (var raw in text.Split('+'))
        {
            var part = raw.Trim().ToUpperInvariant();
            var modifier = part switch
            {
                "CTRL" or "CONTROL" => HotkeyModifiers.Control,
                "ALT" => HotkeyModifiers.Alt,
                "SHIFT" => HotkeyModifiers.Shift,
                "WIN" => HotkeyModifiers.Win,
                _ => HotkeyModifiers.None,
            };

            if (modifier != HotkeyModifiers.None)
            {
                if (modifiers.HasFlag(modifier)) return false;
                modifiers |= modifier;
                continue;
            }

            if (key is not null) return false;
            key = VirtualKeyOf(part);
            if (key is null) return false;
        }

        if (key is null) return false;
        if ((modifiers & (HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Win)) == 0) return false;

        hotkey = new Hotkey(modifiers, key.Value);
        return true;
    }

    private static int? VirtualKeyOf(string part)
    {
        if (part.Length == 1 && part[0] is >= 'A' and <= 'Z' or >= '0' and <= '9') return part[0];
        if (part.Length is 2 or 3 && part[0] == 'F' && int.TryParse(part.AsSpan(1), out var n) && n is >= 1 and <= 12)
            return 0x70 + n - 1;
        return null;
    }
}
