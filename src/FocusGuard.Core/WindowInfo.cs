namespace FocusGuard.Core;

/// <summary>What the decision needs to know about a top-level window. Titles are not collected.</summary>
public sealed record WindowInfo(
    long Handle,
    int ProcessId,
    string ProcessName,
    string ClassName,
    long RootOwner = 0,
    bool IsUsable = true,
    DateTime? ProcessStart = null);

public static class ShellWindows
{
    // Window classes that belong to the Windows shell itself.
    public static readonly HashSet<string> Classes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "MultitaskingViewFrame",
        "XamlExplorerHostIslandWindow", "TaskListThumbnailWnd", "ForegroundStaging",
        "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland", "#32768",
    };

    // Processes that host Start, search, the lock screen and UAC.
    public static readonly HashSet<string> Processes = new(StringComparer.OrdinalIgnoreCase)
    {
        "startmenuexperiencehost", "searchhost", "searchapp", "searchui", "shellexperiencehost",
        "lockapp", "consent", "logonui", "shellhost",
    };

    public static bool IsShell(WindowInfo w) =>
        Classes.Contains(w.ClassName) || Processes.Contains(ProcessNames.Normalize(w.ProcessName));
}
