using System.Diagnostics;
using Godbless.Core.Perf;

namespace Godbless.Tests.Perf;

public sealed class ProcessLoweringTests
{
    [Theory]
    [InlineData(ProcessPriorityClass.Normal)]
    [InlineData(ProcessPriorityClass.AboveNormal)]
    public void Priority_raised_by_chromium_is_lowered_again(ProcessPriorityClass current)
    {
        Assert.True(ProcessLowering.NeedsLowering(current));
    }

    [Theory]
    [InlineData(ProcessPriorityClass.Idle)]
    [InlineData(ProcessPriorityClass.BelowNormal)]
    public void Already_low_priority_is_left_alone(ProcessPriorityClass current)
    {
        Assert.False(ProcessLowering.NeedsLowering(current));
    }

    [Fact]
    public void EcoQoS_cleared_by_chromium_is_set_again_keeping_its_other_bits()
    {
        // Chromium renderer'da yalnizca zamanlayici bitini (0x4) birakiyor, hiz kisitlamasini (0x1) siliyor.
        Assert.Equal((5u, 1u), ProcessLowering.EcoQoS(control: 4, state: 0));
    }

    [Fact]
    public void EcoQoS_already_on_needs_no_change()
    {
        Assert.Null(ProcessLowering.EcoQoS(control: 5, state: 1));
    }

    [Fact]
    public void Reassert_runs_every_five_seconds_only_in_game_mode()
    {
        var schedule = new ReassertSchedule();
        var t0 = DateTimeOffset.Parse("2026-11-24T00:00:00Z");

        Assert.False(schedule.Due(t0, PerfMode.Normal));
        Assert.True(schedule.Due(t0, PerfMode.Game));
        Assert.False(schedule.Due(t0.AddSeconds(4), PerfMode.Game));
        Assert.True(schedule.Due(t0.AddSeconds(5), PerfMode.Game));
        Assert.False(schedule.Due(t0.AddSeconds(11), PerfMode.Normal));
    }
}
