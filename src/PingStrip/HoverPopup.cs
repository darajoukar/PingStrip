using System;
using System.Drawing;
using System.Windows.Forms;

namespace PingStrip;

/// <summary>Statistics shown above the strip. The WinForms ToolTip only appears over the active window, which the taskbar never is.</summary>
internal sealed class HoverPopup : Form
{
    private const int Distance = 8;

    private readonly Label _label = new() { AutoSize = true, Padding = new Padding(8, 6, 8, 6) };

    public HoverPopup()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Font = SystemFonts.MessageBoxFont;
        Controls.Add(_label);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams parameters = base.CreateParams;
            parameters.ExStyle |= Native.WsExNoActivate | Native.WsExToolWindow | Native.WsExTopmost;
            return parameters;
        }
    }

    public void ShowNear(Rectangle target, string text, bool isLight)
    {
        BackColor = isLight ? Color.FromArgb(249, 249, 249) : Color.FromArgb(44, 44, 44);
        ForeColor = isLight ? Color.FromArgb(30, 30, 30) : Color.White;
        _label.RightToLeft = Strings.IsPersian ? RightToLeft.Yes : RightToLeft.No;
        _label.Text = text;

        Size size = _label.PreferredSize;
        Rectangle screen = Screen.FromRectangle(target).Bounds;
        int x = Math.Max(screen.Left, Math.Min(screen.Right - size.Width, target.Left + (target.Width - size.Width) / 2));
        int above = target.Top - Distance - size.Height;
        Location = new Point(x, above >= screen.Top ? above : target.Bottom + Distance);
        Visible = true;
    }
}
