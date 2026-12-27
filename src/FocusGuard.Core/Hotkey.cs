namespace FocusGuard.Core;

/// <summary>Modifier flags, using the same values as the Win32 RegisterHotKey MOD_ constants.</summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8,
}

/// <summary>A key combination such as Ctrl+Alt+Shift+F. Key is a Windows virtual-key code.</summary>
public readonly record struct Hotkey(HotkeyModifiers Modifiers, int Key)
{
    public override string ToString() => HotkeyParser.Format(this);
}

public static class HotkeyParser
{
    private static readonly Dictionary<string, int> NamedKeys = BuildKeyTable();

    private static Dictionary<string, int> BuildKeyTable()
    {
        var t = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var c = 'A'; c <= 'Z'; c++) t[c.ToString()] = c;
        for (var d = 0; d <= 9; d++) t[d.ToString()] = 0x30 + d;
        for (var f = 1; f <= 24; f++) t["F" + f] = 0x6F + f;
        for (var n = 0; n <= 9; n++) t["Num" + n] = 0x60 + n;
        t["Space"] = 0x20; t["Enter"] = 0x0D; t["Tab"] = 0x09;
        t["Esc"] = 0x1B; t["Escape"] = 0x1B; t["Backspace"] = 0x08;
        t["Insert"] = 0x2D; t["Delete"] = 0x2E; t["Home"] = 0x24; t["End"] = 0x23;
        t["PageUp"] = 0x21; t["PageDown"] = 0x22;
        t["Left"] = 0x25; t["Up"] = 0x26; t["Right"] = 0x27; t["Down"] = 0x28;
        t["Pause"] = 0x13; t["ScrollLock"] = 0x91; t["PrintScreen"] = 0x2C;
        t["Minus"] = 0xBD; t["Plus"] = 0xBB; t["Comma"] = 0xBC; t["Period"] = 0xBE;
        return t;
    }

    private static string KeyName(int vk)
    {
        // Prefer the first (shortest, canonical) name: "Esc", not "Escape".
        foreach (var kv in NamedKeys) if (kv.Value == vk) return kv.Key;
        return "0x" + vk.ToString("X2");
    }

    /// <summary>Parses text like "Ctrl+Alt+Shift+F". A hotkey needs at least one modifier,
    /// except F13-F24, which no normal keyboard types with.</summary>
    public static bool TryParse(string? text, out Hotkey hotkey, out string error)
    {
        hotkey = default;
        error = "";
        if (string.IsNullOrWhiteSpace(text)) { error = "The hotkey is empty."; return false; }
        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var mods = HotkeyModifiers.None;
        int? key = null;
        foreach (var p in parts)
        {
            switch (p.ToLowerInvariant())
            {
                case "ctrl": case "control": mods |= HotkeyModifiers.Control; continue;
                case "alt": mods |= HotkeyModifiers.Alt; continue;
                case "shift": mods |= HotkeyModifiers.Shift; continue;
                case "win": case "windows": case "meta": mods |= HotkeyModifiers.Win; continue;
            }
            if (key is not null) { error = $"Only one key can follow the modifiers ('{p}' is extra)."; return false; }
            if (!NamedKeys.TryGetValue(p, out var vk)) { error = $"'{p}' is not a key name this app knows."; return false; }
            key = vk;
        }
        if (key is null) { error = "Add a key after the modifiers, for example Ctrl+Alt+F."; return false; }
        var isHighF = key >= 0x7C && key <= 0x87;
        if (mods == HotkeyModifiers.None && !isHighF) { error = "Add Ctrl, Alt, Shift or Win, or the key would stop working in other apps."; return false; }
        hotkey = new Hotkey(mods, key.Value);
        return true;
    }

    public static string Format(Hotkey h)
    {
        var parts = new List<string>();
        if (h.Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (h.Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (h.Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (h.Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        parts.Add(KeyName(h.Key));
        return string.Join("+", parts);
    }
}
