using System.Text.Json;
using System.Text.RegularExpressions;
using Godbless.Core.Bridge;

namespace Godbless.Core.Shortcuts;

// Kisayol paneli (spec 2 Faz 3, 9): kayitlar yalnizca cekirdekte durur. Uygulama/klasor/betik yalnizca cekirdegin actigi
// Windows dosya seciciyle eklenir; site yalnizca http/https; arguman yoktur. Arayuz kisayolu kimlikle calistirir.
public enum ShortcutKind
{
    App,
    Folder,
    Script,
    Site,
    Action,
    StartApp, // Baslat menusundeki uygulama (Faz 5): Target = kabuk ayristirma adi (cogunlukla AUMID)
    Group, // Birden cok kisayolu birlikte acar (Faz 5): Items = uyeler (ic ice grup yok)
}

public sealed record Shortcut(string Id, string Name, ShortcutKind Kind, string Target, IReadOnlyList<Shortcut>? Items = null);

// Icon: ozel simge (data URL) ya da null.
public sealed record ShortcutView(string Id, string Name, string Kind, string Detail, string? Icon = null);

public static partial class ShortcutRules
{
    public const int MaxItems = 48;
    public const int MaxName = 40;
    public const int MaxUrl = 2048;
    public const int MaxGroup = 8;
    public const int MaxAppId = 512;
    public static readonly string[] Actions = ["lock", "screenOff", "muteMic", "muteOutput"];
    public static readonly string[] AppExtensions = [".exe", ".lnk", ".url", ".appref-ms"];
    public static readonly string[] ScriptExtensions = [".ps1", ".bat", ".cmd"];

    public static string KindName(ShortcutKind kind) => kind switch
    {
        ShortcutKind.App => "app",
        ShortcutKind.Folder => "folder",
        ShortcutKind.Script => "script",
        ShortcutKind.Site => "site",
        ShortcutKind.StartApp => "startApp",
        ShortcutKind.Group => "group",
        _ => "action",
    };

    public static ShortcutKind? ParseKind(string value) => value switch
    {
        "app" => ShortcutKind.App,
        "folder" => ShortcutKind.Folder,
        "script" => ShortcutKind.Script,
        "site" => ShortcutKind.Site,
        "action" => ShortcutKind.Action,
        _ => null,
    };

    public static bool IsValidUrl(string url, out Uri? uri)
    {
        uri = null;
        if (url.Length is 0 or > MaxUrl) return false;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return false;
        if (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps) return false;
        if (string.IsNullOrEmpty(u.Host) || !string.IsNullOrEmpty(u.UserInfo)) return false;
        uri = u;
        return true;
    }

    // Baslat menusu ogesinin kabuk adi: AUMID ("Claude_x!Claude", "com.unity3d.unityhub") ya da bilinen klasor
    // yolu ("{GUID}\Uygulama\a.exe"). Tirnak, bosluklu argumanlar ve kontrol karakteri yok.
    public static bool IsValidAppId(string id) => id.Length is > 0 and <= MaxAppId && AppIdPattern().IsMatch(id) && !id.Contains("..");

    [GeneratedRegex(@"^[\p{L}\p{N}._\-!{}\\: ()+~]+$")]
    private static partial Regex AppIdPattern();

    // Diskten gelen kaydi dogrular: yol gerektiren turlerde mutlak yol ve izinli uzanti; bozuk kayit atilir.
    public static bool IsValid(Shortcut s)
    {
        if (s.Id.Length is 0 or > 32 || s.Name.Length is 0 or > MaxName) return false;
        if (s.Kind == ShortcutKind.Group)
            return s.Items is { Count: > 0 and <= MaxGroup } items && items.All(m => m.Kind != ShortcutKind.Group && IsValid(m));
        if (s.Items is not null) return false;
        return s.Kind switch
        {
            ShortcutKind.Site => IsValidUrl(s.Target, out _),
            ShortcutKind.Action => Actions.Contains(s.Target),
            ShortcutKind.Folder => Path.IsPathFullyQualified(s.Target),
            ShortcutKind.App => Path.IsPathFullyQualified(s.Target) && HasExtension(s.Target, AppExtensions),
            ShortcutKind.Script => Path.IsPathFullyQualified(s.Target) && HasExtension(s.Target, ScriptExtensions),
            ShortcutKind.StartApp => IsValidAppId(s.Target),
            _ => false,
        };
    }

    public static bool HasExtension(string path, string[] allowed) =>
        allowed.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    public static string CleanName(string name)
    {
        var clean = string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        clean = new string(clean.Where(c => !char.IsControl(c)).ToArray());
        return clean.Length <= MaxName ? clean : clean[..MaxName];
    }

    public static string DefaultName(ShortcutKind kind, string target) => kind switch
    {
        ShortcutKind.Site => CleanName(Uri.TryCreate(target, UriKind.Absolute, out var u) ? u.Host.Replace("www.", "") : target),
        ShortcutKind.Folder => CleanName(Path.GetFileName(target.TrimEnd('\\', '/')) is { Length: > 0 } f ? f : target),
        ShortcutKind.Action => target switch
        {
            "lock" => "Kilitle",
            "screenOff" => "Ekranı kapat",
            "muteMic" => "Mikrofonu kapat/aç",
            _ => "Sesi kapat/aç",
        },
        _ => CleanName(Path.GetFileNameWithoutExtension(target)),
    };

    // Arayuze yol degil yalnizca kisa aciklama gider (dosya adi, site adresi).
    public static ShortcutView View(Shortcut s, string? icon = null) => new(
        s.Id,
        s.Name,
        KindName(s.Kind),
        s.Kind switch
        {
            ShortcutKind.Site => Uri.TryCreate(s.Target, UriKind.Absolute, out var u) ? u.Host : "",
            ShortcutKind.Action => "",
            ShortcutKind.StartApp => "Başlat menüsü",
            ShortcutKind.Group => string.Join(" + ", s.Items?.Select(m => m.Name) ?? []),
            ShortcutKind.Folder => Path.GetFileName(s.Target.TrimEnd('\\', '/')),
            _ => Path.GetFileName(s.Target),
        },
        icon);
}

// Kisayol listesi: ekle, yeniden adlandir, sil, tasi. Saf; kaydetme cagirana ait.
public sealed class ShortcutList
{
    private readonly List<Shortcut> _items;
    private int _next;

    public ShortcutList(IEnumerable<Shortcut> items)
    {
        _items = [.. items.Where(ShortcutRules.IsValid).DistinctBy(s => s.Id).Take(ShortcutRules.MaxItems)];
        _next = _items.Count;
    }

    public IReadOnlyList<Shortcut> Items => _items;

    public Shortcut? Find(string id) => _items.FirstOrDefault(s => s.Id == id);

    public Shortcut? Add(ShortcutKind kind, string target, string? name = null)
    {
        if (_items.Count >= ShortcutRules.MaxItems) return null;
        var clean = ShortcutRules.CleanName(name ?? "");
        var id = NextId();
        var s = new Shortcut(id, clean.Length > 0 ? clean : ShortcutRules.DefaultName(kind, target), kind, target);
        if (s.Name.Length == 0) s = s with { Name = "Kısayol" };
        if (!ShortcutRules.IsValid(s)) return null;
        _items.Add(s);
        return s;
    }

    // Baslat menusu uygulamasi: ad ve kabuk adi cekirdegin kendi taramasindan gelir.
    public Shortcut? AddStartApp(string name, string appId) => Add(ShortcutKind.StartApp, appId, name);

    // Grup: secilen kisayollarin kopyasi (gruplar haric); uyeler ayrica listede kalir, grup onlardan bagimsizdir.
    public Shortcut? AddGroup(string name, IEnumerable<string> ids)
    {
        if (_items.Count >= ShortcutRules.MaxItems) return null;
        var members = ids.Distinct().Select(Find).OfType<Shortcut>().Where(m => m.Kind != ShortcutKind.Group)
            .Take(ShortcutRules.MaxGroup).ToList();
        return AddGroupOf(name, members);
    }

    // Hazir grup (ilk acilis): uyeler dogrudan verilir.
    public Shortcut? AddGroupOf(string name, IReadOnlyList<Shortcut> members)
    {
        var clean = ShortcutRules.CleanName(name);
        if (_items.Count >= ShortcutRules.MaxItems || clean.Length == 0 || members.Count == 0) return null;
        var id = NextId();
        var items = members.Select((m, i) => m with { Id = $"{id}.{i + 1}", Items = null }).ToList();
        var s = new Shortcut(id, clean, ShortcutKind.Group, "", items);
        if (!ShortcutRules.IsValid(s)) return null;
        _items.Add(s);
        return s;
    }

    public bool Rename(string id, string name)
    {
        var i = _items.FindIndex(s => s.Id == id);
        var clean = ShortcutRules.CleanName(name);
        if (i < 0 || clean.Length == 0) return false;
        _items[i] = _items[i] with { Name = clean };
        return true;
    }

    public bool Remove(string id) => _items.RemoveAll(s => s.Id == id) > 0;

    public bool Move(string id, int index)
    {
        var i = _items.FindIndex(s => s.Id == id);
        if (i < 0) return false;
        var item = _items[i];
        _items.RemoveAt(i);
        _items.Insert(Math.Clamp(index, 0, _items.Count), item);
        return true;
    }

    public string ToJson() => JsonSerializer.Serialize(_items, BridgeJson.Options);

    public static ShortcutList FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new ShortcutList([]);
        try
        {
            var items = JsonSerializer.Deserialize<List<Shortcut>>(json, BridgeJson.Options) ?? [];
            return new ShortcutList(items);
        }
        catch (JsonException)
        {
            return new ShortcutList([]);
        }
    }

    private string NextId()
    {
        string id;
        do id = $"k{++_next}";
        while (_items.Any(s => s.Id == id));
        return id;
    }
}
