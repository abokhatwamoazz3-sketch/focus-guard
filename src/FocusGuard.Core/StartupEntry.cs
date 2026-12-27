namespace FocusGuard.Core;

/// <summary>The command stored under HKCU\Software\Microsoft\Windows\CurrentVersion\Run.</summary>
public static class StartupEntry
{
    public const string Argument = "--startup";

    public static string BuildCommand(string exePath) => "\"" + exePath + "\" " + Argument;

    /// <summary>True when a Run value points at this exe (any quoting, any arguments).</summary>
    public static bool PointsAt(string? command, string exePath)
    {
        if (string.IsNullOrWhiteSpace(command)) return false;
        var c = command.Trim();
        string path;
        if (c.StartsWith('"'))
        {
            var end = c.IndexOf('"', 1);
            path = end > 0 ? c[1..end] : c.Trim('"');
        }
        else
        {
            var space = c.IndexOf(' ');
            path = space > 0 ? c[..space] : c;
        }
        return string.Equals(Path.GetFullPath(path), Path.GetFullPath(exePath), StringComparison.OrdinalIgnoreCase);
    }
}
