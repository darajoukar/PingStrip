using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace PingStrip;

/// <summary>State, chart and statistics of one address. Used by the hover window and by the one-hour window.</summary>
internal sealed class MonitorPanel : Control
{
    private const int Inset = 16;
    private const int BarPitch = 4;
    private const int ChartTop = 88;
    private const int BottomArea = 98;
    private const int BarAlpha = 190;
    private const int ValueTop = 50;
    private const int ButtonSize = 30;
    private const int ButtonGap = 2;

    private readonly IconButton _settingsButton;
    private readonly IconButton _pauseButton;
    private readonly IconButton _historyButton;
    // The buttons are also in a window that is never active, where a tooltip normally stays hidden.
    private readonly ToolTip _toolTip = new() { ShowAlways = true };

    private PingMonitor? _monitor;
    private AppSettings _settings = new();
    private bool _isPaused;
    private bool _isLight;

    public MonitorPanel(MonitorActions actions, bool canFocus)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        AccessibleRole = AccessibleRole.Grouping;
        _settingsButton = new IconButton(actions.ShowSettings, canFocus) { Icon = IconButton.SettingsIcon };
        _pauseButton = new IconButton(actions.TogglePause, canFocus);
        _historyButton = new IconButton(actions.OpenOutageLog, canFocus) { Icon = IconButton.HistoryIcon };
        Controls.AddRange(new Control[] { _pauseButton, _historyButton, _settingsButton });
    }

    /// <summary>The time the chart and the statistics cover.</summary>
    public TimeSpan Span { get; set; } = TimeSpan.FromMinutes(1);

    private Color TextColor => _isLight ? Color.FromArgb(27, 27, 27) : Color.FromArgb(240, 240, 240);

    private Color SubtleColor => _isLight ? Color.FromArgb(96, 96, 96) : Color.FromArgb(170, 170, 170);

    private Color LineColor => _isLight ? Color.FromArgb(222, 222, 222) : Color.FromArgb(66, 66, 66);

    public void Show(PingMonitor monitor, AppSettings settings, bool isPaused, bool isLight)
    {
        _monitor = monitor;
        _settings = settings;
        _isPaused = isPaused;
        _isLight = isLight;
        BackColor = isLight ? Color.FromArgb(249, 249, 249) : Color.FromArgb(38, 38, 38);
        AccessibleName = Strings.GetName(monitor.Target) + ", " + Strings.DescribeState(monitor.Outages, isPaused, DateTime.UtcNow);
        _pauseButton.Icon = isPaused ? IconButton.ResumeIcon : IconButton.PauseIcon;
        Describe(_pauseButton, isPaused ? Strings.Resume : Strings.Pause);
        Describe(_historyButton, Strings.OutageHistory);
        Describe(_settingsButton, Strings.SettingsTitle);
        Invalidate(true);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        float scale = SettingsTheme.Scale(this);
        int size = (int)(ButtonSize * scale), step = size + (int)(ButtonGap * scale), inset = (int)(Inset * scale);
        for (int i = 0; i < Controls.Count; i++)
        {
            // In reading order, ending at the far side.
            int fromEnd = Controls.Count - 1 - i;
            int left = Strings.IsPersian ? inset + fromEnd * step : Width - inset - size - fromEnd * step;
            Controls[i].SetBounds(left, (int)(ValueTop * scale), size, size);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _toolTip.Dispose();
        base.Dispose(disposing);
    }

    private void Describe(IconButton button, string text)
    {
        button.ForeColor = SubtleColor;
        if (button.Text == text)
            return;
        // Not drawn, but read by screen readers.
        button.Text = text;
        _toolTip.SetToolTip(button, text);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        if (_monitor == null)
            return;

        float scale = SettingsTheme.Scale(this);
        int S(float value) => (int)Math.Round(value * scale);
        var area = new Rectangle(S(Inset), 0, Width - 2 * S(Inset), Height);
        var palette = new Palette(_settings, _isLight);
        using var title = new Font("Segoe UI", 15 * scale, FontStyle.Bold, GraphicsUnit.Pixel);
        using var normal = new Font("Segoe UI", 12 * scale, GraphicsUnit.Pixel);
        using var small = new Font("Segoe UI", 11 * scale, GraphicsUnit.Pixel);
        using var large = new Font("Segoe UI", 25 * scale, FontStyle.Bold, GraphicsUnit.Pixel);

        DrawHeader(e.Graphics, area, palette, title, normal, large, S);
        var chart = Rectangle.FromLTRB(area.Left, S(ChartTop), area.Right, Height - S(BottomArea));
        DrawChart(e.Graphics, chart, palette, small, scale);
        DrawStatistics(e.Graphics, area, title, small, S);
        DrawText(e.Graphics, Strings.DescribeLastOutage(_monitor.Outages), normal, SubtleColor,
            new Rectangle(area.Left, Height - S(27), area.Width, S(18)), Place.Start);
    }

    private void DrawHeader(Graphics graphics, Rectangle area, Palette palette, Font title, Font normal, Font large, Func<float, int> s)
    {
        PingTarget target = _monitor!.Target;
        OutageTracker outages = _monitor.Outages;

        string state = Strings.DescribeState(outages, _isPaused, DateTime.UtcNow);
        Color stateColor = _isPaused || (outages.UpSinceUtc == null && outages.Current == null) ? SubtleColor
            : outages.Current != null ? palette.Failure : palette.Success;
        int pillWidth = TextRenderer.MeasureText(graphics, state, normal, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + s(18);
        var pill = new Rectangle(Strings.IsPersian ? area.Left : area.Right - pillWidth, s(13), pillWidth, s(22));
        SettingsTheme.FillRounded(graphics, pill, s(6), Blend(stateColor, 0.14f), null);
        DrawText(graphics, state, normal, stateColor, pill, Place.Center);

        int nameWidth = area.Width - pillWidth - s(8);
        int nameLeft = Strings.IsPersian ? area.Right - nameWidth : area.Left;
        bool hasLabel = target.Label.Length > 0;
        DrawText(graphics, hasLabel ? target.Label : target.Address, title, TextColor, new Rectangle(nameLeft, s(12), nameWidth, s(22)), Place.Start);
        if (hasLabel)
            DrawText(graphics, target.Address, normal, SubtleColor, new Rectangle(nameLeft, s(33), nameWidth, s(17)), Place.Start);

        PingSample? latest = _monitor.History.Latest;
        string value = latest?.Text ?? "...";
        int valueWidth = TextRenderer.MeasureText(graphics, value, large, Size.Empty, TextFormatFlags.NoPadding).Width;
        int top = s(ValueTop);
        int left = Strings.IsPersian ? area.Right - valueWidth : area.Left;
        DrawText(graphics, value, large, latest is PingSample sample ? palette.For(sample) : TextColor, new Rectangle(left, top, valueWidth, s(32)), Place.Center);
        string unit = latest is PingSample result ? Strings.DescribeResult(result) : "";
        int buttons = Controls.Count * s(ButtonSize + ButtonGap);
        int unitLeft = Strings.IsPersian ? area.Left + buttons : left + valueWidth + s(6);
        int unitRight = Strings.IsPersian ? left - s(6) : area.Right - buttons;
        DrawText(graphics, unit, normal, SubtleColor, Rectangle.FromLTRB(unitLeft, top + s(8), unitRight, top + s(28)), Place.Start);
    }

    private void DrawChart(Graphics graphics, Rectangle chart, Palette palette, Font font, float scale)
    {
        using var line = new Pen(LineColor);
        graphics.DrawLine(line, chart.Left, chart.Bottom, chart.Right, chart.Bottom);
        var axis = new Rectangle(chart.Left, chart.Bottom + (int)(3 * scale), chart.Width, (int)(16 * scale));
        // Time runs to the right in both languages, as on the strip.
        DrawText(graphics, Strings.FormatAgo(Span), font, SubtleColor, axis, Place.Left);
        DrawText(graphics, Strings.FormatAgo(TimeSpan.FromTicks(Span.Ticks / 2)), font, SubtleColor, axis, Place.Center);
        DrawText(graphics, _isPaused ? Strings.Paused : Strings.Now, font, SubtleColor, axis, Place.Right);

        int barCount = Math.Max(1, (int)(chart.Width / (BarPitch * scale)));
        IReadOnlyList<ChartBar> bars = ChartBar.Create(_monitor!.History.Recent(Span), Span, barCount, _settings);
        if (bars.Count == 0)
            return;

        long peak = Math.Max(StripRenderer.MinPeakMs, bars.Max(bar => bar.Sample.Milliseconds));
        SmoothingMode previous = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.None;
        foreach (ChartBar bar in bars)
        {
            float left = chart.Left + (float)bar.Start * chart.Width;
            float width = Math.Max(1, (float)(bar.End - bar.Start) * chart.Width - scale);
            int height = StripRenderer.GetBarHeight(bar.Sample, peak, chart.Height);
            using var brush = new SolidBrush(Color.FromArgb(BarAlpha, palette.For(bar.Sample)));
            graphics.FillRectangle(brush, left, chart.Bottom - height, width, height);
        }
        graphics.SmoothingMode = previous;

        if (_settings.WarningMs > 0 && _settings.WarningMs < peak)
        {
            float y = chart.Bottom - (float)_settings.WarningMs / peak * chart.Height;
            using var dashes = new Pen(palette.Warning) { DashStyle = DashStyle.Dash };
            graphics.DrawLine(dashes, chart.Left, y, chart.Right, y);
        }
    }

    private void DrawStatistics(Graphics graphics, Rectangle area, Font value, Font label, Func<float, int> s)
    {
        PingStatistics statistics = _monitor!.History.GetStatistics(Span);
        (string Label, string Value)[] items =
        {
            (Strings.Minimum, Format(statistics.Minimum)),
            (Strings.Average, Format(statistics.Average)),
            (Strings.Maximum, Format(statistics.Maximum)),
            (Strings.Jitter, Format(statistics.Jitter)),
            (Strings.Lost, statistics.Count == 0 ? "-" : statistics.LossPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%")
        };
        int top = Height - s(70);
        int width = area.Width / items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            int left = area.Left + width * (Strings.IsPersian ? items.Length - 1 - i : i);
            DrawText(graphics, items[i].Value, value, TextColor, new Rectangle(left, top, width, s(20)), Place.Center);
            DrawText(graphics, items[i].Label, label, SubtleColor, new Rectangle(left, top + s(20), width, s(16)), Place.Center);
        }
    }

    private static string Format(long? milliseconds) => milliseconds?.ToString(CultureInfo.InvariantCulture) ?? "-";

    private Color Blend(Color color, float share) => Color.FromArgb(
        (int)(BackColor.R + (color.R - BackColor.R) * share),
        (int)(BackColor.G + (color.G - BackColor.G) * share),
        (int)(BackColor.B + (color.B - BackColor.B) * share));

    /// <summary>Start is the side where reading starts.</summary>
    private enum Place
    {
        Start,
        Center,
        Left,
        Right
    }

    private static void DrawText(Graphics graphics, string text, Font font, Color color, Rectangle area, Place place)
    {
        TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
            | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        if (Strings.IsPersian)
            flags |= TextFormatFlags.RightToLeft;
        flags |= place switch
        {
            Place.Center => TextFormatFlags.HorizontalCenter,
            Place.Right => TextFormatFlags.Right,
            Place.Start when Strings.IsPersian => TextFormatFlags.Right,
            _ => TextFormatFlags.Left
        };
        TextRenderer.DrawText(graphics, text, font, area, color, flags);
    }
}

/// <summary>One bar of a time chart; Start and End are positions between 0 (oldest) and 1 (now).</summary>
internal readonly struct ChartBar
{
    private ChartBar(double start, double end, PingSample sample)
    {
        Start = start;
        End = end;
        Sample = sample;
    }

    public double Start { get; }

    public double End { get; }

    /// <summary>The worst result in the time of the bar.</summary>
    public PingSample Sample { get; }

    /// <summary>Puts samples on a time axis. Each bar lasts until the next one, except where pinging was stopped.</summary>
    public static IReadOnlyList<ChartBar> Create(IReadOnlyList<TimedSample> samples, TimeSpan span, int maxBars, AppSettings settings)
    {
        var bars = new List<ChartBar>();
        if (samples.Count == 0)
            return bars;

        // Fixed time slots, so that the grouping stays the same while the chart moves.
        long slot = span.Ticks / maxBars;
        long interval = TimeSpan.FromMilliseconds(settings.IntervalMs).Ticks;
        long longest = slot + Math.Max(interval, TimeSpan.FromMilliseconds(settings.TimeoutMs).Ticks) * 3 / 2;
        long to = samples[samples.Count - 1].SentUtc.Ticks + interval;
        long from = to - span.Ticks;

        for (int i = 0; i < samples.Count;)
        {
            long start = samples[i].SentUtc.Ticks;
            PingSample worst = samples[i].Sample;
            int next = i + 1;
            for (; next < samples.Count && samples[next].SentUtc.Ticks / slot == start / slot; next++)
            {
                PingSample sample = samples[next].Sample;
                if (worst.IsSuccess && (!sample.IsSuccess || sample.Milliseconds > worst.Milliseconds))
                    worst = sample;
            }

            long end = Math.Min(next < samples.Count ? samples[next].SentUtc.Ticks : to, start + longest);
            if (end > from)
                bars.Add(new ChartBar(Math.Max(0, (double)(start - from) / span.Ticks), (double)(end - from) / span.Ticks, worst));
            i = next;
        }
        return bars;
    }
}
