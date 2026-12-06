namespace Godbless.Core.Imaging;

// Arka plan ve kisayol simgesi icin saf goruntu hesaplari (tema plani Task 1). Pikseller BGRA, satir satir.
public static class ImageMath
{
    // Orani korur, buyutmez; hicbir kenar 0 olmaz.
    public static (int W, int H) Fit(int w, int h, int maxLongSide)
    {
        if (w <= 0 || h <= 0) throw new ArgumentOutOfRangeException(nameof(w));
        var longSide = Math.Max(w, h);
        if (longSide <= maxLongSide) return (w, h);
        var scale = (double)maxLongSide / longSide;
        return (Math.Max(1, (int)Math.Round(w * scale)), Math.Max(1, (int)Math.Round(h * scale)));
    }

    // Iki gecisli (yatay, dikey) kutu bulanikligi; kenarda pencere goruntu icine kirpilir. Alfa dokunulmaz.
    public static void BoxBlur(byte[] bgra, int w, int h, int radius)
    {
        if (radius <= 0) return;
        var tmp = new byte[bgra.Length];
        Pass(bgra, tmp, w, h, radius, horizontal: true);
        Pass(tmp, bgra, w, h, radius, horizontal: false);
    }

    private static void Pass(byte[] src, byte[] dst, int w, int h, int r, bool horizontal)
    {
        var lines = horizontal ? h : w;
        var len = horizontal ? w : h;
        for (var line = 0; line < lines; line++)
        {
            for (var i = 0; i < len; i++)
            {
                int b = 0, g = 0, rr = 0, n = 0;
                for (var k = Math.Max(0, i - r); k <= Math.Min(len - 1, i + r); k++)
                {
                    var p = Index(horizontal, line, k, w);
                    b += src[p];
                    g += src[p + 1];
                    rr += src[p + 2];
                    n++;
                }
                var o = Index(horizontal, line, i, w);
                dst[o] = (byte)(b / n);
                dst[o + 1] = (byte)(g / n);
                dst[o + 2] = (byte)(rr / n);
                dst[o + 3] = src[o + 3];
            }
        }
    }

    private static int Index(bool horizontal, int line, int i, int w) => (horizontal ? line * w + i : i * w + line) * 4;

    // 0..1; sRGB agirliklari (dogrusallastirma yok: yalnizca kaba bir "parlak mi" olcusu).
    public static double AverageLuminance(byte[] bgra)
    {
        if (bgra.Length < 4) return 0;
        double sum = 0;
        var n = bgra.Length / 4;
        for (var i = 0; i < n * 4; i += 4) sum += 0.0722 * bgra[i] + 0.7152 * bgra[i + 1] + 0.2126 * bgra[i + 2];
        return sum / n / 255.0;
    }
}

public static class ImageRules
{
    public const long MaxBackgroundBytes = 30L * 1024 * 1024;
    public const long MaxIconBytes = 5L * 1024 * 1024;
    private static readonly string[] BackgroundExt = [".jpg", ".jpeg", ".png", ".bmp"];
    private static readonly string[] IconExt = [".png", ".jpg", ".jpeg"];

    public static bool IsBackgroundFile(string path, long bytes) => Allowed(path, bytes, BackgroundExt, MaxBackgroundBytes);

    public static bool IsIconFile(string path, long bytes) => Allowed(path, bytes, IconExt, MaxIconBytes);

    private static bool Allowed(string path, long bytes, string[] ext, long max) =>
        bytes is > 0 && bytes <= max && ext.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
}
