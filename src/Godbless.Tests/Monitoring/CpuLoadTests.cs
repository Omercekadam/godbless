using Godbless.Core.Monitoring;

namespace Godbless.Tests.Monitoring;

public sealed class CpuLoadTests
{
    [Fact]
    public void First_sample_is_only_a_baseline()
    {
        Assert.Null(new CpuLoad().Update(100, 200, 100));
    }

    [Fact]
    public void Load_is_busy_share_of_kernel_plus_user()
    {
        var cpu = new CpuLoad();
        cpu.Update(0, 0, 0);
        // kernel 600 (icinde bosta 500) + user 400 = 1000; mesgul 500 → %50
        Assert.Equal(50, cpu.Update(500, 600, 400));
    }

    [Fact]
    public void No_elapsed_time_reads_zero()
    {
        var cpu = new CpuLoad();
        cpu.Update(5, 10, 10);
        Assert.Equal(0, cpu.Update(5, 10, 10));
    }
}

public sealed class TopProcessesTests
{
    private static readonly DateTime Start = new(2026, 12, 6, 10, 0, 0);
    private static readonly DateTimeOffset T0 = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Sums_same_name_and_scales_by_cores()
    {
        var top = new TopProcesses();
        Assert.Null(top.Update([new(1, "chrome", Start, TimeSpan.Zero), new(2, "chrome", Start, TimeSpan.Zero), new(3, "cs2", Start, TimeSpan.Zero)], T0, cores: 2));

        var result = top.Update(
            [new(1, "chrome", Start, TimeSpan.FromMilliseconds(500)), new(2, "chrome", Start, TimeSpan.FromMilliseconds(500)), new(3, "cs2", Start, TimeSpan.FromMilliseconds(400))],
            T0.AddSeconds(1), cores: 2);

        Assert.Equal([new TopProcess("chrome", 50), new TopProcess("cs2", 20)], result);
    }

    [Fact]
    public void Reused_pid_with_new_start_time_is_not_compared()
    {
        var top = new TopProcesses();
        top.Update([new(1, "a", Start, TimeSpan.FromSeconds(100))], T0, cores: 1);

        var result = top.Update([new(1, "b", Start.AddMinutes(1), TimeSpan.FromSeconds(1))], T0.AddSeconds(1), cores: 1);

        Assert.Empty(result!);
    }

    [Fact]
    public void Keeps_only_top_three()
    {
        var top = new TopProcesses();
        var names = new[] { "a", "b", "c", "d" };
        top.Update(names.Select((n, i) => new ProcessSample(i, n, Start, TimeSpan.Zero)), T0, cores: 1);

        var result = top.Update(names.Select((n, i) => new ProcessSample(i, n, Start, TimeSpan.FromMilliseconds(100 * (i + 1)))), T0.AddSeconds(1), cores: 1);

        Assert.Equal(["d", "c", "b"], result!.Select(p => p.Name));
    }
}
