using Godbless.Core.Shell;

namespace Godbless.Tests.Shell;

public sealed class ZOrderPolicyTests
{
    private static readonly Rect Side = new(-1920, 357, 1920, 1080);

    [Fact]
    public void Visible_strip_that_lost_topmost_is_raised_again()
    {
        Assert.Equal(ZOrderAction.Raise, ZOrderPolicy.Decide(ShellLayout.Strip, visible: true, isTopmost: false, fullscreenOnScreen: false));
    }

    [Fact]
    public void Topmost_strip_is_left_alone()
    {
        Assert.Equal(ZOrderAction.None, ZOrderPolicy.Decide(ShellLayout.Strip, visible: true, isTopmost: true, fullscreenOnScreen: false));
    }

    [Fact]
    public void Strip_steps_back_while_a_fullscreen_window_covers_its_screen()
    {
        // Ekran goruntusu 2026-11-25: serit tam ekran YouTube videosunun ustunde kaliyordu.
        Assert.Equal(ZOrderAction.Lower, ZOrderPolicy.Decide(ShellLayout.Strip, visible: true, isTopmost: true, fullscreenOnScreen: true));
        Assert.Equal(ZOrderAction.None, ZOrderPolicy.Decide(ShellLayout.Strip, visible: true, isTopmost: false, fullscreenOnScreen: true));
    }

    [Fact]
    public void Full_layout_and_hidden_panel_are_not_touched()
    {
        Assert.Equal(ZOrderAction.None, ZOrderPolicy.Decide(ShellLayout.Full, visible: true, isTopmost: false, fullscreenOnScreen: false));
        Assert.Equal(ZOrderAction.None, ZOrderPolicy.Decide(ShellLayout.Strip, visible: false, isTopmost: false, fullscreenOnScreen: false));
    }

    [Fact]
    public void A_window_covering_the_whole_screen_counts_as_fullscreen()
    {
        Assert.True(ZOrderPolicy.Covers(new Rect(-1920, 357, 1920, 1080), Side));
        Assert.True(ZOrderPolicy.Covers(new Rect(-1928, 349, 1936, 1096), Side)); // kenarlari tasan cerceve
    }

    [Fact]
    public void A_maximized_window_does_not_count_as_fullscreen()
    {
        // Buyutulmus pencere calisma alanini kaplar (gorev cubugu ve serit haric), ekranin tamamini degil.
        Assert.False(ZOrderPolicy.Covers(new Rect(-1920, 357, 1520, 1032), Side));
        Assert.False(ZOrderPolicy.Covers(new Rect(0, 0, 2560, 1440), Side));
    }
}
