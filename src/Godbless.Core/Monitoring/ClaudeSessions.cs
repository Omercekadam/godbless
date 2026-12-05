using System.Text.Json;

namespace Godbless.Core.Monitoring;

public sealed record ClaudeSession(string Id, string Project, string Status, long Since);

// Claude Code'un oturum basina yazdigi durum dosyasi (spec 7.1): yalnizca pid, cwd, name, status, statusUpdatedAt,
// sessionId okunur; konusma dokumleri acilmaz. Bicim Claude Code'un ic bicimidir: tanimadigimiz her sey sessizce atlanir.
public static class ClaudeSessions
{
    public const int MaxBytes = 64 * 1024;

    // Yalnizca cevap bekleyenler doner: "idle" (sira kullanicida) ve izin bekleyen durumlar.
    public static ClaudeSession? Parse(string json, Func<int, bool> isAlive)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (!root.TryGetProperty("pid", out var pidEl) || !pidEl.TryGetInt32(out var pid) || !isAlive(pid)) return null;
            var status = Text(root, "status");
            var mapped = status switch
            {
                "idle" => "idle",
                "waiting" or "needs_input" or "requires_action" or "permission" or "awaiting_permission" => "waiting",
                _ => null,
            };
            if (mapped is null) return null;
            var id = Text(root, "sessionId") ?? pid.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var project = ProjectName(Text(root, "name"), Text(root, "cwd"));
            var since = root.TryGetProperty("statusUpdatedAt", out var at) && at.TryGetInt64(out var ms) ? ms : 0;
            return new ClaudeSession(Clip(id, 64), Clip(project, 60), mapped, since);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Oturum adi varsa o, yoksa calisma klasorunun son parcasi.
    public static string ProjectName(string? name, string? cwd)
    {
        if (!string.IsNullOrWhiteSpace(name)) return name.Trim();
        if (string.IsNullOrWhiteSpace(cwd)) return "Claude Code";
        var parts = cwd.TrimEnd('\\', '/').Split('\\', '/');
        return parts.LastOrDefault(p => p.Length > 0) ?? "Claude Code";
    }

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String ? el.GetString() : null;

    private static string Clip(string value, int max) => value.Length <= max ? value : value[..max];
}
