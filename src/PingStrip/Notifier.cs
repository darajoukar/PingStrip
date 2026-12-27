using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace PingStrip;

/// <summary>Shows Windows notifications. These need a tray icon, which is only there while a notification is.</summary>
internal sealed class Notifier : IDisposable
{
    // Addresses usually fail together; waiting a moment puts them in one notification.
    private const int CollectMs = 1500;
    private const int VisibleMs = 10000;
    private const int MaxTextLength = 255;

    private readonly NotifyIcon _icon = new() { Text = "PingStrip" };
    private readonly Timer _collect = new() { Interval = CollectMs };
    private readonly Timer _hide = new() { Interval = VisibleMs };
    private readonly List<string> _lines = new();
    private bool _hasFailure;

    public Notifier()
    {
        _icon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        _collect.Tick += delegate { Show(); };
        _hide.Tick += delegate
        {
            _hide.Stop();
            _icon.Visible = false;
        };
    }

    public void Add(string line, bool isFailure)
    {
        _lines.Add(line);
        _hasFailure |= isFailure;
        _collect.Start();
    }

    public void Dispose()
    {
        _collect.Dispose();
        _hide.Dispose();
        _icon.Visible = false;
        _icon.Dispose();
    }

    private void Show()
    {
        _collect.Stop();
        string text = string.Join(Environment.NewLine, _lines);
        if (text.Length > MaxTextLength)
            text = text.Substring(0, MaxTextLength - 3) + "...";

        _icon.Visible = true;
        _icon.ShowBalloonTip(VisibleMs, "PingStrip", text, _hasFailure ? ToolTipIcon.Warning : ToolTipIcon.Info);
        _lines.Clear();
        _hasFailure = false;
        _hide.Stop();
        _hide.Start();
    }
}
