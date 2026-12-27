using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PingStrip;

/// <summary>Colors and shapes that give the settings window its Windows 11 look.</summary>
internal static class SettingsTheme
{
    public static readonly Color Window = Color.FromArgb(243, 243, 243);
    public static readonly Color Card = Color.White;
    public static readonly Color Border = Color.FromArgb(225, 225, 225);
    public static readonly Color Text = Color.FromArgb(27, 27, 27);
    public static readonly Color SubtleText = Color.FromArgb(96, 96, 96);
    public static readonly Color Accent = Color.FromArgb(0, 95, 184);
    public static readonly Color Hover = Color.FromArgb(234, 234, 234);
    public static readonly Color Error = Color.FromArgb(180, 30, 20);

    public static void FillRounded(Graphics graphics, RectangleF area, float radius, Color fill, Color? border)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float diameter = radius * 2;
        using var path = new GraphicsPath();
        path.AddArc(area.Left, area.Top, diameter, diameter, 180, 90);
        path.AddArc(area.Right - diameter, area.Top, diameter, diameter, 270, 90);
        path.AddArc(area.Right - diameter, area.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(area.Left, area.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        using var brush = new SolidBrush(fill);
        graphics.FillPath(brush, path);
        if (border is Color borderColor)
        {
            using var pen = new Pen(borderColor);
            graphics.DrawPath(pen, path);
        }
    }

    public static float Scale(Control control) => control.DeviceDpi / 96f;
}

/// <summary>White rounded box; each child is a row, with a line between rows.</summary>
internal sealed class Card : TableLayoutPanel
{
    public Card()
    {
        AutoSize = true;
        ColumnCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Dock = DockStyle.Top;
        DoubleBuffered = true;
        Margin = new Padding(0, 0, 0, 10);
        Padding = new Padding(14, 5, 14, 5);
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        SettingsTheme.FillRounded(e.Graphics, new RectangleF(0, 0, Width - 1, Height - 1), 7 * SettingsTheme.Scale(this), SettingsTheme.Card, SettingsTheme.Border);
        using var pen = new Pen(SettingsTheme.Border);
        for (int i = 1; i < Controls.Count; i++)
            e.Graphics.DrawLine(pen, 1, Controls[i].Top - 1, Width - 2, Controls[i].Top - 1);
    }
}

internal sealed class RoundButton : Button
{
    private bool _isHovered;

    public RoundButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Size = new Size(104, 32);
        Cursor = Cursors.Hand;
    }

    public Color Fill { get; set; } = SettingsTheme.Card;

    /// <summary>Draws a cross instead of the text; ClearType tints such a small glyph.</summary>
    public bool IsCross { get; set; }

    protected override void OnMouseEnter(EventArgs e)
    {
        _isHovered = true;
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _isHovered = false;
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent.BackColor);
        Color fill = !Enabled ? SettingsTheme.Window
            : _isHovered ? ControlPaint.Dark(Fill, -0.42f)
            : Fill;
        if (Enabled && _isHovered && Fill == SettingsTheme.Card)
            fill = SettingsTheme.Hover;
        Color border = Focused && ShowFocusCues ? SettingsTheme.Accent : Fill == SettingsTheme.Card ? Color.FromArgb(200, 200, 200) : Fill;
        SettingsTheme.FillRounded(e.Graphics, new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), 5 * SettingsTheme.Scale(this), fill, border);
        Color text = !Enabled ? Color.Gray : Fill.GetBrightness() < 0.55f ? Color.White : SettingsTheme.Text;
        if (IsCross)
        {
            float arm = 4 * SettingsTheme.Scale(this);
            float x = (Width - 1) / 2f, y = (Height - 1) / 2f;
            using var pen = new Pen(text, 1.3f * SettingsTheme.Scale(this));
            e.Graphics.DrawLine(pen, x - arm, y - arm, x + arm, y + arm);
            e.Graphics.DrawLine(pen, x - arm, y + arm, x + arm, y - arm);
            return;
        }
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            | (RightToLeft == RightToLeft.Yes ? TextFormatFlags.RightToLeft : 0));
    }
}

/// <summary>A page selector. As a radio button it keeps arrow-key navigation and its screen reader role.</summary>
internal sealed class NavButton : RadioButton
{
    public NavButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        AutoSize = false;
        Size = new Size(140, 36);
        Margin = new Padding(0, 0, 0, 4);
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        float scale = SettingsTheme.Scale(this);
        bool isRtl = RightToLeft == RightToLeft.Yes;
        e.Graphics.Clear(Parent.BackColor);
        if (Checked)
        {
            SettingsTheme.FillRounded(e.Graphics, new RectangleF(0, 0, Width - 1, Height - 1), 5 * scale, SettingsTheme.Hover, Focused && ShowFocusCues ? SettingsTheme.Accent : null);
            float width = 3 * scale;
            SettingsTheme.FillRounded(e.Graphics, new RectangleF(isRtl ? Width - width - 1 : 0, Height * 0.28f, width, Height * 0.44f), width / 2, SettingsTheme.Accent, null);
        }
        int inset = (int)(14 * scale);
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(inset, 0, Width - 2 * inset, Height), SettingsTheme.Text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            | (isRtl ? TextFormatFlags.RightToLeft | TextFormatFlags.Right : TextFormatFlags.Left));
    }
}

internal sealed class ToggleSwitch : CheckBox
{
    public ToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        AutoSize = false;
        Size = new Size(44, 22);
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent.BackColor);
        Color outline = Checked || (Focused && ShowFocusCues) ? SettingsTheme.Accent : Color.FromArgb(130, 130, 130);
        var track = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
        SettingsTheme.FillRounded(e.Graphics, track, track.Height / 2, Checked ? SettingsTheme.Accent : SettingsTheme.Card, outline);
        float size = track.Height * 0.6f;
        float inset = (track.Height - size) / 2;
        using var brush = new SolidBrush(Checked ? Color.White : Color.FromArgb(95, 95, 95));
        e.Graphics.FillEllipse(brush, Checked ? track.Right - inset - size : track.Left + inset, track.Top + inset, size, size);
    }
}

/// <summary>Rounded border around a borderless input; it turns blue while the input has focus.</summary>
internal sealed class InputFrame : Panel
{
    private readonly Control _input;

    public InputFrame(Control input, int width)
    {
        _input = input;
        BackColor = SettingsTheme.Card;
        DoubleBuffered = true;
        Margin = Padding.Empty;
        ResizeRedraw = true;
        Size = new Size(width, 28);
        Controls.Add(input);
        input.Enter += delegate { Invalidate(); };
        input.Leave += delegate { Invalidate(); };
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int inset = (int)(7 * SettingsTheme.Scale(this));
        _input.SetBounds(inset, (Height - _input.Height) / 2, Width - 2 * inset, _input.Height);
    }

    protected override void OnPaint(PaintEventArgs e) =>
        SettingsTheme.FillRounded(e.Graphics, new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), 4 * SettingsTheme.Scale(this),
            SettingsTheme.Card, _input.ContainsFocus ? SettingsTheme.Accent : Color.FromArgb(200, 200, 200));
}

/// <summary>One address with its label and a remove button.</summary>
internal sealed class TargetRow : TableLayoutPanel
{
    public TargetRow(PingTarget target)
    {
        Address = CreateTextBox(target.Address, Strings.Address, "8.8.8.8 / example.com");
        Address.MaxLength = 253;
        Label = CreateTextBox(target.Label, Strings.Label, Strings.Label);
        Label.MaxLength = AppSettings.MaxLabelLength;
        Remove = new RoundButton
        {
            IsCross = true,
            AccessibleName = Strings.RemoveTarget,
            Size = new Size(28, 26),
            Anchor = AnchorStyles.None,
            Margin = Padding.Empty
        };

        BackColor = SettingsTheme.Card;
        ColumnCount = 3;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Dock = DockStyle.Fill;
        Height = 38;
        Margin = new Padding(0, 1, 0, 0);
        Controls.Add(CreateFrame(Address), 0, 0);
        Controls.Add(CreateFrame(Label), 1, 0);
        Controls.Add(Remove, 2, 0);
    }

    public TextBox Address { get; }

    public TextBox Label { get; }

    public RoundButton Remove { get; }

    public PingTarget Target => new() { Address = Address.Text.Trim(), Label = Label.Text.Trim() };

    private static InputFrame CreateFrame(TextBox box) => new(box, 100)
    {
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(0, 0, 8, 0)
    };

    private static TextBox CreateTextBox(string text, string name, string placeholder)
    {
        var box = new TextBox
        {
            Text = text,
            AccessibleName = name,
            BorderStyle = BorderStyle.None
        };
        box.HandleCreated += delegate { Native.SetPlaceholder(box.Handle, placeholder); };
        return box;
    }
}

/// <summary>Draws the strip with sample results, using the same renderer as the taskbar.</summary>
internal sealed class StripPreview : Control
{
    private static readonly int[] SamplePercentages = { 42, 125, 115, 60, 48, 40, 46, -1, 52, 44 };
    private const int SampleBaseMs = 300;

    private List<PingMonitor> _monitors = new();
    private AppSettings _settings = AppSettings.CreateDefault();

    public StripPreview()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        AccessibleName = Strings.Preview;
        AccessibleRole = AccessibleRole.Graphic;
    }

    public void Update(AppSettings settings)
    {
        _settings = settings;
        _monitors = new List<PingMonitor>();
        int baseMs = settings.WarningMs > 0 ? settings.WarningMs : SampleBaseMs;
        foreach (PingTarget target in settings.Targets)
        {
            var monitor = new PingMonitor(target);
            for (int i = 0; i < AppSettings.MaxBarCount; i++)
            {
                int percentage = SamplePercentages[(i + 3 * _monitors.Count) % SamplePercentages.Length];
                monitor.History.Add(percentage < 0
                    ? new PingSample(PingOutcome.Timeout)
                    : new PingSample(PingOutcome.Success, baseMs * percentage / 100));
            }
            _monitors.Add(monitor);
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        bool isLight = TaskbarStrip.IsLightTaskbar();
        float scale = SettingsTheme.Scale(this);
        e.Graphics.Clear(Parent.BackColor);
        SettingsTheme.FillRounded(e.Graphics, new RectangleF(0, 0, Width - 1, Height - 1), 7 * scale,
            isLight ? Color.FromArgb(226, 232, 241) : Color.FromArgb(32, 34, 40), SettingsTheme.Border);
        if (_monitors.Count == 0)
            return;

        using StripImage image = StripRenderer.Render(_monitors, _settings, isLight, Height, scale);
        // Too many addresses for the preview: show the first ones instead of cutting both ends.
        int margin = (int)(12 * scale);
        int x = Math.Max(margin, (Width - image.Bitmap.Width) / 2);
        e.Graphics.SetClip(new Rectangle(margin, 0, Width - 2 * margin, Height));
        e.Graphics.DrawImage(image.Bitmap, x, 0, image.Bitmap.Width, image.Bitmap.Height);
    }
}
