using Godbless.Core.Hotkeys;

namespace Godbless.Tests.Hotkeys;

public sealed class HotkeyParserTests
{
    [Theory]
    [InlineData("Ctrl+Alt+H")]
    [InlineData("alt+ctrl+h")]
    [InlineData("Ctrl+Shift+F5")]
    [InlineData("Win+Alt+0")]
    public void Parses_valid_hotkeys(string text)
    {
        Assert.True(HotkeyParser.TryParse(text, out _));
    }

    [Fact]
    public void Parsed_values_use_win32_codes()
    {
        Assert.True(HotkeyParser.TryParse("Ctrl+Alt+H", out var hotkey));
        Assert.Equal(HotkeyModifiers.Control | HotkeyModifiers.Alt, hotkey.Modifiers);
        Assert.Equal(0x48, hotkey.VirtualKey);

        Assert.True(HotkeyParser.TryParse("Ctrl+Shift+F5", out var f5));
        Assert.Equal(0x74, f5.VirtualKey);
    }

    [Theory]
    [InlineData("H")]
    [InlineData("Shift+H")]
    [InlineData("Ctrl+Alt")]
    [InlineData("Ctrl+Alt+Enter")]
    [InlineData("Ctrl+Alt+F13")]
    [InlineData("Ctrl+Ctrl+H")]
    [InlineData("")]
    public void Rejects_invalid_hotkeys(string text)
    {
        Assert.False(HotkeyParser.TryParse(text, out _));
    }
}
