using Godbless.Core.Bridge;
using Godbless.Core.Shortcuts;
using Godbless.Core.Store;

namespace Godbless.Tests.Shortcuts;

public sealed class ShortcutsTests
{
    [Theory]
    [InlineData("https://github.com", true)]
    [InlineData("http://192.168.1.1/", true)]
    [InlineData("file:///C:/Windows/System32/cmd.exe", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("ms-settings:sound", false)]
    [InlineData("https://user:pass@site.com", false)]
    [InlineData("site.com", false)]
    public void Only_plain_http_sites_are_allowed(string url, bool ok)
    {
        Assert.Equal(ok, ShortcutRules.IsValidUrl(url, out _));
    }

    [Fact]
    public void Adds_with_default_names_and_unique_ids()
    {
        var list = new ShortcutList([]);
        var a = list.Add(ShortcutKind.App, @"C:\Program Files\Spotify\Spotify.exe");
        var b = list.Add(ShortcutKind.Site, "https://www.youtube.com/");
        var c = list.Add(ShortcutKind.Action, "lock");

        Assert.Equal(["Spotify", "youtube.com", "Kilitle"], list.Items.Select(s => s.Name));
        Assert.Equal(3, new[] { a!.Id, b!.Id, c!.Id }.Distinct().Count());
    }

    [Theory]
    [InlineData(ShortcutKind.App, @"relative\app.exe")]
    [InlineData(ShortcutKind.App, @"C:\x\script.ps1")]
    [InlineData(ShortcutKind.Script, @"C:\x\app.exe")]
    [InlineData(ShortcutKind.Action, "format-c")]
    public void Rejects_bad_targets(ShortcutKind kind, string target)
    {
        Assert.Null(new ShortcutList([]).Add(kind, target));
    }

    [Fact]
    public void Rename_move_remove()
    {
        var list = new ShortcutList([]);
        var a = list.Add(ShortcutKind.Action, "lock")!;
        var b = list.Add(ShortcutKind.Action, "muteMic")!;

        Assert.True(list.Rename(a.Id, "  Kilit\n "));
        Assert.False(list.Rename(a.Id, "   "));
        Assert.True(list.Move(b.Id, 0));
        Assert.Equal([b.Id, a.Id], list.Items.Select(s => s.Id));
        Assert.Equal("Kilit", list.Find(a.Id)!.Name);
        Assert.True(list.Remove(a.Id));
        Assert.Single(list.Items);
    }

    [Fact]
    public void Json_round_trip_drops_tampered_entries()
    {
        var list = new ShortcutList([]);
        list.Add(ShortcutKind.Site, "https://example.com");
        var json = list.ToJson().TrimEnd(']') + """,{"id":"k9","name":"x","kind":0,"target":"cmd /c del"}]""";

        Assert.Single(ShortcutList.FromJson(list.ToJson()).Items);
        var loaded = ShortcutList.FromJson(json);

        Assert.Single(loaded.Items);
        Assert.Empty(ShortcutList.FromJson("{bozuk").Items);
    }

    [Fact]
    public void View_exposes_file_name_not_full_path()
    {
        var s = new Shortcut("k1", "Not", ShortcutKind.Script, @"C:\Users\u\gizli\yedek.ps1");

        Assert.Equal(new ShortcutView("k1", "Not", "script", "yedek.ps1"), ShortcutRules.View(s));
    }

    [Fact]
    public void Bridge_store_cannot_write_shortcuts_file()
    {
        using var dir = new TempDir();
        Assert.Throws<ArgumentException>(() => new JsonStore(dir.Path).Write("shortcuts", "[]"));
        new JsonStore(dir.Path, keys: ["shortcuts"]).Write("shortcuts", "[]");
        Assert.False(new StoreSaveCommand("shortcuts", "[]").IsValid());
    }

    [Fact]
    public void Commands_accept_ids_only()
    {
        Assert.True(new ShortcutIdCommand("k12").IsValid());
        Assert.False(new ShortcutIdCommand(@"C:\x.exe").IsValid());
        Assert.False(new ShortcutsPickCommand("site").IsValid());
        Assert.False(new ShortcutsAddSiteCommand("x", "file:///c:/").IsValid());
        Assert.False(new ShortcutsAddActionCommand("shutdown").IsValid());
    }
}
