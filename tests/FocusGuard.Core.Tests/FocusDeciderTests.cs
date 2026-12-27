using FocusGuard.Core;
using Xunit;

public class FocusDeciderTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 12, 0, 0);
    // Made-up windows. Handles and ids are arbitrary.
    private static readonly WindowInfo Editor = new(100, 10, "notepad", "Notepad");
    private static readonly WindowInfo Updater = new(200, 20, "contoso-updater", "UpdaterWnd", ProcessStart: T(-3600));
    private static DateTime T(double seconds) => T0.AddSeconds(seconds);

    private static FocusDecider Typing(FocusGuardSettings? s = null)
    {
        var d = new FocusDecider(s ?? new FocusGuardSettings(), ownProcessId: 999);
        d.OnKey(T(-0.5), KeyKind.Typing);
        return d;
    }

    [Fact]
    public void Blocks_a_window_that_jumps_in_while_you_type()
    {
        var d = Typing();
        var r = d.OnForegroundChanged(T(0), Editor, Updater);
        Assert.Equal(Verdict.Block, r.Verdict);
        Assert.Equal(1, d.BlockedCount);
    }

    [Fact]
    public void Allows_when_you_are_not_typing_in_WhileTyping_mode()
    {
        var d = Typing();
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(10), Editor, Updater).Verdict);
    }

    [Fact]
    public void Always_mode_blocks_even_when_idle()
    {
        var d = new FocusDecider(new FocusGuardSettings { Mode = ProtectMode.Always });
        Assert.Equal(Verdict.Block, d.OnForegroundChanged(T(0), Editor, Updater).Verdict);
    }

    [Theory]
    [InlineData("click")]
    [InlineData("alt-tab")]
    [InlineData("enter")]
    public void Allows_switches_you_asked_for(string how)
    {
        var d = Typing();
        if (how == "click") d.OnMouseDown(T(-0.2));
        else if (how == "alt-tab") d.OnKey(T(-0.2), KeyClassifier.Classify(0x09, false, true, false));
        else d.OnKey(T(-0.2), KeyClassifier.Classify(0x0D, false, false, false));
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor, Updater).Verdict);
    }

    [Fact]
    public void Intent_runs_out_after_the_intent_window()
    {
        var d = Typing();
        d.OnMouseDown(T(-3));
        d.OnKey(T(-0.3), KeyKind.Typing);
        Assert.Equal(Verdict.Block, d.OnForegroundChanged(T(0), Editor, Updater).Verdict);
    }

    [Fact]
    public void Allows_an_app_you_launched_even_if_it_takes_a_while()
    {
        var d = Typing();
        d.OnMouseDown(T(-8));                 // you double-clicked an icon
        var slowApp = new WindowInfo(300, 30, "bigapp", "BigWnd", ProcessStart: T(-7));
        d.OnKey(T(-0.4), KeyKind.Typing);     // and kept typing while it loaded
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor, slowApp).Verdict);
        // An app that was already running before your click gets no such pass.
        Assert.Equal(Verdict.Block, d.OnForegroundChanged(T(0.1), Editor, Updater).Verdict);
    }

    [Fact]
    public void Launch_pass_expires()
    {
        var d = Typing(new FocusGuardSettings { LaunchGraceSeconds = 5 });
        d.OnMouseDown(T(-30));
        var app = new WindowInfo(300, 30, "bigapp", "BigWnd", ProcessStart: T(-29));
        d.OnKey(T(-0.4), KeyKind.Typing);
        Assert.Equal(Verdict.Block, d.OnForegroundChanged(T(0), Editor, app).Verdict);
    }

    [Fact]
    public void Allows_dialogs_and_windows_of_the_same_app()
    {
        var d = Typing();
        var sameApp = new WindowInfo(101, 10, "notepad", "Notepad");
        var ownedDialog = new WindowInfo(400, 40, "printhelper", "#32770", RootOwner: 100);
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor, sameApp).Verdict);
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor, ownedDialog).Verdict);
    }

    [Fact]
    public void Allows_the_allow_list_whatever_the_case_or_exe()
    {
        var d = Typing(new FocusGuardSettings { AllowList = { "Contoso-Updater.exe" } });
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor, Updater).Verdict);
    }

    [Fact]
    public void Never_blocks_Windows_itself_or_when_leaving_the_shell()
    {
        var d = Typing();
        var start = new WindowInfo(500, 50, "StartMenuExperienceHost", "Windows.UI.Core.CoreWindow");
        var taskSwitcher = new WindowInfo(501, 51, "explorer", "XamlExplorerHostIslandWindow");
        var desktop = new WindowInfo(502, 51, "explorer", "Progman");
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor, start).Verdict);
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor, taskSwitcher).Verdict);
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), desktop, Updater).Verdict);
    }

    [Fact]
    public void Allows_when_the_window_you_used_is_gone_or_minimized()
    {
        var d = Typing();
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor with { IsUsable = false }, Updater).Verdict);
    }

    [Fact]
    public void Pause_and_disable_turn_it_off()
    {
        var d = Typing();
        d.Paused = true;
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor, Updater).Verdict);
        var off = Typing(new FocusGuardSettings { Enabled = false });
        Assert.Equal(Verdict.Allow, off.OnForegroundChanged(T(0), Editor, Updater).Verdict);
    }

    [Fact]
    public void Own_settings_window_is_never_blocked()
    {
        var d = Typing();
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor, new WindowInfo(600, 999, "focus-guard", "WindowsForms10")).Verdict);
    }

    [Fact]
    public void Stops_fighting_an_app_that_keeps_forcing_itself_forward()
    {
        var d = Typing();
        for (var i = 0; i < FocusDecider.MaxFights; i++)
        {
            d.OnKey(T(i * 0.5 - 0.1), KeyKind.Typing);
            Assert.Equal(Verdict.Block, d.OnForegroundChanged(T(i * 0.5), Editor, Updater).Verdict);
        }
        d.OnKey(T(2.9), KeyKind.Typing);
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(3), Editor, Updater).Verdict);
        // Still giving up a little later...
        d.OnKey(T(10.9), KeyKind.Typing);
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(11), Editor, Updater).Verdict);
        // ...and back to blocking after the pause.
        d.OnKey(T(39.9), KeyKind.Typing);
        Assert.Equal(Verdict.Block, d.OnForegroundChanged(T(40), Editor, Updater).Verdict);
    }

    [Fact]
    public void Same_window_and_no_previous_are_allowed()
    {
        var d = Typing();
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor, Editor).Verdict);
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), null, Updater).Verdict);
        Assert.Equal(Verdict.Allow, d.OnForegroundChanged(T(0), Editor, null).Verdict);
    }

    [Fact]
    public void Block_log_keeps_the_newest()
    {
        var log = new BlockLog(capacity: 3);
        for (var i = 0; i < 5; i++) log.Add(new BlockRecord(T(i), "app" + i, "x"));
        Assert.Equal(new[] { "app4", "app3", "app2" }, log.Items.Select(r => r.ProcessName));
        Assert.Equal(2, log.CountSince(T(3)));
    }
}
