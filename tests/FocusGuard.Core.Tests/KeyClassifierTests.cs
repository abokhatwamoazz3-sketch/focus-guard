using FocusGuard.Core;
using Xunit;

public class KeyClassifierTests
{
    [Theory]
    [InlineData(0x41, false, false, false, false, KeyKind.Typing)]        // A
    [InlineData(0x20, false, false, false, false, KeyKind.Typing)]        // Space
    [InlineData(0x08, false, false, false, false, KeyKind.Typing)]        // Backspace
    [InlineData(0x0D, false, false, false, false, KeyKind.TypingAndIntent)] // Enter
    [InlineData(0xA0, false, false, false, false, KeyKind.Modifier)]      // Left Shift
    [InlineData(0x11, true, false, false, false, KeyKind.Modifier)]       // Ctrl alone
    [InlineData(0x5B, false, false, false, false, KeyKind.Intent)]        // Win
    [InlineData(0x09, false, true, false, false, KeyKind.Intent)]         // Alt+Tab
    [InlineData(0x53, true, false, false, false, KeyKind.Intent)]         // Ctrl+S
    [InlineData(0x1B, false, false, false, false, KeyKind.Intent)]        // Esc
    [InlineData(0x70, false, false, false, false, KeyKind.Intent)]        // F1
    [InlineData(0xB6, false, false, false, false, KeyKind.Intent)]        // Launch Mail key
    [InlineData(0x51, true, true, false, true, KeyKind.Typing)]           // AltGr+Q types @ on German keyboards
    [InlineData(0x51, true, true, true, true, KeyKind.Intent)]            // ...but not with Win
    public void Sorts_keys(int vk, bool ctrl, bool alt, bool win, bool altGr, KeyKind expected) =>
        Assert.Equal(expected, KeyClassifier.Classify(vk, ctrl, alt, win, altGr));
}
