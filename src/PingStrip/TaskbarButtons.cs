using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Automation;

namespace PingStrip;

/// <summary>
/// Finds where the taskbar buttons end. They have no windows of their own on Windows 11, so this asks UI
/// Automation, in the background because the answer comes from Explorer and may take a while.
/// </summary>
internal sealed class TaskbarButtons
{
    private const int RefreshIntervalMs = 2000;

    private readonly Stopwatch _sinceRead = new();
    private bool _isReading;

    /// <summary>Screen position where the last app button ends; empty until it is known.</summary>
    public Point End { get; private set; }

    /// <summary>The widgets (weather) button, which sits beside the tray on a left-aligned taskbar.</summary>
    public Rectangle? Widgets { get; private set; }

    public async void RefreshIfDue(IntPtr taskbar)
    {
        if (_isReading || (_sinceRead.IsRunning && _sinceRead.ElapsedMilliseconds < RefreshIntervalMs))
            return;

        _isReading = true;
        try
        {
            (End, Widgets) = await Task.Run(() => Read(taskbar));
        }
        catch (Exception exception) when (exception is ElementNotAvailableException or ArgumentException or COMException or InvalidOperationException or TimeoutException)
        {
            // Explorer is restarting or busy; the previous positions stay in use until the next read.
        }
        finally
        {
            _isReading = false;
            _sinceRead.Restart();
        }
    }

    private static (Point End, Rectangle? Widgets) Read(IntPtr taskbar)
    {
        // Outside the cache request, which returns elements that cannot be searched.
        AutomationElement root = AutomationElement.FromHandle(taskbar);
        var cache = new CacheRequest { AutomationElementMode = AutomationElementMode.None };
        cache.Add(AutomationElement.BoundingRectangleProperty);
        cache.Add(AutomationElement.ClassNameProperty);
        cache.Add(AutomationElement.AutomationIdProperty);
        using IDisposable activation = cache.Activate();

        Point end = Point.Empty;
        Rectangle? widgets = null;
        var isButton = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
        foreach (AutomationElement button in root.FindAll(TreeScope.Descendants, isButton))
        {
            System.Windows.Rect area = button.Cached.BoundingRectangle;
            string id = button.Cached.AutomationId;
            bool isAppButton = button.Cached.ClassName.StartsWith("Taskbar.", StringComparison.Ordinal)
                || id is "StartButton" or "SearchButton" or "TaskViewButton" or "OverflowButton";
            if (area.IsEmpty || area.Width <= 0)
                continue;
            if (id == "WidgetsButton")
                widgets = Rectangle.FromLTRB((int)area.Left, (int)area.Top, (int)area.Right, (int)area.Bottom);
            else if (isAppButton)
                end = new Point(Math.Max(end.X, (int)area.Right), Math.Max(end.Y, (int)area.Bottom));
        }
        return (end, widgets);
    }
}
