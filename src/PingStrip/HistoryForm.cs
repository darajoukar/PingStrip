using System;
using System.Drawing;
using System.Windows.Forms;

namespace PingStrip;

/// <summary>The last hour of one address, opened by a click on the strip.</summary>
internal sealed class HistoryForm : Form
{
    private const int ButtonWidth = 150;
    private const int CopiedMessageMs = 2000;
    private static readonly int[] SpanMinutes = { 5, 15, 30, 60 };

    private readonly MonitorPanel _panel = new() { Dock = DockStyle.Fill };
    private readonly RoundButton _copy = new() { Text = Strings.CopyReport };
    private readonly RoundButton _openLog = new() { Text = Strings.OutageHistory };
    private readonly Timer _copied = new() { Interval = CopiedMessageMs };

    public HistoryForm(Action openLog)
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = SystemFonts.MessageBoxFont;
        BackColor = SettingsTheme.Window;
        RightToLeft = Strings.IsPersian ? RightToLeft.Yes : RightToLeft.No;
        StartPosition = FormStartPosition.CenterScreen;

        float scale = SettingsTheme.Scale(this);
        int S(int value) => (int)(value * scale);
        ClientSize = new Size(S(780), S(460));
        MinimumSize = new Size(S(460), S(360));
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = S(56), Padding = new Padding(S(12), S(10), S(12), 0) };
        foreach (RoundButton button in new[] { _copy, _openLog })
        {
            button.Size = new Size(S(ButtonWidth), S(34));
            footer.Controls.Add(button);
        }
        Controls.Add(_panel);
        Controls.Add(footer);

        _openLog.Click += delegate { openLog(); };
        _copy.Click += delegate { CopyReport(); };
        _copied.Tick += delegate
        {
            _copied.Stop();
            _copy.Text = Strings.CopyReport;
        };
    }

    public PingMonitor? Monitor { get; private set; }

    public void Show(PingMonitor monitor, AppSettings settings, bool isPaused)
    {
        Monitor = monitor;
        Text = Strings.GetName(monitor.Target) + " - PingStrip";
        _panel.Span = ChooseSpan(monitor.History.Age);
        _panel.Show(monitor, settings, isPaused, !SettingsTheme.IsDark);
    }

    /// <summary>A shorter time at first, because an hour with a few minutes of results looks empty.</summary>
    internal static TimeSpan ChooseSpan(TimeSpan age)
    {
        foreach (int minutes in SpanMinutes)
        {
            if (age.TotalMinutes <= minutes)
                return TimeSpan.FromMinutes(minutes);
        }
        return PingHistory.Span;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (SettingsTheme.IsDark)
            Native.UseDarkTitleBar(Handle);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _copied.Dispose();
        base.Dispose(disposing);
    }

    private void CopyReport()
    {
        try
        {
            Clipboard.SetText(Strings.CreateReport(Monitor!, DateTime.UtcNow));
            _copy.Text = Strings.Copied;
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // Another program is holding the clipboard.
            _copy.Text = Strings.CopyFailed;
        }
        _copied.Stop();
        _copied.Start();
    }
}
