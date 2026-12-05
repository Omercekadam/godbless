using System.Text.Json;

namespace Godbless.Core.Notify;

// `godbless notify --title "..." --text "..." [--app "..."]` (spec 7.1). Duz metin, uzunluk sinirli;
// mesaj \.\pipe\godbless kanalindan tek satir JSON olarak gecer, diske yazilmaz.
public sealed record NotifyRequest(string Title, string Text, string App)
{
    public const string PipeName = "godbless";
    public const int MaxTitle = 80;
    public const int MaxText = 300;
    public const int MaxApp = 40;
    public const int MaxWireBytes = 4096;
    public const string DefaultApp = "Yerel";

    public static bool TryParseArgs(IReadOnlyList<string> args, out NotifyRequest? request, out string error)
    {
        request = null;
        string? title = null, text = null, app = null;
        for (var i = 0; i < args.Count; i++)
        {
            var key = args[i];
            if (i + 1 >= args.Count)
            {
                error = $"{key} icin deger eksik";
                return false;
            }
            var value = args[++i];
            switch (key)
            {
                case "--title": title = value; break;
                case "--text": text = value; break;
                case "--app": app = value; break;
                default:
                    error = $"Bilinmeyen secenek: {key}";
                    return false;
            }
        }
        if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(text))
        {
            error = "--title ya da --text gerekli";
            return false;
        }
        request = Create(title ?? "", text ?? "", app);
        error = "";
        return true;
    }

    // Kontrol karakterleri atilir, bosluklar tek bosluga iner, uzunluk kirpilir.
    public static NotifyRequest Create(string title, string text, string? app) =>
        new(Clean(title, MaxTitle), Clean(text, MaxText), Clean(string.IsNullOrWhiteSpace(app) ? DefaultApp : app, MaxApp));

    public string ToWire() => JsonSerializer.Serialize(this, Bridge.BridgeJson.Options);

    public static NotifyRequest? FromWire(string line)
    {
        if (line.Length > MaxWireBytes) return null;
        try
        {
            var r = JsonSerializer.Deserialize<NotifyRequest>(line, Bridge.BridgeJson.Options);
            if (r is null) return null;
            var clean = Create(r.Title, r.Text, r.App);
            return clean.Title.Length == 0 && clean.Text.Length == 0 ? null : clean;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Clean(string value, int max)
    {
        var chars = value.Select(c => char.IsControl(c) ? ' ' : c).ToArray();
        var collapsed = string.Join(' ', new string(chars).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return collapsed.Length <= max ? collapsed : collapsed[..(max - 1)] + "…";
    }
}
