namespace FocusGuard.Core;

public enum KeyKind
{
    /// <summary>Shift, Ctrl or Alt on their own: says nothing yet.</summary>
    Modifier,
    /// <summary>Writing: letters, digits, punctuation, Backspace, arrows.</summary>
    Typing,
    /// <summary>A key that asks for a window change: shortcuts, Win, F-keys, Esc.</summary>
    Intent,
    /// <summary>Enter: you were typing, and it may open something (Run box, a terminal).</summary>
    TypingAndIntent,
}

/// <summary>Sorts a key press. Only the kind is kept; which key was pressed is never stored.</summary>
public static class KeyClassifier
{
    public static KeyKind Classify(int vk, bool ctrl, bool alt, bool win, bool altGr = false)
    {
        // Shift, Ctrl, Alt (generic, left and right).
        if (vk is 0x10 or 0x11 or 0x12 or (>= 0xA0 and <= 0xA5)) return KeyKind.Modifier;
        // Win keys open Start or start a Win+ shortcut.
        if (vk is 0x5B or 0x5C) return KeyKind.Intent;
        // AltGr (Ctrl+Alt on many layouts) types characters such as @ and {.
        if (altGr && !win) return vk == 0x0D ? KeyKind.TypingAndIntent : KeyKind.Typing;
        if (ctrl || alt || win) return KeyKind.Intent;
        if (vk == 0x0D) return KeyKind.TypingAndIntent;
        // Esc, F1-F24, the menu key, and browser/media/launch keys.
        if (vk == 0x1B || (vk >= 0x70 && vk <= 0x87) || vk == 0x5D || (vk >= 0xA6 && vk <= 0xB7)) return KeyKind.Intent;
        return KeyKind.Typing;
    }
}
