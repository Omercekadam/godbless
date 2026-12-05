namespace Godbless.Core.Monitoring;

// ConsentStore kaydi (spec 7.1 yayinda gostergesi): LastUsedTimeStop == 0 ve LastUsedTimeStart > 0 ise kullaniliyor.
// Masaustu uygulamalari NonPackaged altinda yol adiyla durur (C:#Program Files#...#app.exe); ancak o adla calisan bir surec
// varsa sayilir. Magaza uygulamalari icin son 12 saat siniri (coken uygulamanin kalintisi).
public sealed record ConsentEntry(string Key, bool NonPackaged, long LastUsedTimeStart, long LastUsedTimeStop);

public static class CapabilityUsage
{
    public static readonly TimeSpan PackagedMaxAge = TimeSpan.FromHours(12);

    public static IReadOnlyList<string> InUse(IEnumerable<ConsentEntry> entries, Func<string, bool> isRunning, DateTimeOffset now)
    {
        var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in entries)
        {
            if (e.LastUsedTimeStop != 0 || e.LastUsedTimeStart <= 0) continue;
            if (e.NonPackaged)
            {
                var exe = ExeName(e.Key);
                if (exe.Length > 0 && isRunning(exe)) names.Add(Display(exe));
            }
            else
            {
                DateTimeOffset started;
                try { started = DateTimeOffset.FromFileTime(e.LastUsedTimeStart); }
                catch (ArgumentOutOfRangeException) { continue; }
                if (now - started <= PackagedMaxAge) names.Add(PackageDisplay(e.Key));
            }
        }
        return [.. names];
    }

    // "C:#Users#x#AppData#Local#Discord#app-1.0#Discord.exe" → "Discord"
    public static string ExeName(string key)
    {
        var last = key.Split('#', '\\', '/').LastOrDefault() ?? "";
        return last.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? last[..^4] : "";
    }

    private static string Display(string exe) => exe.Length == 0 ? exe : char.ToUpperInvariant(exe[0]) + exe[1..];

    // "Microsoft.WindowsCamera_8wekyb3d8bbwe" → "WindowsCamera"
    public static string PackageDisplay(string key)
    {
        var name = key.Split('_')[0];
        var dot = name.LastIndexOf('.');
        return dot >= 0 && dot < name.Length - 1 ? name[(dot + 1)..] : name;
    }
}
