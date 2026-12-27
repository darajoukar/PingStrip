using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace PingStrip;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        string settingsPath = args.Length == 2 && args[0] == "--settings"
            ? Path.GetFullPath(args[1])
            : SettingsStore.DefaultPath;

        using var mutex = new Mutex(true, @"Local\PingStrip", out bool isFirst);
        if (!isFirst)
            return;

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());

        using var app = new StripApplication(settingsPath);
        app.Start();
        Application.Run();
    }
}
