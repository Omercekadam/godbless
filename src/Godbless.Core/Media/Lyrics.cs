using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Godbless.Core.Media;

public sealed record LyricLine(long T, string Text);

// Medya oturumundan gelen parca bilgisi (sarki sozu aramasi icin).
public sealed record MediaTrack(string SessionId, string Title, string Artist, string Album, long? DurationMs, bool Playing, bool IsCurrent)
{
    public string Key => $"{Title}\u0000{Artist}\u0000{(DurationMs is { } d ? d / 1000 : -1)}";
}

// status: ok (senkron satirlar), plain (yalnizca senkronsuz metin), instrumental, none, error.
public sealed record LyricsResult(string Status, IReadOnlyList<LyricLine>? Lines, string? Plain)
{
    public static readonly LyricsResult None = new("none", null, null);
    public static readonly LyricsResult Error = new("error", null, null);
    public static readonly LyricsResult Instrumental = new("instrumental", null, null);
}

// LRC bicimi: [mm:ss.xx]metin. Bir satirda birden fazla zaman olabilir; kelime zamanlari <mm:ss.xx> atilir.
public static partial class Lrc
{
    public const int MaxLines = 1000;
    public const int MaxText = 500;

    [GeneratedRegex(@"\[(\d{1,3}):(\d{1,2})(?:[.:](\d{1,3}))?\]")]
    private static partial Regex Stamp();

    [GeneratedRegex(@"<\d{1,3}:\d{1,2}(?:[.:]\d{1,3})?>")]
    private static partial Regex WordStamp();

    [GeneratedRegex(@"^\[offset:\s*([+-]?\d{1,6})\s*\]$", RegexOptions.IgnoreCase)]
    private static partial Regex Offset();

    public static IReadOnlyList<LyricLine> Parse(string? lrc)
    {
        if (string.IsNullOrEmpty(lrc)) return [];
        long offset = 0;
        var lines = new List<LyricLine>();
        foreach (var raw in lrc.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (Offset().Match(line.Trim()) is { Success: true } o)
            {
                offset = long.Parse(o.Groups[1].Value, CultureInfo.InvariantCulture);
                continue;
            }
            var pos = 0;
            var times = new List<long>();
            while (Stamp().Match(line, pos) is { Success: true } m && m.Index == pos)
            {
                var sec = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                if (sec < 60) times.Add(ToMs(m));
                pos += m.Length;
            }
            if (times.Count == 0) continue; // etiket ([ar:...]) ya da bos satir
            var text = Clean(WordStamp().Replace(line[pos..], ""));
            foreach (var t in times)
            {
                if (lines.Count >= MaxLines) break;
                lines.Add(new LyricLine(Math.Max(0, t - offset), text));
            }
        }
        // Ayni zamanli satirlarin sirasi korunur.
        return lines.Select((l, i) => (l, i)).OrderBy(x => x.l.T).ThenBy(x => x.i).Select(x => x.l).ToList();
    }

    private static long ToMs(Match m)
    {
        var min = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        var sec = long.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
        var frac = m.Groups[3].Success ? m.Groups[3].Value : "";
        long fracMs = frac.Length switch
        {
            1 => int.Parse(frac, CultureInfo.InvariantCulture) * 100,
            2 => int.Parse(frac, CultureInfo.InvariantCulture) * 10,
            3 => int.Parse(frac, CultureInfo.InvariantCulture),
            _ => 0,
        };
        return (min * 60 + sec) * 1000 + fracMs;
    }

    // Kontrol karakterleri atilir, uzunluk sinirlanir; metin arayuzde duz metin olarak basilir.
    public static string Clean(string s)
    {
        var sb = new StringBuilder(Math.Min(s.Length, MaxText));
        foreach (var ch in s)
        {
            if (sb.Length >= MaxText) break;
            if (!char.IsControl(ch)) sb.Append(ch);
        }
        return sb.ToString().Trim();
    }
}

// LRCLIB (lrclib.net): ucretsiz, anahtarsiz acik sarki sozu veritabani.
public static partial class LrcLib
{
    public const string Host = "https://lrclib.net";
    public const int MaxBody = 512 * 1024;
    public const int MaxPlain = 20_000;

    public static Uri GetUri(string title, string artist, string? album, long? durationMs)
    {
        var q = new List<string> { P("track_name", title), P("artist_name", artist) };
        if (!string.IsNullOrWhiteSpace(album)) q.Add(P("album_name", album));
        if (durationMs is { } d && d >= 1000 && d <= 3_600_000) q.Add(P("duration", (d / 1000).ToString(CultureInfo.InvariantCulture)));
        return new Uri($"{Host}/api/get?{string.Join('&', q)}");
    }

    public static Uri SearchUri(string title, string artist) =>
        new($"{Host}/api/search?{P("track_name", title)}&{P("artist_name", artist)}");

    private static string P(string k, string v) => $"{k}={Uri.EscapeDataString(v)}";

    // Tek kayit: /api/get cevabi ya da arama sonucundaki bir oge.
    public static LyricsResult? FromRecord(JsonElement r)
    {
        if (r.ValueKind != JsonValueKind.Object) return null;
        if (r.TryGetProperty("instrumental", out var ins) && ins.ValueKind == JsonValueKind.True) return LyricsResult.Instrumental;
        var synced = Str(r, "syncedLyrics");
        if (synced is not null)
        {
            var lines = Lrc.Parse(synced);
            if (lines.Count > 0) return new LyricsResult("ok", lines, null);
        }
        var plain = Str(r, "plainLyrics");
        if (!string.IsNullOrWhiteSpace(plain))
        {
            var text = plain.Length > MaxPlain ? plain[..MaxPlain] : plain;
            return new LyricsResult("plain", null, text.Replace("\r", "", StringComparison.Ordinal));
        }
        return null;
    }

    public static LyricsResult? FromGet(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return FromRecord(doc.RootElement);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Arama sonuclarindan: ad (eklerden arinmis) ayni olmali, sure biliniyorsa +-3 sn icinde; senkron olan
    // duz metinliye tercih edilir. Arama bulanik oldugu icin ("Gel" -> "Gel Kiyma") ad kontrolu sarttir.
    public static LyricsResult? FromSearch(string json, string title, long? durationMs)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
            LyricsResult? fallback = null;
            foreach (var r in doc.RootElement.EnumerateArray().Take(20))
            {
                if (durationMs is { } d && r.TryGetProperty("duration", out var dur) && dur.TryGetDouble(out var sec)
                    && Math.Abs(sec * 1000 - d) > 3000) continue;
                if (Str(r, "trackName") is not { } name || !SameTitle(name, title)) continue;
                var res = FromRecord(r);
                if (res is null) continue;
                if (res.Status == "ok") return res;
                fallback ??= res;
            }
            return fallback;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"\s*[\(\[](feat\.?|ft\.?|with)\s[^\)\]]*[\)\]]", RegexOptions.IgnoreCase)]
    private static partial Regex Feat();

    [GeneratedRegex(@"\s+-\s+.*\b(remaster(ed)?|version|edit|mix|live|mono|stereo|deluxe|akustik|acoustic)\b.*$", RegexOptions.IgnoreCase)]
    private static partial Regex Suffix();

    [GeneratedRegex(@"\s*[\(\[][^\)\]]*\b(remaster(ed)?|version|edit|mix|live|mono|stereo|deluxe|akustik|acoustic)\b[^\)\]]*[\)\]]", RegexOptions.IgnoreCase)]
    private static partial Regex Bracketed();

    // Aramada "Sarki - Remastered 2011", "(Remastered)", "(feat. X)" gibi ekler atilir.
    public static string CleanTitle(string title)
    {
        var t = Suffix().Replace(Bracketed().Replace(Feat().Replace(title, ""), ""), "");
        return string.IsNullOrWhiteSpace(t) ? title.Trim() : t.Trim();
    }

    public static bool SameTitle(string a, string b) => Norm(CleanTitle(a)) == Norm(CleanTitle(b));

    // Aksanlar ve noktalama atilir, kucuk harfe cevrilir; Turkce I/ı/İ hepsi i olur.
    private static string Norm(string s) =>
        new string(s.Normalize(NormalizationForm.FormD).Where(char.IsLetterOrDigit).ToArray())
            .ToLowerInvariant().Replace('ı', 'i');

    // "A, B" ya da "A & B" sanatcilarinda ilk sanatci.
    public static string FirstArtist(string artist)
    {
        var cut = artist.IndexOfAny([',', '&', ';']);
        return (cut > 0 ? artist[..cut] : artist).Trim();
    }

    private static string? Str(JsonElement r, string name) =>
        r.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
