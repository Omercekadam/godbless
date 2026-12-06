using Godbless.Core.Media;

namespace Godbless.Tests.Media;

public sealed class LyricsTests
{
    [Fact]
    public void Parses_lrc_with_fractions_multi_stamps_tags_and_offset()
    {
        var lrc = "[ar:Biri]\n[offset:+500]\n[00:12.34]ilk\r\n[00:05.1][01:00.123]tekrar\n\n[00:20]<00:20.10>kelime <00:21.00>zamanli\n[xx:yy]bozuk";
        var lines = Lrc.Parse(lrc);
        Assert.Equal(
            [new LyricLine(4600, "tekrar"), new LyricLine(11840, "ilk"), new LyricLine(19500, "kelime zamanli"), new LyricLine(59623, "tekrar")],
            lines);
    }

    [Fact]
    public void Keeps_empty_lines_as_gaps_and_clamps_negative()
    {
        var lines = Lrc.Parse("[offset:-0]\n[00:00.00]\n[00:01.00]a");
        Assert.Equal([new LyricLine(0, ""), new LyricLine(1000, "a")], lines);
        Assert.Equal(0, Lrc.Parse("[offset:2000]\n[00:01.00]a")[0].T);
    }

    [Fact]
    public void Strips_control_chars_and_caps_length_and_count()
    {
        Assert.Equal("ab", Lrc.Parse("[00:01.00]a\u0007b")[0].Text);
        Assert.Equal(Lrc.MaxText, Lrc.Parse("[00:01.00]" + new string('x', 2000))[0].Text.Length);
        var many = string.Join('\n', Enumerable.Range(0, 1500).Select(i => $"[00:{i % 60:00}.00]s"));
        Assert.Equal(Lrc.MaxLines, Lrc.Parse(many).Count);
        Assert.Empty(Lrc.Parse(null));
        Assert.Empty(Lrc.Parse("[00:75.00]gecersiz saniye"));
    }

    [Fact]
    public void Builds_escaped_lrclib_uris()
    {
        var u = LrcLib.GetUri("Ağır Roman & Co", "Biri", "Albüm", 215_900);
        Assert.Equal("https://lrclib.net/api/get?track_name=A%C4%9F%C4%B1r%20Roman%20%26%20Co&artist_name=Biri&album_name=Alb%C3%BCm&duration=215", u.AbsoluteUri);
        Assert.Equal("https://lrclib.net/api/get?track_name=a&artist_name=b", LrcLib.GetUri("a", "b", " ", null).AbsoluteUri);
        Assert.DoesNotContain("duration", LrcLib.GetUri("a", "b", null, 500).Query);
        Assert.Equal("https://lrclib.net/api/search?track_name=a%20b&artist_name=c", LrcLib.SearchUri("a b", "c").AbsoluteUri);
    }

    [Fact]
    public void Reads_get_record_variants()
    {
        Assert.Equal("ok", LrcLib.FromGet("""{"syncedLyrics":"[00:01.00]a","plainLyrics":"a","instrumental":false}""")!.Status);
        var plain = LrcLib.FromGet("""{"syncedLyrics":null,"plainLyrics":"a\r\nb","instrumental":false}""")!;
        Assert.Equal(("plain", "a\nb"), (plain.Status, plain.Plain));
        Assert.Equal("instrumental", LrcLib.FromGet("""{"syncedLyrics":null,"plainLyrics":null,"instrumental":true}""")!.Status);
        Assert.Null(LrcLib.FromGet("""{"syncedLyrics":null,"plainLyrics":"","instrumental":false}"""));
        Assert.Null(LrcLib.FromGet("""{"code":404,"name":"TrackNotFound"}"""));
        Assert.Null(LrcLib.FromGet("bozuk"));
    }

    [Fact]
    public void Search_prefers_synced_within_duration()
    {
        var json = """
            [{"trackName":"Gel","duration":100,"syncedLyrics":"[00:01.00]uzak"},
             {"trackName":"Gel Kıyma","duration":215,"syncedLyrics":"[00:01.00]baska sarki"},
             {"trackName":"gel","duration":215,"syncedLyrics":null,"plainLyrics":"duz"},
             {"trackName":"GEL (Remastered)","duration":216,"syncedLyrics":"[00:01.00]dogru"}]
            """;
        var r = LrcLib.FromSearch(json, "Gel", 215_400)!;
        Assert.Equal("dogru", r.Lines![0].Text);
        Assert.Equal("plain", LrcLib.FromSearch("""[{"trackName":"Gel","duration":215,"plainLyrics":"duz"}]""", "Gel", 215_000)!.Status);
        Assert.Null(LrcLib.FromSearch("""[{"trackName":"Gel","duration":100,"syncedLyrics":"[00:01.00]uzak"}]""", "Gel", 215_000));
        Assert.Equal("uzak", LrcLib.FromSearch("""[{"trackName":"Gel","duration":100,"syncedLyrics":"[00:01.00]uzak"}]""", "Gel", null)!.Lines![0].Text);
        Assert.Null(LrcLib.FromSearch("""[{"trackName":"Gel Kıyma","syncedLyrics":"[00:01.00]x"}]""", "Gel", null));
        Assert.Null(LrcLib.FromSearch("""[{"duration":1,"syncedLyrics":"[00:01.00]adsiz"}]""", "Gel", null));
        Assert.Null(LrcLib.FromSearch("{}", "Gel", null));
    }

    [Fact]
    public void Cleans_titles_and_artists_for_search()
    {
        Assert.Equal("Song", LrcLib.CleanTitle("Song - Remastered 2011"));
        Assert.Equal("Song", LrcLib.CleanTitle("Song (feat. Someone)"));
        Assert.Equal("Song - Part 2", LrcLib.CleanTitle("Song - Part 2"));
        Assert.Equal("Live", LrcLib.CleanTitle("Live"));
        Assert.Equal("A", LrcLib.FirstArtist("A, B & C"));
        Assert.Equal("Solo", LrcLib.FirstArtist("Solo"));
        Assert.True(LrcLib.SameTitle("Işık - Remastered 2011", "isik"));
        Assert.True(LrcLib.SameTitle("Çiçek (feat. X)", "ÇİÇEK"));
        Assert.False(LrcLib.SameTitle("Gel Kıyma", "Gel"));
    }

    [Fact]
    public void Track_key_ignores_subsecond_duration_and_session()
    {
        var a = new MediaTrack("s1", "T", "A", "x", 215_400, true, true);
        var b = new MediaTrack("s2", "T", "A", "y", 215_900, false, false);
        Assert.Equal(a.Key, b.Key);
        Assert.NotEqual(a.Key, (a with { DurationMs = null }).Key);
    }
}
