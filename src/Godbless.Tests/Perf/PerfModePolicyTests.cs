using Godbless.Core.Perf;

namespace Godbless.Tests.Perf;

public sealed class PerfModePolicyTests
{
    [Fact]
    public void Effective_is_game_while_game_active()
    {
        var policy = new PerfModePolicy { Requested = PerfMode.Normal, GameActive = true };

        Assert.Equal(PerfMode.Game, policy.Effective);
    }

    [Fact]
    public void Auto_paused_keeps_requested_mode()
    {
        var policy = new PerfModePolicy { Requested = PerfMode.Normal, GameActive = true, AutoPaused = true };

        Assert.Equal(PerfMode.Normal, policy.Effective);
    }

    [Fact]
    public void Requested_game_stays_game_after_game_ends()
    {
        var policy = new PerfModePolicy { Requested = PerfMode.Game, GameActive = true };
        policy.GameActive = false;

        Assert.Equal(PerfMode.Game, policy.Effective);
    }

    [Fact]
    public void Settings_per_mode()
    {
        Assert.Equal(new PerfSettings(true, true, true, false), PerfModePolicy.For(PerfMode.Game));
        Assert.Equal(new PerfSettings(false, false, false, true), PerfModePolicy.For(PerfMode.Normal));
    }
}
