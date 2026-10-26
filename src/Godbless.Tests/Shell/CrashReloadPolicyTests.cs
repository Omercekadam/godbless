using Godbless.Core.Shell;

namespace Godbless.Tests.Shell;

public sealed class CrashReloadPolicyTests
{
    private static readonly DateTimeOffset T0 = new(2026, 10, 26, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void First_two_crashes_reload()
    {
        var policy = new CrashReloadPolicy();

        Assert.True(policy.ShouldReload(T0));
        Assert.True(policy.ShouldReload(T0.AddSeconds(10)));
    }

    [Fact]
    public void Third_crash_within_window_stops()
    {
        var policy = new CrashReloadPolicy();
        policy.ShouldReload(T0);
        policy.ShouldReload(T0.AddSeconds(10));

        Assert.False(policy.ShouldReload(T0.AddSeconds(20)));
    }

    [Fact]
    public void Crashes_outside_window_are_forgotten()
    {
        var policy = new CrashReloadPolicy();
        policy.ShouldReload(T0);
        policy.ShouldReload(T0.AddSeconds(10));

        Assert.True(policy.ShouldReload(T0.AddSeconds(70)));
    }
}
