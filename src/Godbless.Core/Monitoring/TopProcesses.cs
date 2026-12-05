namespace Godbless.Core.Monitoring;

public sealed record ProcessSample(int Pid, string Name, DateTime StartTime, TimeSpan Cpu);

public sealed record TopProcess(string Name, double Cpu);

// En cok CPU kullanan islemler: iki ornek arasindaki islemci suresi farki / gecen sure / mantiksal islemci sayisi.
// Ayni ada sahip surecler toplanir (Chrome'un onlarca sureci tek satir olur).
public sealed class TopProcesses
{
    private Dictionary<(int, DateTime), TimeSpan> _previous = [];
    private DateTimeOffset? _at;

    public IReadOnlyList<TopProcess>? Update(IEnumerable<ProcessSample> samples, DateTimeOffset now, int cores, int count = 3)
    {
        var current = new Dictionary<(int, DateTime), TimeSpan>();
        var byName = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var elapsed = _at is { } at ? (now - at).TotalMilliseconds : 0;
        foreach (var s in samples)
        {
            current[(s.Pid, s.StartTime)] = s.Cpu;
            if (elapsed <= 0 || !_previous.TryGetValue((s.Pid, s.StartTime), out var before)) continue;
            var used = (s.Cpu - before).TotalMilliseconds;
            if (used <= 0) continue;
            byName[s.Name] = byName.GetValueOrDefault(s.Name) + used;
        }
        _previous = current;
        _at = now;
        if (elapsed <= 0) return null;
        var scale = 100.0 / (elapsed * Math.Max(1, cores));
        return byName
            .Select(kv => new TopProcess(kv.Key, Math.Round(Math.Min(100, kv.Value * scale), 1)))
            .Where(p => p.Cpu >= 0.1)
            .OrderByDescending(p => p.Cpu)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Take(count)
            .ToList();
    }

    public void Reset()
    {
        _previous = [];
        _at = null;
    }
}
