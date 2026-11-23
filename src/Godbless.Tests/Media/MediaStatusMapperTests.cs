using Godbless.Core.Media;

namespace Godbless.Tests.Media;

public sealed class MediaStatusMapperTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 23, 22, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(4, "playing")]
    [InlineData(5, "paused")]
    [InlineData(0, "stopped")]
    [InlineData(2, "stopped")]
    [InlineData(3, "stopped")]
    public void Maps_playback_status(int status, string expected)
    {
        Assert.Equal(expected, MediaStatusMapper.Map(status));
    }

    [Theory]
    [InlineData("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify", "Spotify")]
    [InlineData("Spotify.exe", "Spotify")]
    [InlineData("Chrome", "Chrome")]
    [InlineData("msedge.exe", "Edge")]
    [InlineData("opera.exe", "Opera")]
    [InlineData("Some.Player_abc!App", "Some.Player_abc")]
    [InlineData("vlc.exe", "vlc")]
    public void Friendly_app_name(string aumid, string expected)
    {
        Assert.Equal(expected, MediaStatusMapper.FriendlyApp(aumid));
    }

    [Fact]
    public void Playing_position_is_extrapolated_from_last_update()
    {
        var pos = MediaTimeline.PositionMs(60_000, Now.AddSeconds(-5), playing: true, durationMs: 200_000, Now);

        Assert.Equal(65_000, pos);
    }

    [Fact]
    public void Paused_position_is_not_extrapolated()
    {
        Assert.Equal(60_000, MediaTimeline.PositionMs(60_000, Now.AddSeconds(-5), playing: false, durationMs: 200_000, Now));
    }

    [Fact]
    public void Unset_last_update_is_not_extrapolated()
    {
        Assert.Equal(60_000, MediaTimeline.PositionMs(60_000, new DateTimeOffset(1601, 1, 1, 0, 0, 0, TimeSpan.Zero), playing: true, durationMs: 200_000, Now));
    }

    [Fact]
    public void Position_is_clamped_to_duration_and_zero()
    {
        Assert.Equal(200_000, MediaTimeline.PositionMs(199_000, Now.AddSeconds(-30), playing: true, durationMs: 200_000, Now));
        Assert.Equal(0, MediaTimeline.PositionMs(-5, Now, playing: false, durationMs: 200_000, Now));
    }

    [Fact]
    public void Art_retry_allows_eight_attempts_per_track()
    {
        var policy = new ArtRetryPolicy(maxAttempts: 8);
        var attempts = Enumerable.Range(0, 10).Count(_ => policy.ShouldTry("spotify|Şarkı|Sanatçı"));

        Assert.Equal(8, attempts);
    }

    [Fact]
    public void Art_retry_resets_on_track_change_and_stops_after_success()
    {
        var policy = new ArtRetryPolicy(maxAttempts: 8);
        for (var i = 0; i < 8; i++) policy.ShouldTry("a");

        Assert.True(policy.ShouldTry("b"));
        policy.Loaded("b");
        Assert.False(policy.ShouldTry("b"));
    }
}
