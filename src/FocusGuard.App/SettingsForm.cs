using FocusGuard.Core;

namespace FocusGuard.App;

/// <summary>Settings and the list of recently blocked apps. Built in code, no designer files.</summary>
internal sealed class SettingsForm : Form
{
    private readonly CheckBox _enabled = new() { Text = "Protect my focus", AutoSize = true };
    private readonly ComboBox _mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly NumericUpDown _grace = new() { Minimum = 0.5m, Maximum = 30, DecimalPlaces = 1, Increment = 0.5m, Width = 80 };
    private readonly NumericUpDown _intent = new() { Minimum = 300, Maximum = 5000, Increment = 100, Width = 80 };
    private readonly NumericUpDown _launch = new() { Minimum = 0, Maximum = 120, Width = 80 };
    private readonly CheckBox _flash = new() { Text = "Flash the blocked app's taskbar button", AutoSize = true };
    private readonly CheckBox _notify = new() { Text = "Show a notification for each block", AutoSize = true };
    private readonly TextBox _allow = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Width = 260, Height = 80 };
    private readonly TextBox _hotkey = new() { Width = 180 };
    private readonly Label _hotkeyError = new() { AutoSize = true, ForeColor = Color.Firebrick };
    private readonly ListView _blocked = new() { View = View.Details, FullRowSelect = true, Width = 520, Height = 150 };

    public FocusGuardSettings Result { get; private set; }

    public SettingsForm(FocusGuardSettings current, IReadOnlyList<BlockRecord> recent)
    {
        Result = current;
        Text = "focus-guard settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        AutoScaleMode = AutoScaleMode.Dpi;
        Padding = new Padding(12);

        _mode.Items.AddRange(new object[] { "Only while I'm typing", "Always (any switch I didn't ask for)" });
        _blocked.Columns.Add("Time", 80);
        _blocked.Columns.Add("App", 130);
        _blocked.Columns.Add("Why", 300);
        foreach (var r in recent)
            _blocked.Items.Add(new ListViewItem(new[] { r.Time.ToString("HH:mm:ss"), r.ProcessName, r.Reason }) { Tag = r });

        var addToAllow = new Button { Text = "Always allow the selected app", AutoSize = true };
        addToAllow.Click += (_, _) =>
        {
            foreach (ListViewItem item in _blocked.SelectedItems)
                if (item.Tag is BlockRecord r && r.ProcessName.Length > 0) _allow.AppendText((_allow.TextLength > 0 ? Environment.NewLine : "") + r.ProcessName);
        };

        var table = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        void Row(string label, Control c)
        {
            table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 12, 3) });
            table.Controls.Add(c);
        }
        table.Controls.Add(_enabled); table.SetColumnSpan(_enabled, 2);
        Row("Block new windows", _mode);
        Row("I'm still typing for (seconds)", _grace);
        Row("A click or shortcut counts for (ms)", _intent);
        Row("An app I start may take (seconds)", _launch);
        table.Controls.Add(_flash); table.SetColumnSpan(_flash, 2);
        table.Controls.Add(_notify); table.SetColumnSpan(_notify, 2);
        Row("Always allow (one app per line)", _allow);
        var hk = new FlowLayoutPanel { AutoSize = true };
        hk.Controls.Add(_hotkey); hk.Controls.Add(_hotkeyError);
        Row("Pause/resume hotkey", hk);
        var recentLabel = new Label { Text = "Recently blocked", AutoSize = true, Margin = new Padding(3, 12, 3, 3) };
        table.Controls.Add(recentLabel); table.SetColumnSpan(recentLabel, 2);
        table.Controls.Add(_blocked); table.SetColumnSpan(_blocked, 2);
        table.Controls.Add(addToAllow); table.SetColumnSpan(addToAllow, 2);

        var save = new Button { Text = "Save", AutoSize = true, DialogResult = DialogResult.None };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) => TrySave();
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.Add(cancel); buttons.Controls.Add(save);
        table.Controls.Add(buttons); table.SetColumnSpan(buttons, 2);
        Controls.Add(table);
        AcceptButton = save;
        CancelButton = cancel;

        _enabled.Checked = current.Enabled;
        _mode.SelectedIndex = current.Mode == ProtectMode.Always ? 1 : 0;
        _grace.Value = (decimal)current.GraceSeconds;
        _intent.Value = current.IntentWindowMs;
        _launch.Value = current.LaunchGraceSeconds;
        _flash.Checked = current.FlashBlockedWindow;
        _notify.Checked = current.ShowNotifications;
        _allow.Text = string.Join(Environment.NewLine, current.AllowList);
        _hotkey.Text = current.PauseHotkey;
    }

    private void TrySave()
    {
        if (!HotkeyParser.TryParse(_hotkey.Text, out _, out var error)) { _hotkeyError.Text = error; return; }
        Result = new FocusGuardSettings
        {
            Enabled = _enabled.Checked,
            Mode = _mode.SelectedIndex == 1 ? ProtectMode.Always : ProtectMode.WhileTyping,
            GraceSeconds = (double)_grace.Value,
            IntentWindowMs = (int)_intent.Value,
            LaunchGraceSeconds = (int)_launch.Value,
            FlashBlockedWindow = _flash.Checked,
            ShowNotifications = _notify.Checked,
            AllowList = _allow.Lines.ToList(),
            PauseHotkey = _hotkey.Text,
        }.Normalized();
        DialogResult = DialogResult.OK;
        Close();
    }
}
