using System.Text.RegularExpressions;

namespace Godbless.Core.Media;

// Medya oturumunun AUMID'inden hangi surecin sesinin dinlenecegini cikarir. Yol, komut satiri ya da sayi
// kabul edilmez: yalnizca duz exe adi ("Spotify.exe") ya da paket ailesi ("Aile_yayinci!Uygulama").
public static partial class MediaProcess
{
    [GeneratedRegex(@"^([A-Za-z0-9][A-Za-z0-9 _.\-]{0,63})\.exe$", RegexOptions.IgnoreCase)]
    private static partial Regex ExeAumid();

    [GeneratedRegex(@"^([A-Za-z0-9][A-Za-z0-9.\-]{0,63}_[A-Za-z0-9]{1,32})![A-Za-z0-9._\-]{1,64}$")]
    private static partial Regex PackagedAumid();

    public static (string? ExeName, string? PackageFamily) Parse(string aumid)
    {
        if (aumid.Contains("..", StringComparison.Ordinal)) return (null, null);
        if (ExeAumid().Match(aumid) is { Success: true } exe) return (exe.Groups[1].Value, null);
        if (PackagedAumid().Match(aumid) is { Success: true } pkg) return (null, pkg.Groups[1].Value);
        return (null, null);
    }

    // Eslesen sureclerden kok olan (ebeveyni listede olmayan); birden cok kok varsa en cok alt sureci olan
    // (paketli Spotify'da ayri bir baslatici kok da var, ses ana surecin agacindan cikar), esitse ilki.
    public static int? PickRoot(IReadOnlyList<(int Pid, int ParentPid)> sameName)
    {
        var pids = sameName.Select(p => p.Pid).ToHashSet();
        int? best = null;
        var bestChildren = -1;
        foreach (var (pid, parent) in sameName)
        {
            if (pids.Contains(parent)) continue;
            var children = sameName.Count(p => p.ParentPid == pid);
            if (children > bestChildren)
            {
                best = pid;
                bestChildren = children;
            }
        }
        return best;
    }
}

// Yakalama etkinlesmezse en fazla 5 sn'de bir yeniden denenir; ardisik basarisizliklarin yalnizca ilki gunluge yazilir.
public sealed class CaptureRetryPolicy
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);
    private DateTimeOffset? _lastFailure;
    private bool _failing;

    public bool ShouldRetry(DateTimeOffset now) => _lastFailure is not { } t || now - t >= Interval;

    // Donus: bu basarisizlik gunluge yazilmali mi.
    public bool Failed(DateTimeOffset now)
    {
        _lastFailure = now;
        var first = !_failing;
        _failing = true;
        return first;
    }

    public void Succeeded()
    {
        _lastFailure = null;
        _failing = false;
    }
}
