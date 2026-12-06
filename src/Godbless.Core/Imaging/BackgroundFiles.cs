using System.Globalization;

namespace Godbless.Core.Imaging;

// Ozel arka plan dosyalari (tema plani Task 2): kucultulmus gorsel, bulanik kopya ve parlaklik. Orijinal yol saklanmaz.
public static class BackgroundFiles
{
    public const string Image = "background.jpg";
    public const string Blurred = "background-blur.jpg";
    public const string Meta = "background.txt";

    public static string ToDataUrl(byte[] jpeg) => "data:image/jpeg;base64," + Convert.ToBase64String(jpeg);

    public static string ToPngDataUrl(byte[] png) => "data:image/png;base64," + Convert.ToBase64String(png);
}

public sealed record StoredBackground(byte[] Image, byte[] Blurred, double Luminance);

// Once uc gecici dosya yazilir, sonra yerlerine tasinir: yazma yarida kalirsa eski arka plan bozulmaz.
public sealed class BackgroundStore(string dir)
{
    private string P(string name) => Path.Combine(dir, name);

    public StoredBackground? Read()
    {
        try
        {
            if (!File.Exists(P(BackgroundFiles.Image)) || !File.Exists(P(BackgroundFiles.Blurred))) return null;
            var lum = File.Exists(P(BackgroundFiles.Meta))
                && double.TryParse(File.ReadAllText(P(BackgroundFiles.Meta)), NumberStyles.Float, CultureInfo.InvariantCulture, out var l)
                ? Math.Clamp(l, 0, 1) : 0.5;
            return new StoredBackground(File.ReadAllBytes(P(BackgroundFiles.Image)), File.ReadAllBytes(P(BackgroundFiles.Blurred)), lum);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void Replace(byte[] image, byte[] blurred, double luminance)
    {
        Directory.CreateDirectory(dir);
        string[] names = [BackgroundFiles.Image, BackgroundFiles.Blurred, BackgroundFiles.Meta];
        try
        {
            File.WriteAllBytes(P(names[0] + ".tmp"), image);
            File.WriteAllBytes(P(names[1] + ".tmp"), blurred);
            File.WriteAllText(P(names[2] + ".tmp"), luminance.ToString("0.###", CultureInfo.InvariantCulture));
        }
        catch
        {
            foreach (var n in names) TryDelete(P(n + ".tmp"));
            throw;
        }
        foreach (var n in names) File.Move(P(n + ".tmp"), P(n), overwrite: true);
    }

    public void Remove()
    {
        foreach (var n in new[] { BackgroundFiles.Image, BackgroundFiles.Blurred, BackgroundFiles.Meta }) TryDelete(P(n));
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // silinemeyen gecici dosya sonraki yazmada ezilir
        }
    }
}
