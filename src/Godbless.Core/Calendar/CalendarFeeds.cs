using System.Text.Json;
using Godbless.Core.Bridge;

namespace Godbless.Core.Calendar;

// Secret: sifrelenmis adres (base64). Color: arayuzdeki renk sirasi.
public sealed record CalendarFeed(string Id, string Source, string Name, int Color, string Secret);

// Bagli takvimlerin listesi. Adresler diske yalnizca sifreli yazilir (protect/unprotect: Windows kullanici hesabi).
public sealed class CalendarFeeds(Func<string, string> protect, Func<string, string?> unprotect)
{
    public const int Max = 8;
    public const int Colors = 6;
    public const int MaxName = 60;

    private sealed record File(int Version, List<CalendarFeed> Items);

    private List<CalendarFeed> _items = [];

    public IReadOnlyList<CalendarFeed> Items => _items;

    public static bool IsId(string id) => id.Length == 12 && id.All(char.IsAsciiHexDigitLower);

    // Bozuk kayit ya da baska bir hesapta sifrelenmis adres atlanir.
    public void Load(string? json)
    {
        _items = [];
        if (json is null) return;
        try
        {
            var all = JsonSerializer.Deserialize<File>(json, BridgeJson.Options)?.Items ?? [];
            _items = all.Where(f => IsId(f.Id) && AddressOf(f) is not null).DistinctBy(f => f.Id).Take(Max).ToList();
        }
        catch (JsonException)
        {
            // bos liste
        }
    }

    public string Save() => JsonSerializer.Serialize(new File(1, _items), BridgeJson.Options);

    public Uri? AddressOf(CalendarFeed feed) =>
        unprotect(feed.Secret) is { } text && CalendarAddress.TryParse(text, out var uri, out _) ? uri : null;

    public bool Contains(Uri uri) => _items.Any(f => AddressOf(f) == uri);

    public CalendarFeed? Add(Uri uri, string source, string? name)
    {
        if (_items.Count >= Max || Contains(uri)) return null;
        var color = Enumerable.Range(0, Colors).OrderBy(c => _items.Count(f => f.Color == c)).First();
        var feed = new CalendarFeed(Guid.NewGuid().ToString("N")[..12], source, Trim(name) ?? DefaultName(source), color, protect(uri.AbsoluteUri));
        _items.Add(feed);
        return feed;
    }

    public bool Remove(string id) => _items.RemoveAll(f => f.Id == id) > 0;

    public bool NextColor(string id)
    {
        var i = _items.FindIndex(f => f.Id == id);
        if (i < 0) return false;
        _items[i] = _items[i] with { Color = (_items[i].Color + 1) % Colors };
        return true;
    }

    // Google birincil takvimin adi olarak e-posta adresini verir; ekranda gosterilmez, diske yazilmaz.
    private static string? Trim(string? name) =>
        string.IsNullOrWhiteSpace(name) || name.Contains('@') ? null : name.Length > MaxName ? name[..MaxName] : name;

    private static string DefaultName(string source) => source switch { "google" => "Google Takvim", "apple" => "Apple Takvim", _ => "Outlook Takvim" };
}
