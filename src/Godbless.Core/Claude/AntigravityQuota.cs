using System.Globalization;
using System.Text.Json;

namespace Godbless.Core.Claude;

public sealed record AntigravityGroup(string Name, UsageWindow? FiveHour, UsageWindow? SevenDay);

// Calisan Antigravity'nin kendi yerel servisine ait bilgi dosyasi (~/.gemini/antigravity/daemon/hub_*.json). Anahtar
// yalnizca bellekte tutulur ve yalnizca 127.0.0.1'e gonderilir.
public sealed record AntigravityHub(int Pid, int Port, string Token)
{
    public static AntigravityHub? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            if (r.ValueKind != JsonValueKind.Object
                || !r.TryGetProperty("pid", out var pid) || !pid.TryGetInt32(out var p) || p <= 0
                || !r.TryGetProperty("httpPort", out var port) || !port.TryGetInt32(out var n) || n is < 1 or > 65535
                || !r.TryGetProperty("csrfToken", out var token) || token.ValueKind != JsonValueKind.String) return null;
            var t = token.GetString()!;
            return t.Length is >= 1 and <= 512 && t.All(c => c is > ' ' and < (char)127) ? new AntigravityHub(p, n, t) : null;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }
}

// Kota ozetinin cevabi (belgelenmemis; 28.12.2026'da Antigravity 2.36.0'da goruldu): grup basina "5h" ve "weekly"
// pencerelerinin kalan orani. Taninmayan alanlar atilir; hic pencere cikmazsa null.
public static class AntigravityQuota
{
    public const string Path = "/exa.language_server_pb.LanguageServerService/RetrieveUserQuotaSummary";

    public static IReadOnlyList<AntigravityGroup>? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object
                || !doc.RootElement.TryGetProperty("response", out var response) || response.ValueKind != JsonValueKind.Object
                || !response.TryGetProperty("groups", out var groups) || groups.ValueKind != JsonValueKind.Array) return null;
            var list = new List<AntigravityGroup>();
            foreach (var g in groups.EnumerateArray().Take(6))
            {
                if (g.ValueKind != JsonValueKind.Object || !g.TryGetProperty("buckets", out var buckets) || buckets.ValueKind != JsonValueKind.Array) continue;
                UsageWindow? five = null, week = null;
                foreach (var b in buckets.EnumerateArray())
                {
                    if (b.ValueKind != JsonValueKind.Object) continue;
                    switch (Text(b, "window"))
                    {
                        case "5h": five = Window(b); break;
                        case "weekly": week = Window(b); break;
                    }
                }
                if (five is not null || week is not null) list.Add(new AntigravityGroup(Name(Text(g, "displayName")), five, week));
            }
            return list.Count > 0 ? list : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Kalan oran kullanilana cevrilir. Servis sifir degerleri yazmayabilir: oran yok ama sifirlanma zamani varsa kota bitmistir.
    private static UsageWindow? Window(JsonElement b)
    {
        long? resets = DateTimeOffset.TryParse(Text(b, "resetTime"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t) ? t.ToUnixTimeSeconds() : null;
        double left;
        if (b.TryGetProperty("remainingFraction", out var f))
        {
            if (f.ValueKind != JsonValueKind.Number || !f.TryGetDouble(out left) || !double.IsFinite(left)) return null;
        }
        else if (resets is not null) left = 0;
        else return null;
        return new UsageWindow(Math.Round((1 - Math.Clamp(left, 0, 1)) * 100, 1), resets);
    }

    private static string Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";

    private static string Name(string display) => display switch
    {
        "Gemini Models" => "Gemini",
        "Claude and GPT models" => "Claude ve GPT",
        "" => "Antigravity",
        _ => display.Length <= 30 ? display : display[..29] + "…",
    };
}
