using FocusGuard.Core;
using Xunit;

public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Alt+Shift+F", "Ctrl+Alt+Shift+F")]
    [InlineData("shift + ctrl + f", "Ctrl+Shift+F")]
    [InlineData("Win+Alt+Escape", "Alt+Win+Esc")]
    [InlineData("Control+F12", "Ctrl+F12")]
    [InlineData("F13", "F13")]
    [InlineData("Ctrl+Num5", "Ctrl+Num5")]
    public void Parses_and_formats_in_one_order(string text, string expected)
    {
        Assert.True(HotkeyParser.TryParse(text, out var h, out var err), err);
        Assert.Equal(expected, h.ToString());
        Assert.True(HotkeyParser.TryParse(h.ToString(), out var again, out _));
        Assert.Equal(h, again);
    }

    [Fact]
    public void Uses_RegisterHotKey_values()
    {
        Assert.True(HotkeyParser.TryParse("Ctrl+Alt+Shift+Win+A", out var h, out _));
        Assert.Equal(1 | 2 | 4 | 8, (int)h.Modifiers);
        Assert.Equal(0x41, h.Key);
        Assert.True(HotkeyParser.TryParse("Alt+F4", out var f4, out _));
        Assert.Equal(0x73, f4.Key);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ctrl+Alt")]
    [InlineData("F")]
    [InlineData("Ctrl+F+G")]
    [InlineData("Ctrl+Banana")]
    public void Rejects_bad_hotkeys_with_a_reason(string text)
    {
        Assert.False(HotkeyParser.TryParse(text, out _, out var err));
        Assert.False(string.IsNullOrWhiteSpace(err));
    }
}
