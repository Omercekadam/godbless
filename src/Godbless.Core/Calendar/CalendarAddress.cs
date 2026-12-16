namespace Godbless.Core.Calendar;

// Kullanicinin yapistirdigi takvim adresi. Yalnizca bilinen takvim servislerinin ICS yollari kabul edilir: arayuzden
// gelen bir adresle baska bir yere (yerel ag, baska site) istek atilamaz. Adresin kendisi sifre gibidir, kayda yazilmaz.
public static class CalendarAddress
{
    public const int MaxLength = 2048;

    public static bool TryParse(string? text, out Uri uri, out string source)
    {
        uri = null!;
        source = "";
        var t = text?.Trim() ?? "";
        if (t.Length is 0 or > MaxLength) return false;
        // Apple "webcal://" verir; ayni adres https ile okunur.
        if (t.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase)) t = "https://" + t["webcal://".Length..];
        if (!Uri.TryCreate(t, UriKind.Absolute, out var u)) return false;
        if (u.Scheme != Uri.UriSchemeHttps || !u.IsDefaultPort || u.UserInfo.Length > 0) return false;
        if (SourceOf(u) is not { } s) return false;
        uri = u;
        source = s;
        return true;
    }

    public static bool IsPublicGoogle(Uri u) => SourceOf(u) == "google" && u.AbsolutePath.Contains("/public/", StringComparison.Ordinal);

    private static string? SourceOf(Uri u)
    {
        var host = u.IdnHost.ToLowerInvariant();
        var path = u.AbsolutePath;
        if (host is "calendar.google.com" or "www.google.com" && path.StartsWith("/calendar/ical/", StringComparison.Ordinal)) return IsIcs(path) ? "google" : null;
        if (host.EndsWith(".icloud.com", StringComparison.Ordinal) && path.StartsWith("/published/", StringComparison.Ordinal)) return "apple";
        if (host is "outlook.live.com" or "outlook.office365.com" or "outlook.office.com") return IsIcs(path) ? "outlook" : null;
        return null;
    }

    private static bool IsIcs(string path) => path.EndsWith(".ics", StringComparison.OrdinalIgnoreCase);
}
