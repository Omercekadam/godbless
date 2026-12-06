using System.Text.Json;
using Godbless.Core.Bridge;
using Godbless.Core.Imaging;

namespace Godbless.Tests.Imaging;

public sealed class BackgroundFilesTests
{
    private static string Envelope(string type, string data) => $"{{\"type\":\"{type}\",\"data\":{data}}}";

    [Fact]
    public void Data_url_has_jpeg_prefix()
    {
        Assert.Equal("data:image/jpeg;base64,AQID", BackgroundFiles.ToDataUrl([1, 2, 3]));
        Assert.Equal("data:image/png;base64,AQID", BackgroundFiles.ToPngDataUrl([1, 2, 3]));
    }

    [Fact]
    public async Task Background_commands_take_no_arguments()
    {
        var router = new CommandRouter();
        var calls = 0;
        router.Register<ThemePickBackgroundCommand>("theme.pickBackground", _ => { calls++; return Task.CompletedTask; });
        router.Register<ThemeClearBackgroundCommand>("theme.clearBackground", _ => { calls++; return Task.CompletedTask; });

        Assert.Equal(RouteResult.InvalidData, await router.RouteAsync(Envelope("theme.pickBackground", "{\"path\":\"C:/x.jpg\"}")));
        Assert.Equal(RouteResult.Handled, await router.RouteAsync(Envelope("theme.pickBackground", "{}")));
        Assert.Equal(RouteResult.Handled, await router.RouteAsync(Envelope("theme.clearBackground", "{}")));
        Assert.Equal(2, calls);
    }

    [Fact]
    public void Store_replaces_and_reads_back()
    {
        using var dir = new TempDir();
        var store = new BackgroundStore(dir.Path);
        Assert.Null(store.Read());

        store.Replace([1, 2], [3], 0.25);

        var bg = store.Read()!;
        Assert.Equal([1, 2], bg.Image);
        Assert.Equal([3], bg.Blurred);
        Assert.Equal(0.25, bg.Luminance);
        store.Remove();
        Assert.Null(store.Read());
        Assert.Empty(Directory.GetFiles(dir.Path));
    }

    [Fact]
    public void Decode_failure_keeps_previous_background()
    {
        using var dir = new TempDir();
        var store = new BackgroundStore(dir.Path);
        store.Replace([1, 2], [3], 0.5);
        // Yazma yarida kalirsa (hedef bir klasorle kilitli) eski cift bozulmadan durur.
        Directory.CreateDirectory(dir.File(BackgroundFiles.Blurred + ".tmp"));

        Assert.NotNull(Record.Exception(() => store.Replace([9, 9], [9], 0.9)));

        var bg = store.Read()!;
        Assert.Equal([1, 2], bg.Image);
        Assert.Equal([3], bg.Blurred);
    }
}
