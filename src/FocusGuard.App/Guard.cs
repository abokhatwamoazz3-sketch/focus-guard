using System.ComponentModel;
using System.Runtime.InteropServices;
using FocusGuard.Core;

namespace FocusGuard.App;

/// <summary>
/// Watches input and foreground changes and asks the decider about each change.
/// Hooks are installed on the UI thread, which runs the message loop they need.
/// Only the kind of each key press is passed on; keys are never recorded.
/// </summary>
internal sealed class Guard : IDisposable
{
    private readonly FocusDecider _decider;
    private readonly BlockLog _log;
    private readonly Func<bool> _flash;
    private readonly Native.LowLevelProc _keyboardProc;
    private readonly Native.LowLevelProc _mouseProc;
    private readonly Native.WinEventProc _foregroundProc;
    private IntPtr _keyboardHook, _mouseHook, _foregroundHook;
    private IntPtr _current;

    public event Action<BlockRecord>? Blocked;

    public Guard(FocusDecider decider, BlockLog log, Func<bool> flash)
    {
        _decider = decider;
        _log = log;
        _flash = flash;
        // Keep the delegates in fields so the garbage collector never frees them while Windows calls them.
        _keyboardProc = OnKeyboard;
        _mouseProc = OnMouse;
        _foregroundProc = OnForeground;
    }

    public void Start()
    {
        var module = Native.GetModuleHandle(null);
        _keyboardHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _keyboardProc, module, 0);
        if (_keyboardHook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not watch the keyboard.");
        _mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _mouseProc, module, 0);
        if (_mouseHook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not watch the mouse.");
        _foregroundHook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero, _foregroundProc, 0, 0, Native.WINEVENT_OUTOFCONTEXT);
        if (_foregroundHook == IntPtr.Zero) throw new InvalidOperationException("Could not watch window changes.");
        _current = Native.GetForegroundWindow();
    }

    private IntPtr OnKeyboard(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var msg = wParam.ToInt32();
            if (msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN)
            {
                var k = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
                // Keys sent by programs, not typed by you, never count. Some apps fake an
                // Alt press to get to the front; this is how that trick is ignored.
                if ((k.flags & Native.LLKHF_INJECTED) == 0)
                {
                    var ctrl = Native.IsDown(Native.VK_CONTROL);
                    var alt = Native.IsDown(Native.VK_MENU) || msg == Native.WM_SYSKEYDOWN;
                    var win = Native.IsDown(Native.VK_LWIN) || Native.IsDown(Native.VK_RWIN);
                    var altGr = Native.IsDown(Native.VK_RMENU) && Native.IsDown(Native.VK_LCONTROL);
                    _decider.OnKey(DateTime.UtcNow, KeyClassifier.Classify((int)k.vkCode, ctrl, alt, win, altGr));
                }
            }
        }
        return Native.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
    }

    private IntPtr OnMouse(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var msg = wParam.ToInt32();
            if (msg is Native.WM_LBUTTONDOWN or Native.WM_RBUTTONDOWN or Native.WM_MBUTTONDOWN or Native.WM_XBUTTONDOWN)
            {
                var m = Marshal.PtrToStructure<Native.MSLLHOOKSTRUCT>(lParam);
                if ((m.flags & Native.LLMHF_INJECTED) == 0) _decider.OnMouseDown(DateTime.UtcNow);
            }
        }
        return Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    private void OnForeground(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (hwnd == IntPtr.Zero || hwnd == _current) return;
        var previous = WindowInspector.Describe(_current);
        var next = WindowInspector.Describe(hwnd);
        var decision = _decider.OnForegroundChanged(DateTime.UtcNow, previous, next);
        if (decision.Verdict == Verdict.Allow || previous is null || next is null)
        {
            _current = hwnd;
            return;
        }
        var reason = decision.Reason;
        if (!ReturnTo(_current, hwnd))
        {
            reason += " Could not switch back (the window may belong to an app running as administrator).";
            _current = Native.GetForegroundWindow();
        }
        var record = new BlockRecord(DateTime.Now, next.ProcessName, reason);
        _log.Add(record);
        Blocked?.Invoke(record);
    }

    /// <summary>Puts your window back in front and makes the newcomer's taskbar button flash instead.</summary>
    private bool ReturnTo(IntPtr target, IntPtr intruder)
    {
        var me = Native.GetCurrentThreadId();
        var other = Native.GetWindowThreadProcessId(intruder, out _);
        // Sharing input state with the window now in front is what allows taking the focus back.
        var attached = other != 0 && other != me && Native.AttachThreadInput(me, other, true);
        try
        {
            Native.SetForegroundWindow(target);
            Native.BringWindowToTop(target);
        }
        finally
        {
            if (attached) Native.AttachThreadInput(me, other, false);
        }
        if (_flash())
        {
            var info = new Native.FLASHWINFO
            {
                cbSize = (uint)Marshal.SizeOf<Native.FLASHWINFO>(),
                hwnd = intruder,
                dwFlags = Native.FLASHW_TRAY | Native.FLASHW_TIMERNOFG,
            };
            Native.FlashWindowEx(ref info);
        }
        return Native.GetForegroundWindow() == target;
    }

    public void Dispose()
    {
        if (_keyboardHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(_keyboardHook); _keyboardHook = IntPtr.Zero; }
        if (_mouseHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
        if (_foregroundHook != IntPtr.Zero) { Native.UnhookWinEvent(_foregroundHook); _foregroundHook = IntPtr.Zero; }
    }
}
