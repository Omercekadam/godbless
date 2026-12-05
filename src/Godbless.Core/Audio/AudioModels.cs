namespace Godbless.Core.Audio;

// Ses paneli (spec 7, Faz 3): cikis cihazlari, varsayilan cikisin ve mikrofonun sesi/sessizligi, uygulama bazinda ses.

public sealed record AudioDevice(string Id, string Name, bool IsDefault);

public sealed record AudioEndpoint(string Id, string Name, double Volume, bool Muted);

public sealed record AudioApp(string Id, string Name, double Volume, bool Muted);

public sealed record AudioSessionSample(uint ProcessId, string ProcessName, string DisplayName, float Volume, bool Muted);

public static class AudioMath
{
    // Arayuz 0..1 gonderir; disi kistirilir, iki basamaga yuvarlanir (gereksiz olay uretmesin).
    public static float Clamp(double value) => (float)Math.Round(Math.Clamp(double.IsFinite(value) ? value : 0, 0, 1), 2);

    // Ayni surecin birden cok oturumu tek satir; ad oncelikle surec adi (Discord, Spotify...), yoksa gorunen ad.
    // Ses en yuksek oturumunki, sessiz yalnizca hepsi sessizse. Sistem sesleri (pid 0) gosterilmez.
    public static IReadOnlyList<AudioApp> Group(IEnumerable<AudioSessionSample> sessions)
    {
        return sessions
            .Where(s => s.ProcessId != 0)
            .GroupBy(s => s.ProcessId)
            .Select(g =>
            {
                var first = g.First();
                var name = first.ProcessName.Length > 0 ? first.ProcessName : first.DisplayName;
                return new AudioApp(
                    g.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Pretty(name),
                    Math.Round(g.Max(s => s.Volume), 2),
                    g.All(s => s.Muted));
            })
            .Where(a => a.Name.Length > 0)
            .OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string Pretty(string name) =>
        name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];
}
