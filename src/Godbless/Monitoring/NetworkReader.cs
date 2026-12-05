using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Godbless.Core.Monitoring;

namespace Godbless.Monitoring;

// Ag: varsayilan ag gecidi + 1.1.1.1 ping'i (sorun modemde mi disarida mi), gercek bagdastiricilarin hizi.
internal sealed class NetworkReader : IDisposable
{
    public static readonly IPAddress Internet = IPAddress.Parse("1.1.1.1");
    private const int PingTimeoutMs = 1000;

    private readonly RateMeter _rate = new();
    private readonly PingWindow _internet = new(TimeSpan.FromMinutes(5));
    private readonly Ping _pingGateway = new();
    private readonly Ping _pingInternet = new();
    private IPAddress? _gateway;
    private DateTime _gatewayReadAt = DateTime.MinValue;
    private bool _dirty = true;

    public NetworkReader() => NetworkChange.NetworkAddressChanged += OnAddressChanged;

    public double? GatewayMs { get; private set; }

    public double? InternetMs => _internet.Last;

    public double? InternetAvgMs => _internet.Average;

    public double InternetLoss => _internet.Loss;

    public (double DownBps, double UpBps)? ReadRate(DateTimeOffset now)
    {
        var counters = new List<(string, long, long)>();
        foreach (var nic in Counted())
        {
            try
            {
                var s = nic.GetIPStatistics();
                counters.Add((nic.Id, s.BytesReceived, s.BytesSent));
            }
            catch (NetworkInformationException)
            {
                // bagdastirici o an kayboldu
            }
        }
        return _rate.Update(counters, now);
    }

    public async Task PingAsync(DateTimeOffset now)
    {
        var gateway = Gateway();
        var g = gateway is null ? Task.FromResult<double?>(null) : PingOnce(_pingGateway, gateway);
        var i = PingOnce(_pingInternet, Internet);
        await Task.WhenAll(g, i).ConfigureAwait(false);
        GatewayMs = g.Result;
        _internet.Add(now, i.Result);
    }

    public void Dispose()
    {
        NetworkChange.NetworkAddressChanged -= OnAddressChanged;
        _pingGateway.Dispose();
        _pingInternet.Dispose();
    }

    private void OnAddressChanged(object? sender, EventArgs e) => _dirty = true;

    private static async Task<double?> PingOnce(Ping ping, IPAddress address)
    {
        try
        {
            var reply = await ping.SendPingAsync(address, PingTimeoutMs).ConfigureAwait(false);
            return reply.Status == IPStatus.Success ? reply.RoundtripTime : null;
        }
        catch (Exception ex) when (ex is PingException or InvalidOperationException or SocketException)
        {
            return null;
        }
    }

    private static IEnumerable<NetworkInterface> Counted()
    {
        NetworkInterface[] all;
        try { all = NetworkInterface.GetAllNetworkInterfaces(); }
        catch (NetworkInformationException) { yield break; }
        foreach (var nic in all)
        {
            var info = new AdapterInfo(
                nic.Id,
                nic.Name,
                nic.Description,
                nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel,
                nic.OperationalStatus == OperationalStatus.Up);
            if (NetworkAdapters.IsCounted(info)) yield return nic;
        }
    }

    // Gecit adresi her ping'de aranmaz: adres degisince ya da dakikada bir yenilenir.
    private IPAddress? Gateway()
    {
        if (!_dirty && DateTime.UtcNow - _gatewayReadAt < TimeSpan.FromMinutes(1)) return _gateway;
        _dirty = false;
        _gatewayReadAt = DateTime.UtcNow;
        _gateway = null;
        foreach (var nic in Counted())
        {
            try
            {
                var address = nic.GetIPProperties().GatewayAddresses
                    .Select(g => g.Address)
                    .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(IPAddress.Any));
                if (address is null) continue;
                _gateway = address;
                break;
            }
            catch (NetworkInformationException)
            {
                // sonraki bagdastirici
            }
        }
        return _gateway;
    }
}
