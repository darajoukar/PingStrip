using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace PingStrip;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        string? customPath = args.Length == 2 && args[0] == "--settings" ? Path.GetFullPath(args[1]) : null;
        // Read before an update renames the file.
        string programPath = Application.ExecutablePath;
        if (!Run(customPath ?? SettingsStore.DefaultPath, programPath))
            return;

        // Only now, because the new version would close itself while this one still counts as running.
        Process.Start(new ProcessStartInfo(programPath, customPath == null ? "" : "--settings \"" + customPath + "\"") { UseShellExecute = false })?.Dispose();
    }

    /// <summary>Returns true when an update was installed and the program has to start again.</summary>
    private static bool Run(string settingsPath, string programPath)
    {
        using var mutex = new Mutex(true, @"Local\PingStrip", out bool isFirst);
        if (!isFirst)
            return false;

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());

        using var app = new StripApplication(settingsPath, programPath);
        app.Start();
        Application.Run();
        return app.IsRestartNeeded;
    }
}
