using System.Drawing;

namespace PingStrip;

/// <summary>The colors of the settings, or automatic ones for a light or dark background.</summary>
internal sealed class Palette
{
    private const int HaloAlpha = 150;

    private readonly int _warningMs;

    public Palette(AppSettings settings, bool isLight)
    {
        Success = AppSettings.ParseColor(settings.SuccessColor) ?? (isLight ? Color.FromArgb(0, 82, 30) : Color.FromArgb(120, 240, 155));
        Warning = AppSettings.ParseColor(settings.WarningColor) ?? (isLight ? Color.FromArgb(150, 70, 0) : Color.FromArgb(255, 190, 90));
        Failure = AppSettings.ParseColor(settings.FailureColor) ?? (isLight ? Color.FromArgb(160, 0, 12) : Color.FromArgb(255, 135, 135));
        _warningMs = settings.WarningMs;
        Neutral = isLight ? Color.FromArgb(40, 40, 40) : Color.White;
        Halo = Color.FromArgb(HaloAlpha, isLight ? Color.White : Color.Black);
    }

    public Color Success { get; }

    public Color Warning { get; }

    public Color Failure { get; }

    public Color Neutral { get; }

    public Color Halo { get; }

    public Color For(PingSample sample)
    {
        if (!sample.IsSuccess)
            return Failure;
        return _warningMs > 0 && sample.Milliseconds >= _warningMs ? Warning : Success;
    }
}
