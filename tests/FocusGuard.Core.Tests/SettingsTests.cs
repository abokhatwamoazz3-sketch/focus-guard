using FocusGuard.Core;
using Xunit;

public class SettingsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "fg-tests-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void Missing_file_gives_defaults()
    {
        var s = JsonFile.Load<FocusGuardSettings>(Path.Combine(_dir, "settings.json"));
        Assert.True(s.Enabled);
        Assert.Equal(ProtectMode.WhileTyping, s.Mode);
        Assert.Equal(3, s.GraceSeconds);
    }

    [Fact]
    public void Saves_and_loads_the_same_values()
    {
        var path = Path.Combine(_dir, "settings.json");
        var s = new FocusGuardSettings { Mode = ProtectMode.Always, GraceSeconds = 5, AllowList = { "keepass" } };
        JsonFile.Save(path, s);
        var back = JsonFile.Load<FocusGuardSettings>(path);
        Assert.Equal(ProtectMode.Always, back.Mode);
        Assert.Equal(5, back.GraceSeconds);
        Assert.Equal(new[] { "keepass" }, back.AllowList);
        Assert.Contains("\"Always\"", File.ReadAllText(path));
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Broken_file_is_kept_aside_and_defaults_are_used()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "settings.json");
        File.WriteAllText(path, "{ not json");
        var s = JsonFile.Load<FocusGuardSettings>(path);
        Assert.True(s.Enabled);
        Assert.Equal("{ not json", File.ReadAllText(path + ".bad"));
    }

    [Fact]
    public void Normalized_clamps_and_cleans()
    {
        var s = new FocusGuardSettings
        {
            GraceSeconds = 999, IntentWindowMs = 1, LaunchGraceSeconds = -5,
            AllowList = { " KeePass.EXE", "keepass", "", "Code.exe" },
            PauseHotkey = "Ctrl+Nope",
        }.Normalized();
        Assert.Equal(30, s.GraceSeconds);
        Assert.Equal(300, s.IntentWindowMs);
        Assert.Equal(0, s.LaunchGraceSeconds);
        Assert.Equal(new[] { "keepass", "code" }, s.AllowList);
        Assert.Equal(FocusGuardSettings.DefaultPauseHotkey, s.PauseHotkey);
        Assert.Equal(3, new FocusGuardSettings { GraceSeconds = double.NaN }.Normalized().GraceSeconds);
    }

    [Fact]
    public void Startup_command_is_quoted_and_recognised()
    {
        var exe = Path.Combine(_dir, "My Apps", "focus-guard.exe");
        var cmd = StartupEntry.BuildCommand(exe);
        Assert.Equal("\"" + exe + "\" --startup", cmd);
        Assert.True(StartupEntry.PointsAt(cmd, exe));
        Assert.True(StartupEntry.PointsAt("\"" + exe.ToUpperInvariant() + "\"", exe));
        Assert.False(StartupEntry.PointsAt("\"" + Path.Combine(_dir, "other.exe") + "\" --startup", exe));
        Assert.False(StartupEntry.PointsAt("", exe));
    }
}
