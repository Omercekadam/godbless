using Godbless.Core.Shell;

namespace Godbless.Tests.Shell;

public sealed class PlacementCalculatorTests
{
    private static readonly ScreenInfo Side = new("yan", 1, "DISPLAY2", new Rect(-1920, 357, 1920, 1080), new Rect(-1920, 357, 1920, 1080), false, 1.0);
    private static readonly ScreenInfo Main = new("ana", 2, "DISPLAY1", new Rect(0, 0, 2560, 1440), new Rect(0, 0, 2560, 1392), true, 1.0);
    private static readonly IReadOnlyList<ScreenInfo> Screens = [Side, Main];

    [Fact]
    public void Strip_right_on_side_screen()
    {
        var result = PlacementCalculator.Calculate(new ShellPlacement("yan", ShellLayout.Strip, ShellEdge.Right, 400), Screens);

        Assert.True(result.Visible);
        Assert.Equal(new Rect(-400, 357, 400, 1080), result.Window);
    }

    [Fact]
    public void Strip_width_scales_with_dpi()
    {
        var scaled = Side with { Scale = 1.25 };

        var result = PlacementCalculator.Calculate(new ShellPlacement("yan", ShellLayout.Strip, ShellEdge.Right, 400), [scaled, Main]);

        Assert.Equal(500, result.Window!.Width);
        Assert.Equal(-500, result.Window.X);
    }

    [Fact]
    public void Strip_left_edge()
    {
        var result = PlacementCalculator.Calculate(new ShellPlacement("yan", ShellLayout.Strip, ShellEdge.Left, 400), Screens);

        Assert.Equal(-1920, result.Window!.X);
    }

    [Fact]
    public void Strip_does_not_cover_a_bottom_taskbar()
    {
        var withTaskbar = Side with { WorkArea = new Rect(-1920, 357, 1920, 1032) };

        var result = PlacementCalculator.Calculate(new ShellPlacement("yan", ShellLayout.Strip, ShellEdge.Right, 400), [withTaskbar, Main]);

        Assert.Equal(new Rect(-400, 357, 400, 1032), result.Window);
    }

    [Fact]
    public void Full_uses_work_area()
    {
        var result = PlacementCalculator.Calculate(new ShellPlacement("ana", ShellLayout.Full, ShellEdge.Right, 400), Screens);

        Assert.Equal(new Rect(0, 0, 2560, 1392), result.Window);
    }

    [Fact]
    public void Missing_screen_hides_and_never_moves()
    {
        var result = PlacementCalculator.Calculate(new ShellPlacement("cikarilmis", ShellLayout.Strip, ShellEdge.Right, 400), Screens);

        Assert.False(result.Visible);
        Assert.Equal("screen-missing", result.HiddenReason);
        Assert.Null(result.Window);
    }

    [Fact]
    public void Drop_resolves_screen_and_edge_by_center()
    {
        Assert.Equal(("yan", ShellEdge.Left), PlacementCalculator.ResolveDrop(new Rect(-1900, 400, 400, 1000), Screens));
        Assert.Equal(("ana", ShellEdge.Right), PlacementCalculator.ResolveDrop(new Rect(2200, 200, 400, 1000), Screens));
    }

    [Fact]
    public void Drop_outside_all_screens_picks_nearest()
    {
        // Merkez (-2500, 900): yan ekranin solunda, hicbir ekranin icinde degil
        Assert.Equal(("yan", ShellEdge.Left), PlacementCalculator.ResolveDrop(new Rect(-2700, 400, 400, 1000), Screens));
    }
}
