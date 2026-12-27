# Contributing to focus-guard

The goal: **never let a window you didn't ask for take your keystrokes, and never block one you did ask for.** The second half matters as much as the first. A tool that blocks a window you just opened gets uninstalled.

## How the code is laid out

```
src/FocusGuard.Core/     every decision, with no Windows calls; builds and tests anywhere
  FocusDecider.cs        the rules in the README table, in the same order
  KeyClassifier.cs       sorts a key press into typing / modifier / intent
  WindowInfo.cs          what the decider knows about a window, and the list of shell windows
  Settings.cs            settings and their allowed ranges
  Hotkey.cs              "Ctrl+Alt+Shift+F" <-> RegisterHotKey values
  JsonFile.cs            loading and saving settings
  StartupEntry.cs        the "Start with Windows" command
src/FocusGuard.App/      the Windows part: hooks, tray icon, settings window
  Guard.cs               keyboard, mouse and foreground hooks; sends windows back
  Native.cs              every Win32 call in one file
tests/FocusGuard.Core.Tests/
```

If a change can live in Core, put it there and test it. The App project should stay a thin layer that turns Windows events into calls on `FocusDecider`.

## Running the tests

```bash
dotnet test
```

Every rule in `FocusDecider` has a test that shows a window being let through or sent back. When you change a rule, add a test with a made-up window for the case you're fixing. Use invented app names (`contoso-updater`), never real people's data.

## Reporting an app that steals focus, or one that gets blocked wrongly

Open an issue with the app's name and version, what you were doing, and what the **Recently blocked** list says. That list shows the app name and the rule that decided, and no window titles.

## Style

- Keep user-facing text plain: say what happened and what to do.
- No new NuGet packages in the app. The tests use xUnit only.
- No network access, telemetry or logging to disk.
