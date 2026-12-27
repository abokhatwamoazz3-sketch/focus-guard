# focus-guard

**Stops other apps from jumping in front of the window you're typing in.**

You're halfway through a sentence, an updater or a chat app pops up, and the rest of your sentence goes into the wrong window, or worse, an Enter press accepts a dialog you never read. focus-guard is a small tray app that notices when a window comes to the front without you asking, puts your window back, and makes the newcomer's taskbar button flash so you can look at it when you're ready.

It's one of the oldest open requests for Windows power tools ([PowerToys #65](https://github.com/microsoft/PowerToys/issues/65)).

## Download

Get `focus-guard-windows.zip` from the [latest release](https://github.com/abokhatwamoazz3-sketch/focus-guard/releases/latest), unzip it anywhere, and double-click `Start.bat`. Nothing to install: .NET is built into the .exe.

## What it looks like

- A shield in the tray: green when it's protecting you, grey when it's paused or off.
- Hover it to see how many windows it blocked today.
- Double-click it for settings and a list of recently blocked apps, with a button to always allow one.
- `Ctrl+Alt+Shift+F` pauses and resumes it (you can change the hotkey).

## How it decides

Every time a new window comes to the front, focus-guard checks these rules, in this order. The first one that matches wins.

| # | The new window is let through when... | Why |
|---|---|---|
| 1 | focus-guard is paused or switched off | |
| 2 | it's focus-guard's own settings window | |
| 3 | the window you were using closed or was minimized | Windows has to put *something* in front |
| 4 | you were in the Start menu, search, the taskbar or the desktop | you were launching something |
| 5 | it's Windows itself: Start, the task switcher, the lock screen, a UAC prompt | |
| 6 | it belongs to the same app you were using | Save dialogs, new tabs, an app's own popups |
| 7 | it's a dialog owned by the window you were using | |
| 8 | its app is on your allow list | |
| 9 | you clicked, pressed Alt+Tab, Esc, Enter, an F-key, the Win key or any Ctrl/Alt/Win shortcut in the last 1.5 seconds | you asked for a change |
| 10 | its app was started just after your last click, Enter or shortcut, and it shows up within 20 seconds | you launched it and it was slow to load |
| 11 | you weren't typing in the last 3 seconds (in the default "only while I'm typing" mode) | nothing to protect |
| 12 | the same app has already been sent back 5 times in 10 seconds | see "Apps that fight back" below |

If none of these match, the window is sent back: your window returns to the front and the newcomer's taskbar button flashes.

In **Always** mode, rule 11 is skipped: every switch you didn't ask for is blocked, typing or not.

### Your keys are never recorded

The keyboard hook only sorts each key press into a kind: typing, a modifier, or a key that asks for a change (shortcut, Enter, Esc, F-key). It keeps the time of the last one of each kind and nothing else. No key, text or window title is stored or sent anywhere, and focus-guard makes no network connections at all.

### Fake key presses don't count

Some apps get to the front by faking an Alt key press, because Windows lets the app that received the last input take the focus. focus-guard ignores key presses and clicks that Windows marks as injected by a program, so that trick doesn't count as you asking for the switch.

### Apps that fight back

A few apps force themselves to the front again the moment they lose it. Sending one back forever would make the screen flicker between two windows. After 5 blocks of the same app in 10 seconds, focus-guard lets it through and leaves that app alone for 30 seconds. If an app does this often, put it on the allow list or report it.

## Why not just change ForegroundLockTimeout?

Many guides suggest raising the `ForegroundLockTimeout` registry value. Windows already uses it: by default (200000 ms) a background app calling `SetForegroundWindow` only gets its taskbar button flashed. The apps that still steal focus are the ones that get around that rule, for example by faking input or by attaching to the input of the window in front. Raising the number doesn't stop them, so focus-guard doesn't offer it and changes no system setting at all.

## Limits

- **Apps running as administrator.** Windows doesn't let a normal app take the focus back from an elevated window, and a normal app may not see keys typed into an elevated window. If an elevated app steals your focus, focus-guard notes "could not switch back" in the recent list. Run focus-guard as administrator if that matters to you.
- **Full-screen games** that grab the screen are treated like any other window: if one jumps in while you type, it's sent back. Add it to the allow list if you want otherwise.
- **The intent windows are guesses.** A popup that appears within 1.5 seconds of a click elsewhere gets through, and a slow app you launched with the keyboard from a place other than Start or Enter (say, a global hotkey of another app) may be sent back once. Both numbers are in Settings.
- It has not been tested against every app. If it blocks something it shouldn't, or misses a stealer, please open an issue with the app's name.

## Install and run

You need Windows 10 or 11 and the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0).

From source:

```powershell
git clone https://github.com/abokhatwamoazz3-sketch/focus-guard
cd focus-guard
dotnet run --project src/FocusGuard.App
```

Build a folder you can copy anywhere:

```powershell
dotnet publish src/FocusGuard.App -c Release -r win-x64 --self-contained false -o publish
.\publish\focus-guard.exe
```

Every push also builds that folder on GitHub Actions; download it from the run's artifacts.

## Settings

Settings live in `%APPDATA%\focus-guard\settings.json`:

```json
{
  "Enabled": true,
  "Mode": "WhileTyping",
  "GraceSeconds": 3,
  "IntentWindowMs": 1500,
  "LaunchGraceSeconds": 20,
  "FlashBlockedWindow": true,
  "ShowNotifications": false,
  "AllowList": [ "keepass" ],
  "PauseHotkey": "Ctrl+Alt+Shift+F"
}
```

Values out of range are pulled back into range when loaded. A file that can't be read is kept as `settings.json.bad` and the defaults are used.

## Removing it

1. Untick **Start with Windows** in the tray menu. This deletes the one value focus-guard adds, `focus-guard` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
2. Choose **Exit**.
3. Delete the program folder and `%APPDATA%\focus-guard`.

That's everything. focus-guard changes nothing else on your PC, and when it exits its hooks go with it.

## Building and testing

```bash
dotnet test     # the decision rules, settings and hotkey parsing; runs on Windows, macOS and Linux
dotnet build    # the whole app; also builds on Linux thanks to EnableWindowsTargeting
```

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

MIT
