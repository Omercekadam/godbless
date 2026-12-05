using Godbless.Core.Store;

namespace Godbless.Tests.Store;

public sealed class JsonStoreTests : IDisposable
{
    private readonly TempDir _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Write_then_Read_returns_same_json()
    {
        var store = new JsonStore(_dir.Path);
        store.Write("settings", "{\"a\":1}");

        var result = store.Read("settings");

        Assert.Equal("{\"a\":1}", result.Json);
        Assert.False(result.RestoredFromBackup);
    }

    [Theory]
    [InlineData("layouts")]
    [InlineData("../settings")]
    [InlineData("")]
    public void Write_rejects_unknown_key(string key)
    {
        var store = new JsonStore(_dir.Path);

        Assert.Throws<ArgumentException>(() => store.Write(key, "{}"));
    }

    [Fact]
    public void Write_rejects_invalid_json()
    {
        var store = new JsonStore(_dir.Path);

        Assert.Throws<ArgumentException>(() => store.Write("settings", "{"));
    }

    [Fact]
    public void Write_rejects_oversize_json()
    {
        var store = new JsonStore(_dir.Path, maxBytes: 16);

        // Gecerli ama 20 baytlik JSON, sinir 16: hata boyuttan gelmeli, gecersiz JSON'dan degil
        var ex = Assert.Throws<ArgumentException>(() => store.Write("settings", "{\"a\":\"012345678901\"}"));
        Assert.Contains("bayt", ex.Message);
    }

    [Fact]
    public void Second_write_keeps_previous_version_in_bak()
    {
        var store = new JsonStore(_dir.Path);
        store.Write("settings", "{\"v\":1}");
        store.Write("settings", "{\"v\":2}");

        Assert.Equal("{\"v\":1}", File.ReadAllText(_dir.File("settings.json.bak")));
        Assert.Equal("{\"v\":2}", store.Read("settings").Json);
    }

    [Fact]
    public void Read_corrupt_main_falls_back_to_bak()
    {
        var store = new JsonStore(_dir.Path);
        store.Write("settings", "{\"v\":1}");
        store.Write("settings", "{\"v\":2}");
        File.WriteAllText(_dir.File("settings.json"), "{bozuk");

        var result = store.Read("settings");

        Assert.Equal("{\"v\":1}", result.Json);
        Assert.True(result.RestoredFromBackup);
    }

    [Fact]
    public void Read_missing_returns_null()
    {
        var store = new JsonStore(_dir.Path);

        var result = store.Read("rules");

        Assert.Null(result.Json);
        Assert.False(result.RestoredFromBackup);
    }

    [Fact]
    public void Read_corrupt_main_and_bak_returns_null()
    {
        var store = new JsonStore(_dir.Path);
        File.WriteAllText(_dir.File("settings.json"), "{bozuk");
        File.WriteAllText(_dir.File("settings.json.bak"), "[bozuk");

        var result = store.Read("settings");

        Assert.Null(result.Json);
        Assert.False(result.RestoredFromBackup);
    }
}
