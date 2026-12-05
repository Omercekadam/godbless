using Godbless.Core.Monitoring;

namespace Godbless.Tests.Monitoring;

public sealed class NetworkMathTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("Ethernet", "Realtek PCIe GbE Family Controller", true)]
    [InlineData("Wi-Fi", "Intel(R) Wi-Fi 6 AX201", true)]
    [InlineData("vEthernet (WSL)", "Hyper-V Virtual Ethernet Adapter", false)]
    [InlineData("Bluetooth Network Connection", "Bluetooth Device (Personal Area Network)", false)]
    [InlineData("VMware Network Adapter VMnet8", "VMware Virtual Ethernet Adapter", false)]
    [InlineData("Ethernet 2", "TAP-Windows Adapter V9", false)]
    public void Virtual_adapters_are_not_counted(string name, string description, bool counted)
    {
        Assert.Equal(counted, NetworkAdapters.IsCounted(new AdapterInfo("id", name, description, false, true)));
    }

    [Fact]
    public void Down_adapters_are_not_counted()
    {
        Assert.False(NetworkAdapters.IsCounted(new AdapterInfo("id", "Ethernet", "Realtek", false, false)));
    }

    [Fact]
    public void Rate_uses_measured_elapsed_time()
    {
        var meter = new RateMeter();
        Assert.Null(meter.Update([("a", 1000, 100)], T0));

        var rate = meter.Update([("a", 5000, 600)], T0.AddSeconds(2));

        Assert.Equal((2000d, 250d), rate);
    }

    [Fact]
    public void Counter_reset_is_skipped()
    {
        var meter = new RateMeter();
        meter.Update([("a", 5000, 5000)], T0);

        Assert.Equal((0d, 0d), meter.Update([("a", 10, 10)], T0.AddSeconds(1)));
    }

    [Fact]
    public void Ping_window_averages_and_counts_loss_over_five_minutes()
    {
        var w = new PingWindow(TimeSpan.FromMinutes(5));
        w.Add(T0, 100);
        w.Add(T0.AddMinutes(4), 20);
        w.Add(T0.AddMinutes(5.5), null);
        w.Add(T0.AddMinutes(6), 30);

        // ilk ornek pencereden dustu
        Assert.Equal(25, w.Average);
        Assert.Equal(33.3, w.Loss);
        Assert.Equal(30, w.Last);
    }
}
