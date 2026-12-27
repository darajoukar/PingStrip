using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace PingStrip;

internal static class Native
{
    public const int WsChild = 0x40000000;
    public const int WsClipSiblings = 0x04000000;
    public const int WsExTopmost = 0x00000008;
    public const int WsExToolWindow = 0x00000080;
    public const int WsExLayered = 0x00080000;
    public const int WsExNoActivate = 0x08000000;
    public const uint SwpNoActivate = 0x0010;
    public const int SwHide = 0;
    public const int SwShowNoActivate = 8;
    private const int UlwAlpha = 2;
    private const int EmSetCueBanner = 0x1501;
    private const int DwmUseImmersiveDarkMode = 20;
    private const int DwmWindowCornerPreference = 33;
    private const int DwmCornerRound = 2;

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct BlendFunction
    {
        public byte Operation, Flags, ConstantAlpha, AlphaFormat;
    }

    public static bool SetLayeredBitmap(IntPtr window, Bitmap bitmap)
    {
        IntPtr memory = CreateCompatibleDC(IntPtr.Zero);
        IntPtr handle = bitmap.GetHbitmap(Color.FromArgb(0));
        IntPtr previous = SelectObject(memory, handle);
        try
        {
            Size size = bitmap.Size;
            Point source = Point.Empty;
            var blend = new BlendFunction { ConstantAlpha = 255, AlphaFormat = 1 };
            return UpdateLayeredWindow(window, IntPtr.Zero, IntPtr.Zero, ref size, memory, ref source, 0, ref blend, UlwAlpha);
        }
        finally
        {
            SelectObject(memory, previous);
            DeleteObject(handle);
            DeleteDC(memory);
        }
    }

    public static void SetPlaceholder(IntPtr textBox, string text) =>
        SendMessage(textBox, EmSetCueBanner, IntPtr.Zero, text);

    public static void UseDarkTitleBar(IntPtr window)
    {
        int enabled = 1;
        DwmSetWindowAttribute(window, DwmUseImmersiveDarkMode, ref enabled, sizeof(int));
    }

    /// <summary>Also adds the thin border and shadow of Windows 11; older versions ignore it.</summary>
    public static void UseRoundCorners(IntPtr window)
    {
        int preference = DwmCornerRound;
        DwmSetWindowAttribute(window, DwmWindowCornerPreference, ref preference, sizeof(int));
    }

    public static void UseDarkScrollBars(IntPtr window) => SetWindowTheme(window, "DarkMode_Explorer", null);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr window, string? application, string? idList);

    [DllImport("user32.dll")]
    public static extern uint GetDpiForSystem();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, string lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindow(string className, string? title);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string? className, string? title);

    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr window);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    public static extern IntPtr WindowFromPoint(Point point);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr window, out Rect rect);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

    [DllImport("user32.dll")]
    public static extern uint GetDpiForWindow(IntPtr window);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, IntPtr position, ref Size size, IntPtr source, ref Point sourcePoint, int colorKey, ref BlendFunction blend, int flags);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr item);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr item);
}
