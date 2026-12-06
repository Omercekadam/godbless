namespace Godbless.Core.Claude;

// Giris anahtarinin suresi dolunca kullanicinin kendi claude programi penceresiz calistirilir;
// yenilemeyi o yapar, godbless giris dosyasina hicbir zaman yazmaz. Komutlar sabittir:
// disaridan yol ya da arguman alinmaz.
public static class LoginRefresh
{
    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    // Once ucretsiz giris durumu sorgusu.
    public static readonly IReadOnlyList<string> StatusArgs = ["auth", "status", "--json"];

    // O yetmezse en kucuk istek: aracsiz, eklentisiz, MCP'siz, kisa sistem metni, kucuk model, kayitsiz.
    public static readonly IReadOnlyList<string> PingArgs =
    [
        "-p", "ok",
        "--safe-mode",
        "--strict-mcp-config",
        "--tools", "",
        "--system-prompt", "Yalnizca ok yaz.",
        "--model", "haiku",
        "--no-session-persistence",
    ];

    // Yalnizca suresi bilinen ve dolmus anahtar icin, en fazla 30 dakikada bir.
    public static bool ShouldTry(long expiresAtMs, long nowMs, long? lastAttemptMs) =>
        expiresAtMs > 0 && expiresAtMs <= nowMs
        && (lastAttemptMs is not { } last || nowMs - last >= (long)Cooldown.TotalMilliseconds);

    public static bool Refreshed(long beforeMs, long? afterMs, long nowMs) =>
        afterMs is { } after && after > beforeMs && after > nowMs;

    // Yalnizca claude.exe aranir: once yerel kurulum, sonra PATH. .cmd/.ps1 kabul edilmez
    // (kabuk gerektirir).
    public static string? FindCli(string userProfile, string? pathEnv, Func<string, bool> exists)
    {
        var local = Path.Combine(userProfile, ".local", "bin", "claude.exe");
        if (exists(local)) return local;
        foreach (var dir in (pathEnv ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Path.IsPathFullyQualified(dir)) continue;
            string candidate;
            try { candidate = Path.Combine(dir, "claude.exe"); }
            catch (ArgumentException) { continue; }
            if (exists(candidate)) return candidate;
        }
        return null;
    }
}
