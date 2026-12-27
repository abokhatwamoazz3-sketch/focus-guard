using System.Diagnostics;
using FocusGuard.Core;

namespace FocusGuard.App;

/// <summary>Turns a window handle into the facts the decider needs. Titles are never read.</summary>
internal static class WindowInspector
{
    public static WindowInfo? Describe(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !Native.IsWindow(hwnd)) return null;
        Native.GetWindowThreadProcessId(hwnd, out var pid);
        var name = "";
        DateTime? start = null;
        try
        {
            using var p = Process.GetProcessById((int)pid);
            name = p.ProcessName;
            try { start = p.StartTime.ToUniversalTime(); } catch (Exception) { /* elevated or protected process */ }
        }
        catch (ArgumentException) { /* the process already exited */ }
        var owner = Native.GetAncestor(hwnd, Native.GA_ROOTOWNER);
        if (owner == hwnd) owner = IntPtr.Zero;
        return new WindowInfo(hwnd.ToInt64(), (int)pid, name, Native.ClassOf(hwnd), owner.ToInt64(), IsUsable(hwnd), start);
    }

    public static bool IsUsable(IntPtr hwnd) =>
        hwnd != IntPtr.Zero && Native.IsWindow(hwnd) && Native.IsWindowVisible(hwnd) && !Native.IsIconic(hwnd);
}
