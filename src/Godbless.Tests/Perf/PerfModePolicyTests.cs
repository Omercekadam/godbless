using Godbless.Core.Perf;

namespace Godbless.Tests.Perf;

public sealed class PerfModePolicyTests
{
    [Fact]
    public void Effective_follows_the_requested_mode()
    {
        var policy = new PerfModePolicy();
        Assert.Equal(PerfMode.Normal, policy.Effective);

        policy.Requested = PerfMode.Game;
        Assert.Equal(PerfMode.Game, policy.Effective);
    }

    [Fact]
    public void Settings_per_mode()
    {
        Assert.Equal(new PerfSettings(true, true, true, false), PerfModePolicy.For(PerfMode.Game));
        Assert.Equal(new PerfSettings(false, false, false, true), PerfModePolicy.For(PerfMode.Normal));
    }
}
