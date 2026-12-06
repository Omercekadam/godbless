using System.Globalization;
using System.Text.Json;
using Godbless.Core.Bridge;

namespace Godbless.Core.Claude;

public sealed record UsageWindow(double UsedPercentage, long? ResetsAt);

// Claude kullanim limiti (Faz 4). Kaynak: Claude Code'un statusLine komutuna verdigi JSON'daki resmi rate_limits alani
// (five_hour, seven_day; yalnizca Pro/Max, oturumdaki ilk cevaptan sonra). Yedek kaynak: ClaudeUsagePoller.
// `godbless usage` bu JSON'u stdin'den okur, yalnizca bu iki pencereyi kanala yazar ve tek satirlik durum metni basar.
public sealed record ClaudeUsage(UsageWindow? FiveHour, UsageWindow? SevenDay)
{
    public const int MaxStdinBytes = 256 * 1024;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsEmpty => FiveHour is null && SevenDay is null;

    public static ClaudeUsage? FromStatusLine(string json, out string? model)
    {
        model = null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (root.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.Object
                && m.TryGetProperty("display_name", out var dn) && dn.ValueKind == JsonValueKind.String)
                model = Clip(dn.GetString() ?? "", 40);
            if (!root.TryGetProperty("rate_limits", out var limits) || limits.ValueKind != JsonValueKind.Object)
                return new ClaudeUsage(null, null);
            return new ClaudeUsage(Window(limits, "five_hour"), Window(limits, "seven_day"));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Claude Code'un durum satirinda gorunecek metin.
    public string StatusText(string? model)
    {
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(model)) parts.Add(model);
        if (FiveHour is { } f) parts.Add($"5 sa %{Math.Round(f.UsedPercentage).ToString(CultureInfo.InvariantCulture)}");
        if (SevenDay is { } s) parts.Add($"hafta %{Math.Round(s.UsedPercentage).ToString(CultureInfo.InvariantCulture)}");
        return string.Join(" · ", parts);
    }

    // Anthropic kullanim adresinin cevabi (belgelenmemis; GitHub'daki kullanim araclarinin kullandigi bicim):
    // {"five_hour":{"utilization":42.0,"resets_at":"2025-...+00:00"},"seven_day":{...}}. Taninmayan alanlar atilir.
    public static ClaudeUsage? FromOAuthUsage(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            UsageWindow? Read(string name)
            {
                if (!root.TryGetProperty(name, out var w) || w.ValueKind != JsonValueKind.Object) return null;
                if (!w.TryGetProperty("utilization", out var u) || !u.TryGetDouble(out var pct)) return null;
                long? resets = null;
                if (w.TryGetProperty("resets_at", out var r) && r.ValueKind == JsonValueKind.String
                    && DateTimeOffset.TryParse(r.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t))
                    resets = t.ToUnixTimeSeconds();
                return Clean(new UsageWindow(pct, resets));
            }
            return new ClaudeUsage(Read("five_hour"), Read("seven_day"));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Giris dosyasindan yalnizca erisim anahtari ve bitis zamani; deger hicbir yere yazilmaz.
    public static (string Token, long ExpiresAtMs)? ReadOAuthToken(string credentialsJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(credentialsJson);
            if (!doc.RootElement.TryGetProperty("claudeAiOauth", out var o) || o.ValueKind != JsonValueKind.Object) return null;
            if (!o.TryGetProperty("accessToken", out var t) || t.ValueKind != JsonValueKind.String) return null;
            var token = t.GetString();
            if (string.IsNullOrEmpty(token) || token.Length > 4096) return null;
            var expires = o.TryGetProperty("expiresAt", out var e) && e.TryGetInt64(out var ms) ? ms : 0;
            return (token, expires);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public string ToWire() => JsonSerializer.Serialize(new Wire(this), BridgeJson.Options);

    public static ClaudeUsage? FromWire(string line)
    {
        try
        {
            var w = JsonSerializer.Deserialize<Wire>(line, BridgeJson.Options);
            if (w?.Usage is not { } u) return null;
            return new ClaudeUsage(Clean(u.FiveHour), Clean(u.SevenDay));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record Wire(ClaudeUsage Usage);

    private static UsageWindow? Clean(UsageWindow? w) =>
        w is null || !double.IsFinite(w.UsedPercentage) ? null : new UsageWindow(Math.Clamp(Math.Round(w.UsedPercentage, 1), 0, 100), w.ResetsAt is > 0 ? w.ResetsAt : null);

    private static UsageWindow? Window(JsonElement limits, string name)
    {
        if (!limits.TryGetProperty(name, out var w) || w.ValueKind != JsonValueKind.Object) return null;
        if (!w.TryGetProperty("used_percentage", out var p) || !p.TryGetDouble(out var pct)) return null;
        long? resets = null;
        if (w.TryGetProperty("resets_at", out var r))
        {
            if (r.ValueKind == JsonValueKind.Number && r.TryGetInt64(out var epoch)) resets = epoch;
            else if (r.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(r.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t))
                resets = t.ToUnixTimeSeconds();
        }
        // Belgede saniye; milisaniye gelirse cevrilir.
        if (resets > 100_000_000_000) resets /= 1000;
        return Clean(new UsageWindow(pct, resets));
    }

    private static string Clip(string v, int max) => v.Length <= max ? v : v[..max];
}
