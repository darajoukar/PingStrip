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
    public const long MinPeakMs = 100;
    private const int BarPitch = 4;
    private const int BarWidth = 3;
    private const int VerticalMargin = 3;
    private const int LabelGap = 4;
    private const int CellGap = 10;
    // On a vertical taskbar the cells are stacked, with the label above the chart.
    private const int StackGap = 5;
    private const int StackMargin = 3;
    private const float StackChartRatio = 1.9f;
    private const float StackNarrowRatio = 1.3f;
    private const float LabelFontRatio = 0.8f;
    private const string WidestText = "0000";

    /// <param name="monitors">What to draw.</param>
    /// <param name="settings">Look of the strip.</param>
    /// <param name="isLight">Whether the background is light.</param>
    /// <param name="thickness">Height of a horizontal taskbar or width of a vertical one.</param>
    /// <param name="scale">Display scaling.</param>
    /// <param name="compactness">What to leave out.</param>
    /// <param name="isPaused">Shows a pause sign instead of the results.</param>
    /// <param name="isVertical">Stacks the targets.</param>
    public static StripImage Render(IReadOnlyList<PingMonitor> monitors, AppSettings settings, bool isLight, int thickness, float scale,
        Compactness compactness = Compactness.Full, bool isPaused = false, bool isVertical = false)
    {
        using var layout = new Layout(monitors, settings, thickness, scale, compactness, isVertical);
        Rectangle last = layout.Cells[layout.Cells.Count - 1];
        var bitmap = new Bitmap(last.Right, last.Bottom);
        using Graphics graphics = Graphics.FromImage(bitmap);
        // Alpha 1 is invisible but, unlike alpha 0, still receives the mouse.
        graphics.Clear(Color.FromArgb(1, 0, 0, 0));
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        var palette = new Palette(settings, isLight);
        for (int i = 0; i < monitors.Count; i++)
        {
            Rectangle chart = layout.Charts[i];
            PingHistory history = monitors[i].History;
            if (layout.Labels[i] is Rectangle labelArea)
                DrawText(graphics, monitors[i].Target.Label, layout.LabelFont, palette.Neutral, null, labelArea, layout.Format, scale);

            int barCount = Math.Min(settings.BarCount, (int)(chart.Width / (BarPitch * scale)));
            DrawBars(graphics, history.Last(barCount), settings, palette, chart, scale);
            if (isPaused)
            {
                DrawPauseSign(graphics, palette, chart, settings.FontSize * scale);
                continue;
            }
            Color color = history.Latest is PingSample latest ? palette.For(latest) : palette.Neutral;
            DrawText(graphics, history.Latest?.Text ?? "...", layout.Font, color, palette.Halo, chart, layout.Format, scale);
        }
        return new StripImage(bitmap, layout.Cells);
    }

    /// <summary>Length of the strip along the taskbar for each <see cref="Compactness"/> value.</summary>
    public static IReadOnlyList<int> MeasureLengths(
        IReadOnlyList<PingMonitor> monitors, AppSettings settings, int thickness, float scale, bool isVertical) =>
        new[] { Compactness.Full, Compactness.NoLabels, Compactness.NarrowChart }.Select(level =>
        {
            using var layout = new Layout(monitors, settings, thickness, scale, level, isVertical);
            Rectangle last = layout.Cells[layout.Cells.Count - 1];
            return isVertical ? last.Bottom : last.Right;
        }).ToList();

    public static int GetBarHeight(PingSample sample, long peak, int maxHeight) =>
        sample.IsSuccess
            ? Math.Max(1, (int)Math.Round((double)sample.Milliseconds / peak * maxHeight))
            : maxHeight;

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

    /// <summary>Fonts, and where each target goes.</summary>
    private sealed class Layout : IDisposable
    {
        public Layout(IReadOnlyList<PingMonitor> monitors, AppSettings settings, int thickness, float scale, Compactness compactness, bool isVertical)
        {
            Font = new Font("Segoe UI", settings.FontSize * scale, FontStyle.Bold, GraphicsUnit.Pixel);
            LabelFont = new Font("Segoe UI", settings.FontSize * LabelFontRatio * scale, GraphicsUnit.Pixel);
            using var surface = new Bitmap(1, 1);
            using Graphics graphics = Graphics.FromImage(surface);
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            int textWidth = (int)Math.Ceiling(Measure(graphics, WidestText, Font) + 2 * scale);
            if (isVertical)
                Stack(monitors, settings, thickness, scale, compactness, textWidth);
            else
                LineUp(graphics, monitors, settings, thickness, scale, compactness, textWidth);
        }

        public Font Font { get; private set; }

        public Font LabelFont { get; }

        public StringFormat Format { get; } = new(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };

        public List<Rectangle> Cells { get; } = new();

        public List<Rectangle> Charts { get; } = new();

        public List<Rectangle?> Labels { get; } = new();

        public void Dispose()
        {
            Font.Dispose();
            LabelFont.Dispose();
            Format.Dispose();
        }

        private void LineUp(Graphics graphics, IReadOnlyList<PingMonitor> monitors, AppSettings settings, int height, float scale,
            Compactness compactness, int textWidth)
        {
            int chartWidth = compactness == Compactness.NarrowChart
                ? textWidth
                : Math.Max((int)Math.Ceiling(settings.BarCount * BarPitch * scale), textWidth);
            int x = 0;
            foreach (PingMonitor monitor in monitors)
            {
                int labelWidth = 0;
                Labels.Add(null);
                if (HasLabel(monitor, compactness))
                {
                    int gap = (int)(LabelGap * scale);
                    labelWidth = (int)Math.Ceiling(Measure(graphics, monitor.Target.Label, LabelFont) + LabelGap * scale);
                    Labels[Labels.Count - 1] = new Rectangle(x, 0, labelWidth - gap, height);
                }
                Cells.Add(new Rectangle(x, 0, labelWidth + chartWidth, height));
                Charts.Add(new Rectangle(x + labelWidth, 0, chartWidth, height));
                x += labelWidth + chartWidth + (int)(CellGap * scale);
            }
        }

        private void Stack(IReadOnlyList<PingMonitor> monitors, AppSettings settings, int width, float scale, Compactness compactness, int textWidth)
        {
            int margin = (int)(StackMargin * scale);
            int available = width - 2 * margin;
            if (textWidth > available)
            {
                Font smaller = new(Font.FontFamily, Font.Size * available / textWidth, FontStyle.Bold, GraphicsUnit.Pixel);
                Font.Dispose();
                Font = smaller;
                textWidth = available;
            }
            int chartWidth = Math.Min(available, Math.Max((int)Math.Ceiling(settings.BarCount * BarPitch * scale), textWidth));
            int chartHeight = (int)Math.Ceiling(Font.Size * (compactness == Compactness.NarrowChart ? StackNarrowRatio : StackChartRatio));
            int labelHeight = (int)Math.Ceiling(LabelFont.Size * 1.3f);
            int y = 0;
            foreach (PingMonitor monitor in monitors)
            {
                int top = y;
                Labels.Add(null);
                if (HasLabel(monitor, compactness))
                {
                    Labels[Labels.Count - 1] = new Rectangle(0, y, width, labelHeight);
                    y += labelHeight;
                }
                Charts.Add(new Rectangle((width - chartWidth) / 2, y, chartWidth, chartHeight));
                y += chartHeight;
                Cells.Add(new Rectangle(0, top, width, y - top));
                y += (int)(StackGap * scale);
            }
        }

        private float Measure(Graphics graphics, string text, Font font) =>
            graphics.MeasureString(text, font, PointF.Empty, Format).Width;

        private static bool HasLabel(PingMonitor monitor, Compactness compactness) =>
            compactness == Compactness.Full && monitor.Target.Label.Length > 0;
    }
}
