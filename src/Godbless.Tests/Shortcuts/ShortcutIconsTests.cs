using Godbless.Core.Bridge;
using Godbless.Core.Shortcuts;

namespace Godbless.Tests.Shortcuts;

public sealed class ShortcutIconsTests
{
    [Fact]
    public void Icon_file_name_only_for_valid_ids()
    {
        Assert.Equal("k12.png", ShortcutIcons.FileName("k12"));
        Assert.Throws<ArgumentException>(() => ShortcutIcons.FileName("../x"));
        Assert.Throws<ArgumentException>(() => ShortcutIcons.FileName("k3.1"));
    }

    [Fact]
    public void Orphans_are_files_without_shortcut()
    {
        var orphans = ShortcutIcons.Orphans(["k1.png", "k2.png", "notes.txt", "K9.PNG"], ["k1"]);
        Assert.Equal(["k2.png", "K9.PNG"], orphans);
    }

    [Fact]
    public void Removing_shortcut_deletes_icon_file()
    {
        using var dir = new TempDir();
        var store = new ShortcutIconStore(dir.Path);
        store.Save("k4", [1, 2, 3]);
        Assert.True(store.Exists("k4"));
        Assert.Equal([1, 2, 3], store.Read("k4"));

        store.Delete("k4");

        Assert.False(store.Exists("k4"));
        Assert.Null(store.Read("k4"));
    }

    [Fact]
    public void Cleanup_removes_only_orphan_pngs()
    {
        using var dir = new TempDir();
        var store = new ShortcutIconStore(dir.Path);
        store.Save("k1", [1]);
        store.Save("k2", [2]);
        File.WriteAllText(dir.File("beni-silme.txt"), "x");

        store.Cleanup(["k1"]);

        Assert.True(store.Exists("k1"));
        Assert.False(store.Exists("k2"));
        Assert.True(File.Exists(dir.File("beni-silme.txt")));
    }

    [Fact]
    public void Icon_commands_accept_ids_only()
    {
        Assert.True(new ShortcutsPickIconCommand("k3").IsValid());
        Assert.False(new ShortcutsPickIconCommand(@"C:\a.png").IsValid());
        Assert.True(new ShortcutsClearIconCommand("k3").IsValid());
        Assert.False(new ShortcutsClearIconCommand("k3.1").IsValid());
    }

    [Fact]
    public void View_carries_icon_when_given()
    {
        var s = new Shortcut("k1", "YouTube", ShortcutKind.Site, "https://youtube.com");
        Assert.Null(ShortcutRules.View(s).Icon);
        Assert.Equal("data:x", ShortcutRules.View(s, "data:x").Icon);
    }
    [Fact]
    public void Cleanup_is_skipped_when_shortcut_list_was_not_read()
    {
        Assert.False(ShortcutIcons.ShouldCleanup(readOk: false, json: "[]"));
        Assert.False(ShortcutIcons.ShouldCleanup(readOk: true, json: null));
        Assert.False(ShortcutIcons.ShouldCleanup(readOk: true, json: "  "));
        Assert.True(ShortcutIcons.ShouldCleanup(readOk: true, json: "[]"));
    }

    [Fact]
    public void Cleanup_survives_unreadable_folder()
    {
        using var dir = new TempDir();
        var notAFolder = dir.File("dosya");
        File.WriteAllText(notAFolder, "x");
        var store = new ShortcutIconStore(Path.Combine(notAFolder, "alt"));
        store.Cleanup(["k1"]); // atmamali
        Assert.True(File.Exists(notAFolder));
    }
}
