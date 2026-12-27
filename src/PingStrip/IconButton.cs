using System;
using System.Drawing;
using System.Windows.Forms;

namespace PingStrip;

/// <summary>What the icon buttons of a <see cref="MonitorPanel"/> do.</summary>
internal sealed class MonitorActions
{
    public MonitorActions(Action showSettings, Action togglePause, Action openOutageLog)
    {
        ShowSettings = showSettings;
        TogglePause = togglePause;
        OpenOutageLog = openOutageLog;
    }

    public Action ShowSettings { get; }

    public Action TogglePause { get; }

    public Action OpenOutageLog { get; }
}

/// <summary>Flat button with a symbol of the Windows icon font.</summary>
internal sealed class IconButton : Button
{
    public const string SettingsIcon = "\uE713";
    public const string PauseIcon = "\uE769";
    public const string ResumeIcon = "\uE768";
    public const string HistoryIcon = "\uE81C";

    private const int IconSize = 16;

    private static readonly string IconFont = FindIconFont();

    private bool _isHovered;

    /// <param name="action">Runs on a click.</param>
    /// <param name="canFocus">False in a window that must not take the focus from the active program.</param>
    public IconButton(Action action, bool canFocus)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        SetStyle(ControlStyles.Selectable, canFocus);
        Cursor = Cursors.Hand;
        Click += delegate { action(); };
    }

    public string Icon { get; set; } = "";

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
        float scale = SettingsTheme.Scale(this);
        e.Graphics.Clear(Parent.BackColor);
        bool hasFocusMark = Focused && ShowFocusCues;
        if (_isHovered || hasFocusMark)
        {
            SettingsTheme.FillRounded(e.Graphics, new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), 5 * scale,
                Color.FromArgb(_isHovered ? 28 : 0, ForeColor), hasFocusMark ? ForeColor : null);
        }
        using var font = new Font(IconFont, IconSize * scale, GraphicsUnit.Pixel);
        TextRenderer.DrawText(e.Graphics, Icon, font, ClientRectangle, ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }

    private static string FindIconFont()
    {
        const string windows11 = "Segoe Fluent Icons";
        using var font = new Font(windows11, IconSize);
        return font.Name == windows11 ? windows11 : "Segoe MDL2 Assets";
    }
}
