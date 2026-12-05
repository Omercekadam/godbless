using System.Diagnostics;
using Godbless.Core.Monitoring;
using Microsoft.Win32;

namespace Godbless.Monitoring;

// Yayinda gostergesi (spec 7.1): Windows'un izin deposundan mikrofonu/kamerayi su an kimin kullandigi. Surucusuz.
internal static class PrivacyReader
{
    private const string Root = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";

    public static IReadOnlyList<string> InUse(string capability)
    {
        using var key = Registry.CurrentUser.OpenSubKey(Root + capability);
        if (key is null) return [];
        var entries = new List<ConsentEntry>();
        Collect(key, nonPackaged: false, entries);
        using (var np = key.OpenSubKey("NonPackaged")) if (np is not null) Collect(np, nonPackaged: true, entries);
        return CapabilityUsage.InUse(entries, IsRunning, DateTimeOffset.Now);
    }

    private static void Collect(RegistryKey parent, bool nonPackaged, List<ConsentEntry> into)
    {
        foreach (var name in parent.GetSubKeyNames())
        {
            if (name == "NonPackaged") continue;
            using var sub = parent.OpenSubKey(name);
            if (sub is null) continue;
            into.Add(new ConsentEntry(name, nonPackaged, AsLong(sub.GetValue("LastUsedTimeStart")), AsLong(sub.GetValue("LastUsedTimeStop"))));
        }
    }

    private static long AsLong(object? value) => value switch
    {
        long l => l,
        int i => i,
        _ => 0,
    };

    private static bool IsRunning(string exe)
    {
        var processes = Process.GetProcessesByName(exe);
        foreach (var p in processes) p.Dispose();
        return processes.Length > 0;
    }
}
