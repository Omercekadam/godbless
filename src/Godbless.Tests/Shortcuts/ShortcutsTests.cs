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

    [Fact]
    public void Group_copies_members_and_survives_round_trip()
    {
        var list = new ShortcutList([]);
        var site = list.Add(ShortcutKind.Site, "https://github.com/x/y", "GitHub")!;
        var app = list.AddStartApp("Claude", "Claude_pzs8sxrjxfjjc!Claude")!;
        var group = list.AddGroup("Beach Game", [site.Id, app.Id, "k99"])!;

        Assert.Equal(ShortcutKind.Group, group.Kind);
        Assert.Equal(["GitHub", "Claude"], group.Items!.Select(m => m.Name));
        Assert.Equal("GitHub + Claude", ShortcutRules.View(group).Detail);
        Assert.Null(list.AddGroup("Ic ice", [group.Id]));

        list.Remove(site.Id);
        var back = ShortcutList.FromJson(list.ToJson());
        Assert.Equal(2, back.Find(group.Id)!.Items!.Count);
        Assert.Equal("startApp", ShortcutRules.View(back.Find(app.Id)!).Kind);
    }

    [Theory]
    [InlineData("Claude_pzs8sxrjxfjjc!Claude", true)]
    [InlineData("com.unity3d.unityhub", true)]
    [InlineData(@"{6D809377-6AF0-444B-8957-A3773F02200E}\Unity Hub\Unity Hub.exe", true)]
    [InlineData("a\"b", false)]
    [InlineData(@"..\x", false)]
    [InlineData("x\ny", false)]
    [InlineData("", false)]
    public void Start_app_ids_are_checked(string id, bool ok) => Assert.Equal(ok, ShortcutRules.IsValidAppId(id));

    [Fact]
    public void Broken_groups_from_disk_are_dropped()
    {
        var json = """
            [{"id":"k1","name":"Bos","kind":6,"target":"","items":[]},
             {"id":"k2","name":"Ic","kind":6,"target":"","items":[{"id":"k2.1","name":"G","kind":6,"target":"","items":[]}]},
             {"id":"k3","name":"Site","kind":3,"target":"https://a.com","items":[{"id":"x","name":"y","kind":3,"target":"https://b.com"}]},
             {"id":"k4","name":"Iyi","kind":6,"target":"","items":[{"id":"k4.1","name":"Y","kind":3,"target":"https://youtube.com"}]}]
            """;

        Assert.Equal(["k4"], ShortcutList.FromJson(json).Items.Select(s => s.Id));
    }

    [Fact]
    public void Group_and_start_app_commands_take_ids_and_tokens_only()
    {
        Assert.True(new ShortcutsAddGroupCommand("Beach", ["k1", "k2"]).IsValid());
        Assert.False(new ShortcutsAddGroupCommand("Beach", [@"C:\x.exe"]).IsValid());
        Assert.False(new ShortcutsAddGroupCommand("Beach", []).IsValid());
        Assert.True(new ShortcutsAddStartAppCommand("s12").IsValid());
        Assert.False(new ShortcutsAddStartAppCommand("Claude_x!Claude").IsValid());
    }
}
