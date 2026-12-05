namespace Godbless.Core.Shell;

public sealed record Rect(int X, int Y, int Width, int Height);

// Id: monitorun kalici aygit arayuzu yolu; Index: soldan saga 1'den baslayan sira.
public sealed record ScreenInfo(string Id, int Index, string Name, Rect Bounds, Rect WorkArea, bool Primary, double Scale);
