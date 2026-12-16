using Godbless.Core.Media;

namespace Godbless.Tests.Media;

public sealed class SpectrumAnalyzerTests
{
    private const int Rate = 48000;

    private static List<int[]> Run(Func<int, double> sample, double seconds = 1)
    {
        var frames = new List<int[]>();
        var a = new SpectrumAnalyzer(Rate);
        a.Frame += frames.Add;
        var all = Enumerable.Range(0, (int)(Rate * seconds)).Select(i => (float)sample(i)).ToArray();
        // Ses karti paketleri gibi duzensiz parcalar.
        for (var i = 0; i < all.Length; i += 777) a.Process(all.AsSpan(i, Math.Min(777, all.Length - i)));
        return frames;
    }

    private static Func<int, double> Tone(double hz, double volume = 0.5) => i => volume * Math.Sin(2 * Math.PI * hz * i / Rate);

    private static int BandOf(double hz) => (int)(SpectrumAnalyzer.Bars * Math.Log(hz / 45) / Math.Log(12000.0 / 45));

    [Theory]
    [InlineData(100)]
    [InlineData(440)]
    [InlineData(3000)]
    public void Tone_peaks_at_its_place_and_leaves_the_rest_flat(double hz)
    {
        var bars = Run(Tone(hz))[^1];
        Assert.Equal(SpectrumAnalyzer.Bars, bars.Length);
        Assert.InRange(Array.IndexOf(bars, bars.Max()), BandOf(hz) - 1, BandOf(hz) + 1);
        Assert.True(bars.Max() >= 95);
        Assert.True(bars.Count(b => b == 0) > SpectrumAnalyzer.Bars / 2);
    }

    // Spotify kisikken yakalanan ses de kisiktir; gorunum ayni kalmali.
    [Fact]
    public void Low_volume_looks_the_same()
    {
        Assert.Equal(Run(Tone(440))[^1], Run(Tone(440, 0.0005))[^1]);
    }

    [Fact]
    public void About_thirty_frames_a_second()
    {
        Assert.InRange(Run(Tone(440)).Count, 28, 31);
    }

    [Fact]
    public void Silence_is_sent_once_as_zeros()
    {
        var frames = Run(_ => 0);
        Assert.All(Assert.Single(frames), b => Assert.Equal(0, b));
    }

    [Fact]
    public void Quiet_part_after_a_loud_one_is_lower()
    {
        var frames = Run(i => Tone(440, i < Rate ? 0.5 : 0.1)(i), 1.5);
        Assert.InRange(frames[^1].Max(), 20, 85);
    }
}
