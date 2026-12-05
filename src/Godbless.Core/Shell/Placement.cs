namespace Godbless.Core.Shell;

public enum ShellLayout { Strip, Full }

public enum ShellEdge { Left, Right }

public sealed record ShellPlacement(string ScreenId, ShellLayout Layout, ShellEdge Edge, int WidthDip);

public sealed record PlacementResult(bool Visible, Rect? Window, string? HiddenReason);

public static class PlacementCalculator
{
    // Serit: yatayda monitorun kenarina yapisir (kendi ayirdigi alan calisma alanini daraltsa da kaymaz),
    // dikeyde calisma alanini kullanir (yan ekrandaki gorev cubugunu ortmez). Tam: calisma alani.
    // Secili ekran yoksa panel gizlenir; asla baska bir ekrana tasinmaz.
    public static PlacementResult Calculate(ShellPlacement placement, IReadOnlyList<ScreenInfo> screens)
    {
        var screen = screens.FirstOrDefault(s => s.Id == placement.ScreenId);
        if (screen is null) return new PlacementResult(false, null, "screen-missing");

        if (placement.Layout == ShellLayout.Full) return new PlacementResult(true, screen.WorkArea, null);

        var width = (int)Math.Round(placement.WidthDip * screen.Scale);
        var x = placement.Edge == ShellEdge.Right ? screen.Bounds.X + screen.Bounds.Width - width : screen.Bounds.X;
        return new PlacementResult(true, new Rect(x, screen.WorkArea.Y, width, screen.WorkArea.Height), null);
    }

    // Birakilan pencerenin merkezi hangi ekrandaysa (yoksa en yakini) o ekran; kenar, merkezin ekranin hangi yarisinda kaldigina gore.
    public static (string ScreenId, ShellEdge Edge)? ResolveDrop(Rect window, IReadOnlyList<ScreenInfo> screens)
    {
        if (screens.Count == 0) return null;
        var cx = window.X + window.Width / 2.0;
        var cy = window.Y + window.Height / 2.0;

        var screen = screens.FirstOrDefault(s => Contains(s.Bounds, cx, cy)) ?? screens.MinBy(s => DistanceSquared(s.Bounds, cx, cy))!;
        var edge = cx < screen.Bounds.X + screen.Bounds.Width / 2.0 ? ShellEdge.Left : ShellEdge.Right;
        return (screen.Id, edge);
    }

    private static bool Contains(Rect r, double x, double y) => x >= r.X && x < r.X + r.Width && y >= r.Y && y < r.Y + r.Height;

    private static double DistanceSquared(Rect r, double x, double y)
    {
        var dx = Math.Max(Math.Max(r.X - x, 0), x - (r.X + r.Width));
        var dy = Math.Max(Math.Max(r.Y - y, 0), y - (r.Y + r.Height));
        return dx * dx + dy * dy;
    }
}
