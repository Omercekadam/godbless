using Godbless.Core.Shell;

namespace Godbless.Tests.Shell;

// Final inceleme I3: her WebView2 sureci hatasi arayuz cokmesi sayilmamali.
public sealed class ProcessFailurePolicyTests
{
    private static readonly DateTimeOffset T0 = DateTimeOffset.Parse("2026-11-25T00:00:00Z");

    [Fact]
    public void Gpu_or_utility_failures_are_only_logged_and_do_not_use_the_crash_budget()
    {
        var policy = new ProcessFailurePolicy();
        for (var i = 0; i < 5; i++) Assert.Equal(FailureAction.LogOnly, policy.Decide(FailureKind.Other, T0.AddSeconds(i)));

        Assert.Equal(FailureAction.Reload, policy.Decide(FailureKind.RenderExited, T0.AddSeconds(10)));
        Assert.Equal(FailureAction.Reload, policy.Decide(FailureKind.RenderExited, T0.AddSeconds(11)));
    }

    [Fact]
    public void A_short_hang_is_waited_out()
    {
        var policy = new ProcessFailurePolicy();

        Assert.Equal(FailureAction.LogOnly, policy.Decide(FailureKind.RenderUnresponsive, T0));
        Assert.Equal(FailureAction.LogOnly, policy.Decide(FailureKind.RenderUnresponsive, T0.AddSeconds(5)));
        Assert.Equal(FailureAction.LogOnly, policy.Decide(FailureKind.RenderUnresponsive, T0.AddSeconds(10)));
    }

    [Fact]
    public void A_hang_lasting_thirty_seconds_reloads_once()
    {
        var policy = new ProcessFailurePolicy();
        for (var s = 0; s < 30; s += 5) Assert.Equal(FailureAction.LogOnly, policy.Decide(FailureKind.RenderUnresponsive, T0.AddSeconds(s)));

        Assert.Equal(FailureAction.Reload, policy.Decide(FailureKind.RenderUnresponsive, T0.AddSeconds(30)));
        Assert.Equal(FailureAction.LogOnly, policy.Decide(FailureKind.RenderUnresponsive, T0.AddSeconds(35)));
    }

    [Fact]
    public void A_new_hang_after_a_quiet_gap_starts_over()
    {
        var policy = new ProcessFailurePolicy();
        policy.Decide(FailureKind.RenderUnresponsive, T0);

        Assert.Equal(FailureAction.LogOnly, policy.Decide(FailureKind.RenderUnresponsive, T0.AddMinutes(2)));
    }

    [Fact]
    public void A_message_from_the_ui_ends_the_hang()
    {
        var policy = new ProcessFailurePolicy();
        policy.Decide(FailureKind.RenderUnresponsive, T0);
        policy.Decide(FailureKind.RenderUnresponsive, T0.AddSeconds(10));
        policy.NoteAlive();

        Assert.Equal(FailureAction.LogOnly, policy.Decide(FailureKind.RenderUnresponsive, T0.AddSeconds(31)));
    }

    [Fact]
    public void Third_real_crash_within_a_minute_stops_the_ui()
    {
        var policy = new ProcessFailurePolicy();

        Assert.Equal(FailureAction.Recreate, policy.Decide(FailureKind.BrowserExited, T0));
        Assert.Equal(FailureAction.Reload, policy.Decide(FailureKind.RenderExited, T0.AddSeconds(10)));
        Assert.Equal(FailureAction.Stop, policy.Decide(FailureKind.RenderExited, T0.AddSeconds(20)));
    }
}
