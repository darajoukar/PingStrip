using System;
using System.Drawing;
using System.Windows.Forms;

namespace PingStrip;

/// <summary>State and last minute of one address, shown beside the strip while the mouse is over it.</summary>
internal sealed class HoverPopup : Form
{
    private const int Distance = 8;

    private static readonly Size BaseSize = new(350, 262);

    private readonly MonitorPanel _panel = new() { Dock = DockStyle.Fill };
    private PingMonitor? _monitor;
    private int _version;

    public HoverPopup()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        Controls.Add(_panel);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams parameters = base.CreateParams;
            parameters.ExStyle |= Native.WsExNoActivate | Native.WsExToolWindow | Native.WsExTopmost;
            return parameters;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.UseRoundCorners(Handle);
    }

    /// <param name="version">Changes when there is something new to draw.</param>
    public void ShowNear(Rectangle target, bool isVertical, PingMonitor monitor, AppSettings settings, bool isPaused, bool isLight, int version)
    {
        if (!Visible || _monitor != monitor || _version != version)
        {
            _panel.Show(monitor, settings, isPaused, isLight);
            _monitor = monitor;
            _version = version;
        }

        float scale = SettingsTheme.Scale(this);
        var size = new Size((int)(BaseSize.Width * scale), (int)(BaseSize.Height * scale));
        Bounds = new Rectangle(Place(target, size, Screen.FromRectangle(target).Bounds, isVertical, (int)(Distance * scale)), size);
        Visible = true;
    }

    /// <summary>Centers the window on the target, on the side where there is room.</summary>
    internal static Point Place(Rectangle target, Size size, Rectangle screen, bool isVertical, int distance)
    {
        if (isVertical)
        {
            int left = target.Left - distance - size.Width;
            return new Point(
                left >= screen.Left ? left : target.Right + distance,
                Clamp(target.Top + (target.Height - size.Height) / 2, screen.Top + distance, screen.Bottom - distance - size.Height));
        }

        int above = target.Top - distance - size.Height;
        return new Point(
            Clamp(target.Left + (target.Width - size.Width) / 2, screen.Left + distance, screen.Right - distance - size.Width),
            above >= screen.Top ? above : target.Bottom + distance);
    }

    private static int Clamp(int value, int minimum, int maximum) => Math.Max(minimum, Math.Min(maximum, value));
}
