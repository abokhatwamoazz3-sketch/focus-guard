namespace FocusGuard.Core;

public enum Verdict { Allow, Block }

public sealed record Decision(Verdict Verdict, string Reason)
{
    public static Decision Allow(string reason) => new(Verdict.Allow, reason);
    public static Decision Block(string reason) => new(Verdict.Block, reason);
}

/// <summary>
/// Decides whether a window that just came to the front may stay there.
/// The app feeds it three kinds of events: key presses (only their kind),
/// mouse clicks, and foreground changes. It never touches Windows itself.
/// </summary>
public sealed class FocusDecider
{
    /// <summary>After this many blocks of one app inside FightWindow, stop fighting it for GiveUpFor.</summary>
    public const int MaxFights = 5;
    public static readonly TimeSpan FightWindow = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan GiveUpFor = TimeSpan.FromSeconds(30);

    private readonly int _ownProcessId;
    private readonly Dictionary<string, List<DateTime>> _fights = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTime> _givenUpUntil = new(StringComparer.OrdinalIgnoreCase);

    public FocusDecider(FocusGuardSettings settings, int ownProcessId = -1)
    {
        Settings = settings.Normalized();
        _ownProcessId = ownProcessId;
    }

    public FocusGuardSettings Settings { get; set; }
    public bool Paused { get; set; }
    public DateTime LastTyping { get; private set; } = DateTime.MinValue;
    public DateTime LastIntent { get; private set; } = DateTime.MinValue;
    public int BlockedCount { get; private set; }

    public void OnKey(DateTime time, KeyKind kind)
    {
        if (kind is KeyKind.Typing or KeyKind.TypingAndIntent) LastTyping = time;
        if (kind is KeyKind.Intent or KeyKind.TypingAndIntent) LastIntent = time;
    }

    /// <summary>Any mouse button press: a click on a window, the taskbar or a desktop icon.</summary>
    public void OnMouseDown(DateTime time) => LastIntent = time;

    public Decision OnForegroundChanged(DateTime time, WindowInfo? previous, WindowInfo? next)
    {
        var s = Settings;
        if (next is null) return Decision.Allow("No window came to the front.");
        if (!s.Enabled || Paused) return Decision.Allow("Paused.");
        if (next.ProcessId == _ownProcessId) return Decision.Allow("focus-guard's own window.");
        if (previous is null) return Decision.Allow("There was no window to protect.");
        if (next.Handle == previous.Handle) return Decision.Allow("Same window.");
        if (!previous.IsUsable) return Decision.Allow("The window you were using closed or was minimized.");
        if (ShellWindows.IsShell(previous)) return Decision.Allow("You were in the Start menu, taskbar, search or desktop.");
        if (ShellWindows.IsShell(next)) return Decision.Allow("Windows itself (Start, task switcher, lock screen, UAC).");
        if (next.ProcessId == previous.ProcessId) return Decision.Allow("A window of the same app.");
        if (next.RootOwner != 0 && (next.RootOwner == previous.Handle || next.RootOwner == previous.RootOwner))
            return Decision.Allow("A dialog of the window you were using.");
        if (s.AllowList.Contains(ProcessNames.Normalize(next.ProcessName), StringComparer.OrdinalIgnoreCase))
            return Decision.Allow("On your allow list.");
        if (LastIntent != DateTime.MinValue && time - LastIntent <= TimeSpan.FromMilliseconds(s.IntentWindowMs))
            return Decision.Allow("You clicked, pressed Alt+Tab, Enter or a shortcut just before.");
        if (StartedByYou(time, next)) return Decision.Allow("An app you started moments ago.");
        if (s.Mode == ProtectMode.WhileTyping && (LastTyping == DateTime.MinValue || time - LastTyping > TimeSpan.FromSeconds(s.GraceSeconds)))
            return Decision.Allow("You were not typing.");

        var name = ProcessNames.Normalize(next.ProcessName);
        if (_givenUpUntil.TryGetValue(name, out var until) && time < until)
            return Decision.Allow("This app keeps forcing itself forward, so focus-guard stopped fighting it for a while.");
        var list = _fights.TryGetValue(name, out var l) ? l : _fights[name] = new List<DateTime>();
        list.RemoveAll(t => time - t > FightWindow);
        if (list.Count >= MaxFights)
        {
            list.Clear();
            _givenUpUntil[name] = time + GiveUpFor;
            return Decision.Allow("This app keeps forcing itself forward, so focus-guard stopped fighting it for a while.");
        }
        list.Add(time);
        BlockedCount++;
        return Decision.Block(s.Mode == ProtectMode.Always
            ? "Came to the front without you asking."
            : "Came to the front while you were typing.");
    }

    private bool StartedByYou(DateTime time, WindowInfo next)
    {
        if (LastIntent == DateTime.MinValue || next.ProcessStart is not DateTime start) return false;
        var grace = TimeSpan.FromSeconds(Settings.LaunchGraceSeconds);
        return start >= LastIntent - TimeSpan.FromSeconds(1)
            && start <= LastIntent + grace
            && time - LastIntent <= grace;
    }
}
