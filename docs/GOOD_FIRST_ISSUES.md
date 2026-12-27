# Good first issues

Small, self-contained pieces of work. Each one can be done and tested on its own.

1. **Per-app intent window.** Some apps take longer than 1.5 seconds to open a window after a click. Let the allow list take an optional number of seconds per app (`slowapp:5`), parsed in `Settings.cs`, with tests.
2. **"Block always" list.** The opposite of the allow list: apps that are always sent back, typing or not. One new rule in `FocusDecider`, placed before rule 9, with tests.
3. **Count per app.** Show in the settings window how many times each app was blocked today, using `BlockLog`.
4. **Pause for N minutes.** A tray menu item that pauses for 15 or 60 minutes and resumes by itself. The timer logic can live in Core and be tested with fake times.
5. **Export the recent list.** A button that copies the recently blocked list as text, for bug reports.
6. **Tray icon in high contrast.** Draw the icon with system colours when Windows high contrast mode is on (`SystemInformation.HighContrast`).
7. **More shell windows.** Find Windows screens that should never be blocked (the emoji panel, the clipboard history panel, Snap layouts) and add their window class or process to `ShellWindows`, with a test each.
8. **Translate the settings window.** Move the strings into a resource file so they can be translated.
