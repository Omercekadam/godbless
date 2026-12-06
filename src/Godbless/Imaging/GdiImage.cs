using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Godbless.Core.Imaging;

namespace Godbless.Imaging;

// GDI+ ile cozme/kodlama; hesaplar Core'daki ImageMath'te. Pikseller BGRA (on carpilmamis).
internal static class GdiImage
{
    public static (byte[] Bgra, int W, int H)? Decode(string path, int maxLongSide)
    {
        try
        {
            using var fs = File.OpenRead(path);
            using var src = Image.FromStream(fs, useEmbeddedColorManagement: false, validateImageData: true);
            ApplyOrientation(src);
            var (w, h) = ImageMath.Fit(src.Width, src.Height, maxLongSide);
            return Resample(src, w, h);
        }
        catch (Exception ex) when (ex is ArgumentException or ExternalException or IOException or UnauthorizedAccessException or OutOfMemoryException)
        {
            return null; // GDI+ bozuk dosyada OutOfMemoryException atar
        }
    }

    public static (byte[] Bgra, int W, int H) Scale(byte[] bgra, int w, int h, int newW, int newH)
    {
        using var src = ToBitmap(bgra, w, h);
        return Resample(src, newW, newH);
    }

    public static byte[] EncodeJpeg(byte[] bgra, int w, int h, int quality)
    {
        using var bmp = ToBitmap(bgra, w, h);
        using var rgb = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(rgb)) g.DrawImageUnscaled(bmp, 0, 0);
        var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var args = new EncoderParameters(1);
        args.Param[0] = new EncoderParameter(Encoder.Quality, (long)quality);
        using var ms = new MemoryStream();
        rgb.Save(ms, codec, args);
        return ms.ToArray();
    }

    public static byte[] EncodePng(byte[] bgra, int w, int h)
    {
        using var bmp = ToBitmap(bgra, w, h);
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }

    private static (byte[], int, int) Resample(Image src, int w, int h)
    {
        using var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(dst))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using var attrs = new ImageAttributes();
            attrs.SetWrapMode(WrapMode.TileFlipXY); // kenarda koyu cizgi olmasin
            g.DrawImage(src, new Rectangle(0, 0, w, h), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, attrs);
        }
        return (Bytes(dst), w, h);
    }

    private static byte[] Bytes(Bitmap bmp)
    {
        var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var result = new byte[bmp.Width * bmp.Height * 4];
            for (var y = 0; y < bmp.Height; y++)
                Marshal.Copy(data.Scan0 + y * data.Stride, result, y * bmp.Width * 4, bmp.Width * 4);
            return result;
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    private static Bitmap ToBitmap(byte[] bgra, int w, int h)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (var y = 0; y < h; y++) Marshal.Copy(bgra, y * w * 4, data.Scan0 + y * data.Stride, w * 4);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
        return bmp;
    }

    // Telefon fotograflari EXIF yonuyle gelir; ham hali yan yatik gorunurdu.
    private static void ApplyOrientation(Image img)
    {
        const int OrientationId = 0x0112;
        if (!img.PropertyIdList.Contains(OrientationId)) return;
        var value = img.GetPropertyItem(OrientationId)?.Value;
        if (value is not { Length: > 0 }) return;
        var flip = value[0] switch
        {
            2 => RotateFlipType.RotateNoneFlipX,
            3 => RotateFlipType.Rotate180FlipNone,
            4 => RotateFlipType.Rotate180FlipX,
            5 => RotateFlipType.Rotate90FlipX,
            6 => RotateFlipType.Rotate90FlipNone,
            7 => RotateFlipType.Rotate270FlipX,
            8 => RotateFlipType.Rotate270FlipNone,
            _ => RotateFlipType.RotateNoneFlipNone,
        };
        if (flip != RotateFlipType.RotateNoneFlipNone) img.RotateFlip(flip);
    }
}
