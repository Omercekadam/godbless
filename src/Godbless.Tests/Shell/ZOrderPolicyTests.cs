using Godbless.Core.Shell;

namespace Godbless.Tests.Shell;

public sealed class ZOrderPolicyTests
{
    [Fact]
    public void Visible_strip_that_lost_topmost_is_raised_again()
    {
        Assert.True(ZOrderPolicy.NeedsTopmost(ShellLayout.Strip, visible: true, isTopmost: false));
    }

    [Fact]
    public void Topmost_strip_is_left_alone()
    {
        Assert.False(ZOrderPolicy.NeedsTopmost(ShellLayout.Strip, visible: true, isTopmost: true));
    }

    [Fact]
    public void Full_layout_stays_in_the_back()
    {
        Assert.False(ZOrderPolicy.NeedsTopmost(ShellLayout.Full, visible: true, isTopmost: false));
    }

    [Fact]
    public void Hidden_panel_is_not_touched()
    {
        Assert.False(ZOrderPolicy.NeedsTopmost(ShellLayout.Strip, visible: false, isTopmost: false));
    }
}
