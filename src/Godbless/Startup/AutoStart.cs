using Microsoft.Win32;

namespace Godbless.Startup;

// Windows ile baslama: HKCU Run kaydi (yonetici gerekmez). Yalnizca kullanici ilk acilista onaylayinca yazilir.
internal static class AutoStart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "godbless";

    public static void Set(bool enabled)
    {
#if DEBUG
        // Gelistirme derlemesi, kullanilan kopyanin kaydini kendi yoluyla ezmesin (2026-12-10'da oldu).
        _ = enabled;
#else
        using var key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
        if (enabled && Environment.ProcessPath is { } exe) key.SetValue(ValueName, $"\"{exe}\"");
        else key.DeleteValue(ValueName, throwOnMissingValue: false);
#endif
    }

    public static void RemoveIfOwn()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        if (Environment.ProcessPath is { } exe && key?.GetValue(ValueName) is string value && value.Contains(exe, StringComparison.OrdinalIgnoreCase))
            key.DeleteValue(ValueName, throwOnMissingValue: false);
    }

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(ValueName) is string;
    }
}
