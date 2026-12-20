using System.Security.Cryptography;

namespace Godbless.Core.Imaging;

// Fotograf karti: secilen gorsellerin kucultulmus kopyalari. Orijinal dosyaya dokunulmaz, yolu saklanmaz.
// Kimlik eklenme sirasini da tasir (zaman + rastgele); arayuz yalnizca kimlik gonderir, yol uretemez.
public sealed class PhotoStore(string dir)
{
    public const int Max = 100; // arayuzde MAX_PHOTOS (lib/photos/order.ts)

    public static bool IsId(string? id) => id is { Length: 24 } && id.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

    public IReadOnlyList<string> List()
    {
        try
        {
            if (!Directory.Exists(dir)) return [];
            return [.. Directory.EnumerateFiles(dir, "*.jpg").Select(f => Path.GetFileNameWithoutExtension(f)).Where(IsId).Order(StringComparer.Ordinal).Take(Max)];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    // Yer yoksa null.
    public string? Add(byte[] jpeg, DateTime utcNow)
    {
        if (List().Count >= Max) return null;
        Directory.CreateDirectory(dir);
        var id = utcNow.Ticks.ToString("x16") + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(4));
        var temp = PathOf(id) + ".tmp";
        File.WriteAllBytes(temp, jpeg);
        File.Move(temp, PathOf(id));
        return id;
    }

    public string? FileOf(string id) => IsId(id) && File.Exists(PathOf(id)) ? PathOf(id) : null;

    public byte[]? Read(string id) => IsId(id) ? ReadFile(PathOf(id)) : null;

    public byte[]? ReadThumb(string id) => IsId(id) ? ReadFile(ThumbOf(id)) : null;

    // Onizleme yalnizca hiz icindir; yazilamazsa sonraki istekte yeniden uretilir.
    public void SaveThumb(string id, byte[] jpeg)
    {
        if (FileOf(id) is null) return;
        try
        {
            Directory.CreateDirectory(Path.Combine(dir, "thumbs"));
            File.WriteAllBytes(ThumbOf(id) + ".tmp", jpeg);
            File.Move(ThumbOf(id) + ".tmp", ThumbOf(id), overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static byte[]? ReadFile(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void Remove(string id)
    {
        if (!IsId(id)) return;
        File.Delete(PathOf(id));
        if (File.Exists(ThumbOf(id))) File.Delete(ThumbOf(id));
    }

    private string ThumbOf(string id) => Path.Combine(dir, "thumbs", id + ".jpg");

    private string PathOf(string id) => Path.Combine(dir, id + ".jpg");
}
