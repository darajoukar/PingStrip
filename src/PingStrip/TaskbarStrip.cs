using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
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
    // Time to move the mouse from the strip to the hover window.
    private const int PopupGraceMs = 500;
    private const int WmLButtonUp = 0x0202;
    private const int WmRButtonUp = 0x0205;

    private readonly Timer _timer = new() { Interval = CheckIntervalMs };
    private readonly HoverPopup _popup;
    private readonly Stopwatch _sinceHover = new();
    private readonly TaskbarButtons _buttons = new();
    private readonly Action _showMenu;
    private readonly Action<PingMonitor> _showHistory;

    private IReadOnlyList<PingMonitor> _monitors = new List<PingMonitor>();
    private AppSettings _settings = new();
    private StripImage? _image;
    private (int Version, bool IsLight, int Thickness, float Scale, Compactness Compactness, bool IsVertical) _drawn;
    private IReadOnlyList<int> _lengths = new int[0];
    private (int Thickness, float Scale, bool IsVertical) _measured;
    private Compactness _compactness;
    private bool _isPaused;
    private int _popupIndex;
    private bool _wasClicked;
    private int _version;
    private IntPtr _taskbar;

    public TaskbarStrip(Action showMenu, Action<PingMonitor> showHistory, MonitorActions actions)
    {
        _popup = new HoverPopup(actions);
        _showMenu = showMenu;
        _showHistory = showHistory;
        _timer.Tick += delegate { UpdateWindow(); };
    }

    public void Show(IReadOnlyList<PingMonitor> monitors, AppSettings settings, bool isPaused)
    {
        _monitors = monitors;
        _settings = settings;
        _isPaused = isPaused;
        _measured = default;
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
            HideAfterClick();
            _showMenu();
            return;
        }
        if (m.Msg == WmLButtonUp && _image != null)
        {
            long position = m.LParam.ToInt64();
            int index = FindCell(_image, new Point((short)position, (short)(position >> 16)));
            if (index >= 0)
            {
                HideAfterClick();
                _showHistory(_monitors[index]);
            }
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

        Rectangle barArea = ToRectangle(bar);
        if (barArea.Width <= 0 || barArea.Height <= 0)
            return;

        // Everything below works along the taskbar: from left to right, or from top to bottom.
        bool isVertical = barArea.Height > barArea.Width;
        Rectangle Along(Rectangle area) => isVertical ? StripLayout.Transpose(area) : area;
        Rectangle along = Along(barArea);
        int thickness = along.Height;

        Native.ShowWindow(Handle, Native.SwShowNoActivate);
        bool isLight = IsLightTaskbar();
        if (_measured != (thickness, scale, isVertical))
        {
            _lengths = StripRenderer.MeasureLengths(_monitors, _settings, thickness, scale, isVertical);
            _measured = (thickness, scale, isVertical);
        }
        _buttons.RefreshIfDue(taskbar);
        int gap = (int)(Gap * scale);
        int buttonsEnd = isVertical ? _buttons.End.Y : _buttons.End.X;
        int end = StripLayout.FindRightEdge(Along(ToRectangle(trayArea)).Left, FindNeighbours(taskbar).ConvertAll(Along), scale)
            - gap - (int)(_settings.Offset * scale);
        _compactness = StripLayout.Choose(_lengths, end - Math.Max(along.Left, buttonsEnd + gap), _compactness, scale);

        var wanted = (_version, isLight, thickness, scale, _compactness, isVertical);
        if (_image == null || wanted != _drawn)
        {
            _image?.Dispose();
            _image = StripRenderer.Render(_monitors, _settings, isLight, thickness, scale, _compactness, _isPaused, isVertical);
            if (Native.SetLayeredBitmap(Handle, _image.Bitmap))
                _drawn = wanted;
        }

        int length = isVertical ? _image.Bitmap.Height : _image.Bitmap.Width;
        Rectangle strip = Along(new Rectangle(Math.Max(along.Left, end - length), along.Top, length, thickness));
        Native.SetWindowPos(Handle, IntPtr.Zero, strip.Left - barArea.Left, strip.Top - barArea.Top, strip.Width, strip.Height, Native.SwpNoActivate);
        UpdatePopup(_image, strip.Location, isVertical, isLight);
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

    private void UpdatePopup(StripImage image, Point origin, bool isVertical, bool isLight)
    {
        Point cursor = Cursor.Position;
        int index = Native.WindowFromPoint(cursor) == Handle
            ? FindCell(image, new Point(cursor.X - origin.X, cursor.Y - origin.Y))
            : -1;
        if (index < 0)
        {
            _wasClicked = false;
            bool isOverPopup = _popup.Visible && _popup.Bounds.Contains(cursor);
            if (isOverPopup)
                _sinceHover.Restart();
            // The addresses may have changed while the window was open.
            if (!_popup.Visible || _sinceHover.ElapsedMilliseconds > PopupGraceMs || _popupIndex >= image.Cells.Count)
            {
                _popup.Hide();
                return;
            }
            index = _popupIndex;
        }
        else
        {
            if (_wasClicked)
                return;
            _popupIndex = index;
            _sinceHover.Restart();
        }

        Rectangle cell = image.Cells[index];
        cell.Offset(origin);
        _popup.ShowNear(cell, isVertical, _monitors[index], _settings, _isPaused, isLight, _version);
    }

    /// <summary>Keeps the hover window from covering what the click opened, until the mouse leaves the strip.</summary>
    private void HideAfterClick()
    {
        _wasClicked = true;
        _popup.Hide();
    }

    private static int FindCell(StripImage image, Point point)
    {
        for (int i = 0; i < image.Cells.Count; i++)
        {
            if (image.Cells[i].Contains(point))
                return i;
        }
        return -1;
    }

    private static Rectangle ToRectangle(Native.Rect area) => Rectangle.FromLTRB(area.Left, area.Top, area.Right, area.Bottom);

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
                neighbours.Add(ToRectangle(area));
        }
        return neighbours;
    }

    internal static bool IsLightTaskbar() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0) is 1;
}
