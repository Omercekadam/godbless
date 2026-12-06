using Godbless.Core.Media;

namespace Godbless.Tests.Media;

public sealed class MediaProcessTests
{
    [Fact]
    public void Exe_aumid_gives_exe_name() => Assert.Equal(("Spotify", (string?)null), MediaProcess.Parse("Spotify.exe"));

    [Fact]
    public void Exe_aumid_is_case_insensitive() => Assert.Equal("chrome", MediaProcess.Parse("chrome.EXE").ExeName);

    [Fact]
    public void Packaged_aumid_gives_family() =>
        Assert.Equal(((string?)null, "SpotifyAB.SpotifyMusic_zpdnekdrzrea0"), MediaProcess.Parse("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify"));

    [Theory]
    [InlineData(@"C:\Program Files\x.exe")]
    [InlineData("a/b.exe")]
    [InlineData("..exe")]
    [InlineData("../x.exe")]
    [InlineData("")]
    [InlineData("!App")]
    [InlineData("Fam_x!")]
    [InlineData("noextension")]
    public void Invalid_or_path_aumid_gives_nothing(string aumid) => Assert.Equal(((string?)null, (string?)null), MediaProcess.Parse(aumid));

    [Fact]
    public void PickRoot_takes_first_without_parent_in_list() =>
        Assert.Equal(10, MediaProcess.PickRoot([(11, 10), (10, 4), (12, 10)]));

    // Paketli Spotify: SpotifyLauncher ayri kok (alt sureci yok), sesi Spotify.exe agaci calar.
    [Fact]
    public void PickRoot_prefers_root_with_most_children() =>
        Assert.Equal(24840, MediaProcess.PickRoot([(20560, 5424), (24840, 15412), (6716, 24840), (31496, 24840)]));

    [Fact]
    public void PickRoot_empty_is_null() => Assert.Null(MediaProcess.PickRoot([]));

    [Fact]
    public void Retry_waits_five_seconds_after_failure()
    {
        var p = new CaptureRetryPolicy();
        var t0 = DateTimeOffset.UnixEpoch;
        Assert.True(p.ShouldRetry(t0));
        p.Failed(t0);
        Assert.False(p.ShouldRetry(t0.AddSeconds(4)));
        Assert.True(p.ShouldRetry(t0.AddSeconds(5)));
    }

    [Fact]
    public void Retry_logs_only_first_of_consecutive_failures()
    {
        var p = new CaptureRetryPolicy();
        var t0 = DateTimeOffset.UnixEpoch;
        Assert.True(p.Failed(t0));
        Assert.False(p.Failed(t0.AddSeconds(5)));
        p.Succeeded();
        Assert.True(p.ShouldRetry(t0.AddSeconds(6)));
        Assert.True(p.Failed(t0.AddSeconds(6)));
    }
}
