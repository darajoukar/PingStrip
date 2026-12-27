using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PingStrip;

/// <summary>
/// A transparent child window of the primary taskbar. Windows 11 has no supported API for this, so a timer
/// re-checks everything Explorer may change: its restart, the tray size, the taskbar position, scaling and theme.
/// </summary>
internal sealed class TaskbarStrip : NativeWindow, IDisposable
{
    private const int CheckIntervalMs = 250;
    private const int Gap = 4;
    private const int WmRButtonUp = 0x0205;

    private readonly Timer _timer = new() { Interval = CheckIntervalMs };
    private readonly HoverPopup _popup = new();
    private readonly TaskbarButtons _buttons = new();
    private readonly Action _showMenu;

    private IReadOnlyList<PingMonitor> _monitors = new List<PingMonitor>();
    private AppSettings _settings = new();
    private StripImage? _image;
    private (int Version, bool IsLight, int Height, float Scale, Compactness Compactness) _drawn;
    private IReadOnlyList<int> _widths = new int[0];
    private float _widthsScale;
    private Compactness _compactness;
    private bool _isPaused;
    private int _version;
    private IntPtr _taskbar;

    public TaskbarStrip(Action showMenu)
    {
        _showMenu = showMenu;
        _timer.Tick += delegate { UpdateWindow(); };
    }

    public void Show(IReadOnlyList<PingMonitor> monitors, AppSettings settings, bool isPaused)
    {
        _monitors = monitors;
        _settings = settings;
        _isPaused = isPaused;
        _widthsScale = 0;
        Redraw();
        _timer.Start();
    }

    public void Redraw()
    {
        _version++;
        UpdateWindow();
    }

    public void Dispose()
    {
        _timer.Dispose();
        _popup.Dispose();
        _image?.Dispose();
        DestroyHandle();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmRButtonUp)
        {
            _popup.Hide();
            _showMenu();
            return;
        }
        base.WndProc(ref m);
    }

    private void UpdateWindow()
    {
        IntPtr taskbar = Native.FindWindow("Shell_TrayWnd", null);
        if (taskbar == IntPtr.Zero)
            return;
        if ((Handle == IntPtr.Zero || !Native.IsWindow(Handle) || taskbar != _taskbar) && !Attach(taskbar))
            return;

        float scale = Native.GetDpiForWindow(taskbar) / 96f;
        IntPtr tray = Native.FindWindowEx(taskbar, IntPtr.Zero, "TrayNotifyWnd", null);
        if (scale <= 0 || !Native.GetWindowRect(taskbar, out Native.Rect bar) || !Native.GetWindowRect(tray, out Native.Rect trayArea))
            return;

        int height = bar.Bottom - bar.Top;
        bool isHorizontal = height > 0 && bar.Right - bar.Left > height;
        Native.ShowWindow(Handle, isHorizontal ? Native.SwShowNoActivate : Native.SwHide);
        if (!isHorizontal)
        {
            _popup.Hide();
            return;
        }

        bool isLight = IsLightTaskbar();
        if (_widthsScale != scale)
        {
            _widths = StripRenderer.MeasureWidths(_monitors, _settings, scale);
            _widthsScale = scale;
        }
        _buttons.RefreshIfDue(taskbar);
        int gap = (int)(Gap * scale);
        int right = StripLayout.FindRightEdge(trayArea.Left, FindNeighbours(taskbar), scale) - gap - (int)(_settings.Offset * scale);
        _compactness = StripLayout.Choose(_widths, right - Math.Max(bar.Left, _buttons.Right + gap), _compactness, scale);

        var wanted = (_version, isLight, height, scale, _compactness);
        if (_image == null || wanted != _drawn)
        {
            _image?.Dispose();
            _image = StripRenderer.Render(_monitors, _settings, isLight, height, scale, _compactness, _isPaused);
            if (Native.SetLayeredBitmap(Handle, _image.Bitmap))
                _drawn = wanted;
        }

        int left = Math.Max(bar.Left, right - _image.Bitmap.Width);
        Native.SetWindowPos(Handle, IntPtr.Zero, left - bar.Left, 0, _image.Bitmap.Width, height, Native.SwpNoActivate);
        UpdatePopup(_image, left, bar, isLight);
    }

    private bool Attach(IntPtr taskbar)
    {
        if (Handle != IntPtr.Zero)
        {
            if (Native.IsWindow(Handle))
                DestroyHandle();
            else
                ReleaseHandle();
        }

        try
        {
            CreateHandle(new CreateParams
            {
                Caption = "PingStrip",
                Parent = taskbar,
                Style = Native.WsChild | Native.WsClipSiblings,
                ExStyle = Native.WsExLayered | Native.WsExNoActivate
            });
        }
        catch (Win32Exception)
        {
            // Explorer went away between lookup and creation; the next timer tick retries.
            return false;
        }
        _taskbar = taskbar;
        _drawn = default;
        return true;
    }

    private void UpdatePopup(StripImage image, int left, Native.Rect bar, bool isLight)
    {
        Point cursor = Cursor.Position;
        if (Native.WindowFromPoint(cursor) == Handle)
        {
            for (int i = 0; i < image.Cells.Count; i++)
            {
                Rectangle cell = image.Cells[i];
                cell.Offset(left, bar.Top);
                if (cell.Contains(cursor))
                {
                    _popup.ShowNear(cell, Strings.Describe(_monitors[i], _isPaused), isLight);
                    return;
                }
            }
        }
        _popup.Hide();
    }

    /// <summary>Windows of other taskbar tools, such as hardware monitors, and the widgets button.</summary>
    private List<Rectangle> FindNeighbours(IntPtr taskbar)
    {
        Native.GetWindowThreadProcessId(taskbar, out uint explorer);
        var neighbours = new List<Rectangle>();
        if (_buttons.Widgets is Rectangle widgets)
            neighbours.Add(widgets);

        IntPtr child = IntPtr.Zero;
        while ((child = Native.FindWindowEx(taskbar, child, null, null)) != IntPtr.Zero)
        {
            Native.GetWindowThreadProcessId(child, out uint process);
            if (process != explorer && child != Handle && Native.IsWindowVisible(child) && Native.GetWindowRect(child, out Native.Rect area))
                neighbours.Add(Rectangle.FromLTRB(area.Left, area.Top, area.Right, area.Bottom));
        }
        return neighbours;
    }

    internal static bool IsLightTaskbar() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0) is 1;
}
