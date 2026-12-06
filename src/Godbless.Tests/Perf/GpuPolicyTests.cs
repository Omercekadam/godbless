using Godbless.Core.Perf;

namespace Godbless.Tests.Perf;

public sealed class GpuPolicyTests
{
    [Fact]
    public void Game_mode_disables_gpu_normal_keeps_it()
    {
        Assert.Equal("--disable-gpu", GpuPolicy.BrowserArgs(PerfMode.Game));
        Assert.Equal("", GpuPolicy.BrowserArgs(PerfMode.Normal));
    }

    [Fact]
    public void Mode_file_round_trips_and_rejects_junk()
    {
        Assert.Equal(PerfMode.Game, GpuPolicy.ReadModeFile("game\n"));
        Assert.Equal(PerfMode.Normal, GpuPolicy.ReadModeFile(GpuPolicy.ModeFileText(PerfMode.Normal)));
        Assert.Equal(PerfMode.Game, GpuPolicy.ReadModeFile(GpuPolicy.ModeFileText(PerfMode.Game)));
        Assert.Null(GpuPolicy.ReadModeFile("x"));
        Assert.Null(GpuPolicy.ReadModeFile(null));
        Assert.Equal("perf-mode.txt", GpuPolicy.ModeFileName);
    }

    [Fact]
    public void Switch_queue_applies_only_the_last_target()
    {
        var q = new ModeSwitchQueue();
        Assert.True(q.TryStart(PerfMode.Game));
        Assert.True(q.Busy);
        Assert.False(q.TryStart(PerfMode.Normal));
        Assert.False(q.TryStart(PerfMode.Game));
        Assert.Null(q.Finish()); // son hedef zaten uygulanan (Game)
        Assert.False(q.Busy);

        Assert.True(q.TryStart(PerfMode.Normal));
        Assert.False(q.TryStart(PerfMode.Game));
        Assert.Equal(PerfMode.Game, q.Finish());
        Assert.False(q.Busy);
    }
}
