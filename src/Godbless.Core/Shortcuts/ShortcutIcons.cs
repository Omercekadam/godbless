using System.Text.RegularExpressions;

namespace Godbless.Core.Shortcuts;

// Kisayol ozel simgeleri (tema plani Task 3): data\shortcut-icons\<id>.png, 128 px'e kucultulmus. Yol arayuze gitmez.
public static partial class ShortcutIcons
{
    public const int Size = 128;
    public const string Folder = "shortcut-icons";

    public static string FileName(string id) =>
        IdPattern().IsMatch(id) ? id + ".png" : throw new ArgumentException("Gecersiz kisayol kimligi", nameof(id));

    // Listede olmayan kisayollarin simge dosyalari; .png olmayanlara dokunulmaz.
    public static IEnumerable<string> Orphans(IEnumerable<string> files, IEnumerable<string> ids)
    {
        var keep = ids.Select(i => i + ".png").ToHashSet(StringComparer.OrdinalIgnoreCase);
        return files.Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && !keep.Contains(f));
    }

    // Liste okunamadiysa (kilit, bozuk dosya + bozuk yedek) temizlik tum simgeleri silerdi: yalnizca okuma basariliysa.
    public static bool ShouldCleanup(bool readOk, string? json) => readOk && !string.IsNullOrWhiteSpace(json);

    [GeneratedRegex("^k[0-9]{1,6}$")]
    private static partial Regex IdPattern();
}

public sealed class ShortcutIconStore(string dir)
{
    public string Directory => dir;

    private string P(string id) => Path.Combine(dir, ShortcutIcons.FileName(id));

    public bool Exists(string id) => File.Exists(P(id));

    public byte[]? Read(string id)
    {
        try
        {
            return File.Exists(P(id)) ? File.ReadAllBytes(P(id)) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void Save(string id, byte[] png)
    {
        System.IO.Directory.CreateDirectory(dir);
        var tmp = P(id) + ".tmp";
        File.WriteAllBytes(tmp, png);
        File.Move(tmp, P(id), overwrite: true);
    }

    public void Delete(string id)
    {
        try
        {
            if (File.Exists(P(id))) File.Delete(P(id));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // sonraki acilista Cleanup siler
        }
    }

    public void Cleanup(IEnumerable<string> ids)
    {
        string[] files;
        try
        {
            if (!System.IO.Directory.Exists(dir)) return;
            files = [.. System.IO.Directory.GetFiles(dir).Select(f => Path.GetFileName(f)!)];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }
        foreach (var f in ShortcutIcons.Orphans(files, ids).ToList())
        {
            try
            {
                File.Delete(Path.Combine(dir, f));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // bir dahaki sefere
            }
        }
    }
}
