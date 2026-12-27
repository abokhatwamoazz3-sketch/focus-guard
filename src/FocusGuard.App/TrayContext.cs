using FocusGuard.Core;

namespace FocusGuard.App;

/// <summary>The tray icon and its menu. Owns everything the app starts, and stops it all on exit.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private readonly string _settingsPath = Path.Combine(JsonFile.DefaultFolder("focus-guard"), "settings.json");
    private readonly string _exePath = Environment.ProcessPath ?? Application.ExecutablePath;
    private readonly FocusDecider _decider;
    private readonly BlockLog _log = new();
    private readonly Guard _guard;
    private readonly HotkeyWindow _hotkey = new();
    private readonly NotifyIcon _tray = new();
    private readonly Icon _onIcon = TrayIcons.Make(Color.FromArgb(0, 120, 90));
    private readonly Icon _offIcon = TrayIcons.Make(Color.Gray);
    private readonly ToolStripMenuItem _pauseItem = new("Pause");
    private readonly ToolStripMenuItem _startupItem = new("Start with Windows");
    private string? _hotkeyProblem;

    public TrayContext()
    {
        _decider = new FocusDecider(JsonFile.Load<FocusGuardSettings>(_settingsPath), Environment.ProcessId);
        _guard = new Guard(_decider, _log, () => _decider.Settings.FlashBlockedWindow);
        _guard.Blocked += OnBlocked;
        _hotkey.Pressed += TogglePause;

        _pauseItem.Click += (_, _) => TogglePause();
        _startupItem.Click += (_, _) => ToggleStartup();
        var menu = new ContextMenuStrip();
        menu.Items.Add(_pauseItem);
        menu.Items.Add("Settings and recent blocks...", null, (_, _) => ShowSettings());
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        menu.Opening += (_, _) => _startupItem.Checked = StartupRegistry.IsEnabled(_exePath);
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => ShowSettings();

        try { _guard.Start(); }
        catch (Exception e)
        {
            MessageBox.Show("focus-guard could not start: " + e.Message, "focus-guard", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _guard.Dispose();
            throw;
        }
        ApplyHotkey();
        _tray.Visible = true;
        Refresh();
        if (_hotkeyProblem is not null) _tray.ShowBalloonTip(5000, "focus-guard", _hotkeyProblem, ToolTipIcon.Warning);
    }

    private void ApplyHotkey()
    {
        _hotkeyProblem = null;
        if (HotkeyParser.TryParse(_decider.Settings.PauseHotkey, out var hk, out _) && !_hotkey.Register(hk))
            _hotkeyProblem = $"{hk} is already used by another app, so the pause hotkey is off. Pick another one in Settings.";
    }

    private void TogglePause()
    {
        _decider.Paused = !_decider.Paused;
        Refresh();
    }

    private void ToggleStartup()
    {
        try
        {
            if (StartupRegistry.IsEnabled(_exePath)) StartupRegistry.Disable();
            else StartupRegistry.Enable(_exePath);
        }
        catch (Exception e)
        {
            MessageBox.Show("Could not change the startup setting: " + e.Message, "focus-guard");
        }
    }

    private void ShowSettings()
    {
        using var form = new SettingsForm(_decider.Settings, _log.Items);
        if (form.ShowDialog() != DialogResult.OK) return;
        _decider.Settings = form.Result;
        JsonFile.Save(_settingsPath, form.Result);
        ApplyHotkey();
        if (_hotkeyProblem is not null) MessageBox.Show(_hotkeyProblem, "focus-guard");
        Refresh();
    }

    private void OnBlocked(BlockRecord r)
    {
        Refresh();
        if (_decider.Settings.ShowNotifications)
            _tray.ShowBalloonTip(3000, "Kept your focus", $"{r.ProcessName} tried to come to the front.", ToolTipIcon.Info);
    }

    private void Refresh()
    {
        var on = _decider.Settings.Enabled && !_decider.Paused;
        _tray.Icon = on ? _onIcon : _offIcon;
        _pauseItem.Text = _decider.Paused ? "Resume" : "Pause";
        var today = _log.CountSince(DateTime.Today);
        var state = !_decider.Settings.Enabled ? "off" : _decider.Paused ? "paused" : "on";
        // Tray tooltips are limited to 63 characters.
        var tip = $"focus-guard: {state}, {today} blocked today";
        _tray.Text = tip.Length > 63 ? tip[..63] : tip;
    }

    protected override void ExitThreadCore()
    {
        _guard.Dispose();
        _hotkey.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _onIcon.Dispose();
        _offIcon.Dispose();
        base.ExitThreadCore();
    }
}
