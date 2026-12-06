using Godbless.Core.Imaging;

namespace Godbless.Tests.Imaging;

public sealed class ImageMathTests
{
    [Fact]
    public void Fit_keeps_ratio_and_never_upscales()
    {
        Assert.Equal((2560, 1440), ImageMath.Fit(5120, 2880, 2560));
        Assert.Equal((800, 600), ImageMath.Fit(800, 600, 2560));
        Assert.Equal((1440, 2560), ImageMath.Fit(2880, 5120, 2560));
    }

    [Fact]
    public void Fit_never_returns_zero_side()
    {
        Assert.Equal((2560, 13), ImageMath.Fit(10000, 50, 2560));
        Assert.Equal((2560, 1), ImageMath.Fit(100000, 10, 2560));
        Assert.Equal((1, 128), ImageMath.Fit(1, 5000, 128));
    }

    [Fact]
    public void BoxBlur_spreads_single_white_pixel()
    {
        const int w = 5, h = 5;
        var px = new byte[w * h * 4];
        for (var i = 3; i < px.Length; i += 4) px[i] = 255;
        var c = (2 * w + 2) * 4;
        px[c] = px[c + 1] = px[c + 2] = 255;

        ImageMath.BoxBlur(px, w, h, 1);

        Assert.InRange(px[c], 1, 254);
        Assert.True(px[(2 * w + 1) * 4] > 0); // sol komsu
        Assert.Equal(0, px[0]); // kose
        Assert.Equal(255, px[3]); // alfa korunur
    }

    [Fact]
    public void AverageLuminance_of_black_and_white()
    {
        byte[] black = [0, 0, 0, 255, 0, 0, 0, 255];
        byte[] white = [255, 255, 255, 255, 255, 255, 255, 255];
        Assert.Equal(0, ImageMath.AverageLuminance(black), 3);
        Assert.Equal(1, ImageMath.AverageLuminance(white), 3);
    }

    [Fact]
    public void Rules_accept_only_allowed_types_and_sizes()
    {
        Assert.False(ImageRules.IsBackgroundFile("a.webp", 1));
        Assert.True(ImageRules.IsBackgroundFile("a.JPG", 30 * 1024 * 1024));
        Assert.False(ImageRules.IsBackgroundFile("a.jpg", 30 * 1024 * 1024 + 1));
        Assert.True(ImageRules.IsBackgroundFile(@"C:\x\a.bmp", 10));
        Assert.True(ImageRules.IsIconFile("a.png", 5 * 1024 * 1024));
        Assert.False(ImageRules.IsIconFile("a.png", 5 * 1024 * 1024 + 1));
        Assert.False(ImageRules.IsIconFile("a.bmp", 10));
        Assert.False(ImageRules.IsIconFile("a.png", 0));
    }
}
