using Godbless.Core.Audio;
using Godbless.Core.Bridge;

namespace Godbless.Tests.Audio;

public sealed class AudioTests
{
    [Fact]
    public void Volume_is_clamped_and_rounded()
    {
        Assert.Equal(0.5f, AudioMath.Clamp(0.4999));
        Assert.Equal(1f, AudioMath.Clamp(3));
        Assert.Equal(0f, AudioMath.Clamp(double.NaN));
    }

    [Fact]
    public void Sessions_are_grouped_per_process_and_system_sounds_hidden()
    {
        var apps = AudioMath.Group(
        [
            new(0, "", "sistem sesleri", 1, false),
            new(42, "discord", "", 0.4f, true),
            new(42, "discord", "", 0.8f, false),
            new(7, "Spotify", "Spotify", 0.3f, true),
        ]);

        Assert.Equal([new AudioApp("42", "Discord", 0.8, false), new AudioApp("7", "Spotify", 0.3, true)], apps);
    }

    [Fact]
    public void App_commands_need_a_pid_and_endpoint_commands_must_not_have_one()
    {
        Assert.True(new AudioSetVolumeCommand("app", "42", 0.5).IsValid());
        Assert.False(new AudioSetVolumeCommand("app", null, 0.5).IsValid());
        Assert.False(new AudioSetVolumeCommand("output", "42", 0.5).IsValid());
        Assert.False(new AudioSetVolumeCommand("output", null, 1.5).IsValid());
        Assert.False(new AudioSetMuteCommand("app", "abc", true).IsValid());
        Assert.True(new AudioSetMuteCommand("input", null, true).IsValid());
    }
}
