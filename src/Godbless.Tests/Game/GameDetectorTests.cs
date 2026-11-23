using Godbless.Core.Game;

namespace Godbless.Tests.Game;

public sealed class GameDetectorTests
{
    private static readonly DateTimeOffset T0 = new(2026, 11, 23, 21, 0, 0, TimeSpan.Zero);
    private static readonly Func<string, bool> Alive = _ => true;

    private static GameDetector Detector() => new(GameDetector.DefaultExceptions, TimeSpan.FromSeconds(5));

    private static GameSignal S(QunsState quns, string? process, bool covers = true, bool primary = true, double atSeconds = 0) =>
        new(quns, process, covers, primary, T0.AddSeconds(atSeconds));

    [Fact]
    public void Exclusive_fullscreen_on_primary_enters()
    {
        var state = Detector().Update(S(QunsState.RunningD3DFullScreen, "cs2"), Alive);

        Assert.Equal(new GameState(true, "cs2"), state);
    }

    [Fact]
    public void Borderless_covering_primary_enters()
    {
        Assert.True(Detector().Update(S(QunsState.Busy, "cs2"), Alive).Active);
    }

    [Theory]
    [InlineData("opera")]
    [InlineData("Opera.exe")]
    [InlineData("chrome")]
    public void Fullscreen_browser_is_excepted(string process)
    {
        Assert.False(Detector().Update(S(QunsState.Busy, process), Alive).Active);
    }

    [Fact]
    public void Desktop_with_accepts_does_not_enter()
    {
        Assert.False(Detector().Update(S(QunsState.AcceptsNotifications, "explorer"), Alive).Active);
    }

    [Fact]
    public void Game_on_side_screen_does_not_enter()
    {
        Assert.False(Detector().Update(S(QunsState.Busy, "cs2", primary: false), Alive).Active);
    }

    [Fact]
    public void Busy_alt_tab_keeps_active()
    {
        var detector = Detector();
        detector.Update(S(QunsState.Busy, "cs2"), Alive);

        var state = detector.Update(S(QunsState.Busy, "claude", covers: false, atSeconds: 10), Alive);

        Assert.Equal(new GameState(true, "cs2"), state);
    }

    [Fact]
    public void Exits_after_five_seconds_of_accepts()
    {
        var detector = Detector();
        detector.Update(S(QunsState.RunningD3DFullScreen, "cs2"), Alive);

        Assert.True(detector.Update(S(QunsState.AcceptsNotifications, "explorer", atSeconds: 1), Alive).Active);
        Assert.True(detector.Update(S(QunsState.AcceptsNotifications, "explorer", atSeconds: 5.9), Alive).Active);
        Assert.Equal(new GameState(false, null), detector.Update(S(QunsState.AcceptsNotifications, "explorer", atSeconds: 6), Alive));
    }

    [Fact]
    public void Short_accepts_flicker_does_not_exit()
    {
        var detector = Detector();
        detector.Update(S(QunsState.RunningD3DFullScreen, "cs2"), Alive);
        detector.Update(S(QunsState.AcceptsNotifications, "explorer", atSeconds: 1), Alive);
        detector.Update(S(QunsState.AcceptsNotifications, "explorer", atSeconds: 4), Alive);
        detector.Update(S(QunsState.RunningD3DFullScreen, "cs2", atSeconds: 5), Alive);

        // Sayac sifirlandi: yeni bir 5 sn gerekiyor
        Assert.True(detector.Update(S(QunsState.AcceptsNotifications, "explorer", atSeconds: 8), Alive).Active);
    }

    [Fact]
    public void Process_exit_exits_immediately()
    {
        var detector = Detector();
        detector.Update(S(QunsState.Busy, "cs2"), Alive);

        var state = detector.Update(S(QunsState.Busy, "explorer", atSeconds: 1), p => p != "cs2");

        Assert.False(state.Active);
    }

    [Fact]
    public void Exceptions_can_be_replaced()
    {
        var detector = Detector();
        detector.SetExceptions(["cs2"]);

        Assert.False(detector.Update(S(QunsState.Busy, "cs2"), Alive).Active);
        Assert.True(detector.Update(S(QunsState.Busy, "opera", atSeconds: 1), Alive).Active);
    }
}
