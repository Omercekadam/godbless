namespace Godbless.Core.Monitoring;

public sealed record AdapterInfo(string Id, string Name, string Description, bool IsLoopbackOrTunnel, bool IsUp);

public static class NetworkAdapters
{
    // Sanal bagdastiricilar hiz toplamina katilmaz (spec 7.1): Hyper-V, vEthernet, WSL, VMware, TAP, Bluetooth ...
    private static readonly string[] VirtualMarkers =
        ["hyper-v", "vethernet", "wsl", "vmware", "virtualbox", "tap-", "tap ", "tun", "bluetooth", "wan miniport", "loopback", "pseudo", "npcap", "wintun", "wireguard", "zerotier", "tailscale"];

    public static bool IsCounted(AdapterInfo a)
    {
        if (!a.IsUp || a.IsLoopbackOrTunnel) return false;
        var text = (a.Name + " " + a.Description).ToLowerInvariant();
        return !VirtualMarkers.Any(text.Contains);
    }
}

// Bayt sayaclarindan hiz: olculen gercek sure ile bolunur; sayac geri giderse (bagdastirici yeniden basladi) o tur atlanir.
public sealed class RateMeter
{
    private Dictionary<string, (long Rx, long Tx)> _previous = [];
    private DateTimeOffset? _at;

    public (double DownBps, double UpBps)? Update(IEnumerable<(string Id, long Rx, long Tx)> counters, DateTimeOffset now)
    {
        var current = counters.ToDictionary(c => c.Id, c => (c.Rx, c.Tx));
        var elapsed = _at is { } at ? (now - at).TotalSeconds : 0;
        double rx = 0, tx = 0;
        foreach (var (id, value) in current)
        {
            if (!_previous.TryGetValue(id, out var before)) continue;
            if (value.Rx >= before.Rx) rx += value.Rx - before.Rx;
            if (value.Tx >= before.Tx) tx += value.Tx - before.Tx;
        }
        _previous = current;
        _at = now;
        if (elapsed <= 0) return null;
        return (Math.Round(rx / elapsed), Math.Round(tx / elapsed));
    }
}

// Ping penceresi: son 5 dk'nin ortalamasi ve kayip yuzdesi (spec 7.1).
public sealed class PingWindow(TimeSpan span)
{
    private readonly Queue<(DateTimeOffset At, double? Ms)> _samples = new();

    public void Add(DateTimeOffset at, double? ms)
    {
        _samples.Enqueue((at, ms));
        while (_samples.Count > 0 && at - _samples.Peek().At > span) _samples.Dequeue();
    }

    public double? Last => _samples.Count == 0 ? null : _samples.Last().Ms;

    public double? Average
    {
        get
        {
            var ok = _samples.Where(s => s.Ms is not null).Select(s => s.Ms!.Value).ToList();
            return ok.Count == 0 ? null : Math.Round(ok.Average(), 1);
        }
    }

    public double Loss => _samples.Count == 0 ? 0 : Math.Round(100.0 * _samples.Count(s => s.Ms is null) / _samples.Count, 1);
}
