using Godbless.Core.Media;

namespace Godbless.Tests.Media;

public sealed class BeatDetectorTests
{
    private const int Sr = 48_000;

    // Sentetik sinyal: her periyotta 60 Hz bas darbesi (80 ms) + hafif gurultu.
    private static float[] Pulses(double seconds, double periodMs, float amp = 0.8f, int seed = 1)
    {
        var rng = new Random(seed);
        var n = (int)(seconds * Sr);
        var x = new float[n];
        var period = (int)(periodMs / 1000 * Sr);
        var pulse = (int)(0.08 * Sr);
        for (var i = 0; i < n; i++)
        {
            var inPulse = i % period;
            var env = inPulse < pulse ? 1.0 - (double)inPulse / pulse : 0;
            x[i] = (float)(amp * env * Math.Sin(2 * Math.PI * 60 * i / Sr) + 0.01 * (rng.NextDouble() * 2 - 1));
        }
        return x;
    }

    private static (List<(long At, double Strength)> Beats, List<(long At, double Level)> Levels) Run(float[] x, int chunk = 480)
    {
        var d = new BeatDetector(Sr);
        var beats = new List<(long, double)>();
        var levels = new List<(long, double)>();
        long pos = 0;
        d.Beat += s => beats.Add((pos * 1000 / Sr, s));
        d.Level += l => levels.Add((pos * 1000 / Sr, l));
        for (var i = 0; i < x.Length; i += chunk)
        {
            var len = Math.Min(chunk, x.Length - i);
            pos = i + len;
            d.Process(x.AsSpan(i, len));
        }
        return (beats, levels);
    }

    [Fact]
    public void Finds_120_bpm_bass_pulses()
    {
        var (beats, _) = Run(Pulses(8, 500));
        var late = beats.Where(b => b.At > 1500).ToList();
        Assert.InRange(late.Count, 12, 14);
        for (var i = 1; i < late.Count; i++) Assert.InRange(late[i].At - late[i - 1].At, 475, 525);
    }

    // Spotify'in kendi sesi kisikken yakalanan ses de kuculur; vuruslar yine bulunmali.
    [Theory]
    [InlineData(0.1)]
    [InlineData(0.01)]
    [InlineData(0.001)]
    public void Finds_same_beats_at_low_volume(double volume)
    {
        var x = Pulses(8, 500);
        var expected = Run(x).Beats.Count;
        for (var i = 0; i < x.Length; i++) x[i] = (float)(x[i] * volume);
        Assert.Equal(expected, Run(x).Beats.Count);
    }

    [Fact]
    public void Silence_gives_no_beats() => Assert.Empty(Run(new float[5 * Sr]).Beats);

    [Fact]
    public void Steady_tone_gives_no_beats()
    {
        var x = new float[5 * Sr];
        for (var i = 0; i < x.Length; i++) x[i] = (float)(0.6 * Math.Sin(2 * Math.PI * 60 * i / Sr));
        Assert.DoesNotContain(Run(x).Beats, b => b.At > 1500);
    }

    [Fact]
    public void Refractory_blocks_beats_within_250_ms()
    {
        var beats = Run(Pulses(5, 100)).Beats;
        for (var i = 1; i < beats.Count; i++) Assert.True(beats[i].At - beats[i - 1].At >= 250);
    }

    [Fact]
    public void Level_rises_from_quiet_to_loud()
    {
        var quiet = Pulses(10, 500, 0.1f, 2);
        var loud = Pulses(10, 500, 0.8f, 3);
        var (_, levels) = Run([.. quiet, .. loud]);
        var beforeLoud = levels.Where(l => l.At <= 10_000).Select(l => l.Level).DefaultIfEmpty(0).Last();
        Assert.True(levels.Where(l => l.At > 10_000).Max(l => l.Level) > beforeLoud + 0.3);
        foreach (var g in levels.GroupBy(l => l.At / 1000)) Assert.True(g.Count() <= 4);
    }

    [Fact]
    public void Strength_is_between_0_and_1()
    {
        foreach (var (_, s) in Run(Pulses(6, 500, 1f)).Beats) Assert.InRange(s, 0, 1);
    }
}
