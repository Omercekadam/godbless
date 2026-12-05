using Godbless.Core.Bridge;

namespace Godbless.Tests.Bridge;

public sealed class CommandRouterTests
{
    private static string Envelope(string type, string data) => $"{{\"type\":\"{type}\",\"data\":{data}}}";

    [Fact]
    public async Task Route_known_command_invokes_handler_with_typed_data()
    {
        var router = new CommandRouter();
        AppFocusCommand? received = null;
        router.Register<AppFocusCommand>("app.focus", c => { received = c; return Task.CompletedTask; });

        var result = await router.RouteAsync(Envelope("app.focus", "{\"aumid\":\"x\"}"));

        Assert.Equal(RouteResult.Handled, result);
        Assert.Equal("x", received?.Aumid);
    }

    [Theory]
    [InlineData("shell.run")]
    [InlineData("process.start")]
    public async Task Route_unknown_type_is_rejected(string type)
    {
        var router = new CommandRouter();
        var called = false;
        router.Register<UiReadyCommand>("ui.ready", _ => { called = true; return Task.CompletedTask; });

        var result = await router.RouteAsync(Envelope(type, "{\"path\":\"c:\\\\x\"}"));

        Assert.Equal(RouteResult.UnknownType, result);
        Assert.False(called);
    }

    [Fact]
    public async Task Route_extra_field_is_invalid()
    {
        var router = new CommandRouter();
        var called = false;
        router.Register<UiReadyCommand>("ui.ready", _ => { called = true; return Task.CompletedTask; });

        var result = await router.RouteAsync(Envelope("ui.ready", "{\"path\":\"c:\\\\x\"}"));

        Assert.Equal(RouteResult.InvalidData, result);
        Assert.False(called);
    }

    [Fact]
    public async Task Route_missing_required_field_is_invalid()
    {
        var router = new CommandRouter();
        router.Register<AppFocusCommand>("app.focus", _ => Task.CompletedTask);

        Assert.Equal(RouteResult.InvalidData, await router.RouteAsync(Envelope("app.focus", "{}")));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("{\"data\":{}}")]
    public async Task Route_malformed_json_is_malformed(string json)
    {
        var router = new CommandRouter();
        router.Register<UiReadyCommand>("ui.ready", _ => Task.CompletedTask);

        Assert.Equal(RouteResult.Malformed, await router.RouteAsync(json));
    }

    [Theory]
    [InlineData(319)]
    [InlineData(561)]
    public async Task Shell_apply_width_out_of_range_is_invalid(int width)
    {
        var router = new CommandRouter();
        router.Register<ShellApplyCommand>("shell.apply", _ => Task.CompletedTask);

        var result = await router.RouteAsync(Envelope("shell.apply",
            $"{{\"screenId\":\"s\",\"layout\":\"strip\",\"edge\":\"right\",\"width\":{width}}}"));

        Assert.Equal(RouteResult.InvalidData, result);
    }

    [Fact]
    public async Task Store_save_unknown_key_is_invalid()
    {
        var router = new CommandRouter();
        router.Register<StoreSaveCommand>("store.save", _ => Task.CompletedTask);

        var result = await router.RouteAsync(Envelope("store.save", "{\"key\":\"layouts\",\"json\":\"{}\"}"));

        Assert.Equal(RouteResult.InvalidData, result);
    }

    [Theory]
    [InlineData("C:\\\\x.exe")]
    [InlineData("..\\\\a")]
    [InlineData("a b")]
    public async Task Game_exceptions_reject_path_like_names(string process)
    {
        var router = new CommandRouter();
        router.Register<GameSetExceptionsCommand>("game.setExceptions", _ => Task.CompletedTask);

        var result = await router.RouteAsync(Envelope("game.setExceptions", $"{{\"processes\":[\"cs2\",\"{process}\"]}}"));

        Assert.Equal(RouteResult.InvalidData, result);
    }
}
