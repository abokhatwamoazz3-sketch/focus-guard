namespace FocusGuard.Core;

public enum ProtectMode
{
    /// <summary>Only block while you are typing (within GraceSeconds of your last keystroke).</summary>
    WhileTyping,
    /// <summary>Block every switch you did not ask for, typing or not.</summary>
    Always,
}

public sealed class FocusGuardSettings
{
    public const string DefaultPauseHotkey = "Ctrl+Alt+Shift+F";

    public bool Enabled { get; set; } = true;
    public ProtectMode Mode { get; set; } = ProtectMode.WhileTyping;
    /// <summary>How long after your last keystroke you still count as typing.</summary>
    public double GraceSeconds { get; set; } = 3;
    /// <summary>How long after a click, Alt+Tab or shortcut a new window counts as one you asked for.</summary>
    public int IntentWindowMs { get; set; } = 1500;
    /// <summary>A program that started just after your click or Enter may take this long to show its window.</summary>
    public int LaunchGraceSeconds { get; set; } = 20;
    public bool FlashBlockedWindow { get; set; } = true;
    public bool ShowNotifications { get; set; } = false;
    /// <summary>Process names (without .exe) that may always come to the front.</summary>
    public List<string> AllowList { get; set; } = new();
    public string PauseHotkey { get; set; } = DefaultPauseHotkey;

    /// <summary>A copy with every value inside its sensible range.</summary>
    public FocusGuardSettings Normalized()
    {
        var hk = HotkeyParser.TryParse(PauseHotkey, out var parsed, out _) ? parsed.ToString() : DefaultPauseHotkey;
        return new FocusGuardSettings
        {
            Enabled = Enabled,
            Mode = Enum.IsDefined(Mode) ? Mode : ProtectMode.WhileTyping,
            GraceSeconds = double.IsFinite(GraceSeconds) ? Math.Clamp(GraceSeconds, 0.5, 30) : 3,
            IntentWindowMs = Math.Clamp(IntentWindowMs, 300, 5000),
            LaunchGraceSeconds = Math.Clamp(LaunchGraceSeconds, 0, 120),
            FlashBlockedWindow = FlashBlockedWindow,
            ShowNotifications = ShowNotifications,
            AllowList = (AllowList ?? new())
                .Select(ProcessNames.Normalize)
                .Where(n => n.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            PauseHotkey = hk,
        };
    }
}

public static class ProcessNames
{
    /// <summary>"Code.EXE " -> "code".</summary>
    public static string Normalize(string? name)
    {
        var n = (name ?? "").Trim().ToLowerInvariant();
        if (n.EndsWith(".exe")) n = n[..^4];
        return n;
    }
}
