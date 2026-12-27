namespace FocusGuard.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // One copy per user session.
        using var mutex = new Mutex(true, @"Local\focus-guard-single-instance", out var first);
        if (!first)
        {
            MessageBox.Show("focus-guard is already running. Look for its shield in the tray.", "focus-guard");
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        TrayContext context;
        try { context = new TrayContext(); }
        catch (Exception) { return; } // the reason was already shown to the user
        Application.Run(context);
    }
}
