using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;

namespace PingStrip;

internal sealed class StripImage : IDisposable
{
    public StripImage(Bitmap bitmap, IReadOnlyList<Rectangle> cells)
    {
        Bitmap = bitmap;
        Cells = cells;
    }

    public Bitmap Bitmap { get; }

    /// <summary>The area of each target, in the order the targets were given.</summary>
    public IReadOnlyList<Rectangle> Cells { get; }

    public void Dispose() => Bitmap.Dispose();
}

/// <summary>Draws the whole strip: for each target an optional label, the bar chart and the latest result on top.</summary>
internal static class StripRenderer
{
    // Keeps a few milliseconds of jitter on a fast link from filling the whole height.
    private const long MinPeakMs = 100;
    private const int BarPitch = 4;
    private const int BarWidth = 3;
    private const int VerticalMargin = 3;
    private const int LabelGap = 4;
    private const int CellGap = 10;
    private const float LabelFontRatio = 0.8f;
    private const int HaloAlpha = 150;
    private const string WidestText = "0000";

    public static StripImage Render(IReadOnlyList<PingMonitor> monitors, AppSettings settings, bool isLight, int height, float scale,
        Compactness compactness = Compactness.Full, bool isPaused = false)
    {
        using Font font = CreateFont(settings, scale);
        using Font labelFont = CreateLabelFont(settings, scale);
        using StringFormat format = CreateFormat();
        List<Rectangle> cells = Measure(monitors, settings, height, scale, compactness, font, labelFont, format, out int chartWidth);
        var bitmap = new Bitmap(cells[cells.Count - 1].Right, height);
        using Graphics graphics = Graphics.FromImage(bitmap);
        // Alpha 1 is invisible but, unlike alpha 0, still receives the mouse.
        graphics.Clear(Color.FromArgb(1, 0, 0, 0));
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        var palette = new Palette(settings, isLight);
        for (int i = 0; i < monitors.Count; i++)
        {
            Rectangle cell = cells[i];
            var chart = new Rectangle(cell.Right - chartWidth, 0, chartWidth, height);
            PingHistory history = monitors[i].History;

            if (HasLabel(monitors[i], compactness))
            {
                var labelArea = Rectangle.FromLTRB(cell.Left, 0, chart.Left - (int)(LabelGap * scale), height);
                DrawText(graphics, monitors[i].Target.Label, labelFont, palette.Neutral, null, labelArea, format, scale);
            }

            int barCount = Math.Min(settings.BarCount, (int)(chartWidth / (BarPitch * scale)));
            DrawBars(graphics, history.Last(barCount), settings, palette, chart, scale);
            if (isPaused)
            {
                DrawPauseSign(graphics, palette, chart, settings.FontSize * scale);
                continue;
            }
            Color color = history.Latest is PingSample latest ? palette.For(latest) : palette.Neutral;
            DrawText(graphics, history.Latest?.Text ?? "...", font, color, palette.Halo, chart, format, scale);
        }
        return new StripImage(bitmap, cells);
    }

    /// <summary>Width of the strip for each <see cref="Compactness"/> value.</summary>
    public static IReadOnlyList<int> MeasureWidths(IReadOnlyList<PingMonitor> monitors, AppSettings settings, float scale)
    {
        using Font font = CreateFont(settings, scale);
        using Font labelFont = CreateLabelFont(settings, scale);
        using StringFormat format = CreateFormat();
        return new[] { Compactness.Full, Compactness.NoLabels, Compactness.NarrowChart }
            .Select(level => Measure(monitors, settings, 1, scale, level, font, labelFont, format, out _).Last().Right)
            .ToList();
    }

    public static int GetBarHeight(PingSample sample, long peak, int maxHeight) =>
        sample.IsSuccess
            ? Math.Max(1, (int)Math.Round((double)sample.Milliseconds / peak * maxHeight))
            : maxHeight;

    private static Font CreateFont(AppSettings settings, float scale) =>
        new("Segoe UI", settings.FontSize * scale, FontStyle.Bold, GraphicsUnit.Pixel);

    private static Font CreateLabelFont(AppSettings settings, float scale) =>
        new("Segoe UI", settings.FontSize * LabelFontRatio * scale, GraphicsUnit.Pixel);

    private static StringFormat CreateFormat() => new(StringFormat.GenericTypographic)
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap
    };

    private static bool HasLabel(PingMonitor monitor, Compactness compactness) =>
        compactness == Compactness.Full && monitor.Target.Label.Length > 0;

    private static List<Rectangle> Measure(
        IReadOnlyList<PingMonitor> monitors, AppSettings settings, int height, float scale, Compactness compactness,
        Font font, Font labelFont, StringFormat format, out int chartWidth)
    {
        using var surface = new Bitmap(1, 1);
        using Graphics graphics = Graphics.FromImage(surface);
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        int textWidth = (int)Math.Ceiling(graphics.MeasureString(WidestText, font, PointF.Empty, format).Width + 2 * scale);
        chartWidth = compactness == Compactness.NarrowChart
            ? textWidth
            : Math.Max((int)Math.Ceiling(settings.BarCount * BarPitch * scale), textWidth);

        var cells = new List<Rectangle>();
        int x = 0;
        foreach (PingMonitor monitor in monitors)
        {
            int width = chartWidth;
            if (HasLabel(monitor, compactness))
                width += (int)Math.Ceiling(graphics.MeasureString(monitor.Target.Label, labelFont, PointF.Empty, format).Width + LabelGap * scale);
            cells.Add(new Rectangle(x, 0, width, height));
            x += width + (int)(CellGap * scale);
        }
        return cells;
    }

    private static void DrawBars(
        Graphics graphics, IReadOnlyList<PingSample> samples, AppSettings settings, Palette palette, Rectangle chart, float scale)
    {
        if (samples.Count == 0)
            return;

        long peak = Math.Max(MinPeakMs, samples.Max(sample => sample.Milliseconds));
        int margin = (int)(VerticalMargin * scale);
        int alpha = 255 * settings.BarOpacityPercent / 100;
        for (int i = 0; i < samples.Count; i++)
        {
            int height = GetBarHeight(samples[i], peak, chart.Height - 2 * margin);
            int x = chart.Right - (int)((samples.Count - i) * BarPitch * scale);
            using var brush = new SolidBrush(Color.FromArgb(alpha, palette.For(samples[i])));
            graphics.FillRectangle(brush, x, chart.Bottom - margin - height, (int)(BarWidth * scale), height);
        }
    }

    private static void DrawPauseSign(Graphics graphics, Palette palette, Rectangle chart, float size)
    {
        float barWidth = size * 0.22f;
        float height = size * 0.75f;
        float x = chart.Left + chart.Width / 2f;
        float y = chart.Top + (chart.Height - height) / 2;
        using var brush = new SolidBrush(palette.Neutral);
        graphics.FillRectangle(brush, x - 1.4f * barWidth, y, barWidth, height);
        graphics.FillRectangle(brush, x + 0.4f * barWidth, y, barWidth, height);
    }

    private static void DrawText(
        Graphics graphics, string text, Font font, Color color, Color? halo, RectangleF area, StringFormat format, float scale)
    {
        if (halo is Color haloColor)
        {
            using var haloBrush = new SolidBrush(haloColor);
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx != 0 || dy != 0)
                        graphics.DrawString(text, font, haloBrush, new RectangleF(area.X + dx * scale, area.Y + dy * scale, area.Width, area.Height), format);
                }
            }
        }

        using var brush = new SolidBrush(color);
        graphics.DrawString(text, font, brush, area, format);
    }

    private sealed class Palette
    {
        private readonly Color _success;
        private readonly Color _warning;
        private readonly Color _failure;
        private readonly int _warningMs;

        public Palette(AppSettings settings, bool isLight)
        {
            _success = AppSettings.ParseColor(settings.SuccessColor) ?? (isLight ? Color.FromArgb(0, 82, 30) : Color.FromArgb(120, 240, 155));
            _warning = AppSettings.ParseColor(settings.WarningColor) ?? (isLight ? Color.FromArgb(150, 70, 0) : Color.FromArgb(255, 190, 90));
            _failure = AppSettings.ParseColor(settings.FailureColor) ?? (isLight ? Color.FromArgb(160, 0, 12) : Color.FromArgb(255, 135, 135));
            _warningMs = settings.WarningMs;
            Neutral = isLight ? Color.FromArgb(40, 40, 40) : Color.White;
            Halo = Color.FromArgb(HaloAlpha, isLight ? Color.White : Color.Black);
        }

        public Color Neutral { get; }

        public Color Halo { get; }

        public Color For(PingSample sample)
        {
            if (!sample.IsSuccess)
                return _failure;
            return _warningMs > 0 && sample.Milliseconds >= _warningMs ? _warning : _success;
        }
    }
}
