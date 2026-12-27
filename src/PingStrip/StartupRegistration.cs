using System.Windows.Forms;
using Microsoft.Win32;

namespace PingStrip;

internal static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "PingStrip";

    public static bool IsEnabled
    {
        get
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) != null;
        }
    }

    public static void SetEnabled(bool isEnabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (isEnabled)
            key.SetValue(ValueName, "\"" + Application.ExecutablePath + "\"");
        else
            key.DeleteValue(ValueName, false);
    }
}
