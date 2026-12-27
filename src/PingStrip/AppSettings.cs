using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;

namespace PingStrip;

// The settings types are public because XmlSerializer cannot handle internal ones.
public enum UiLanguage
{
    Auto,
    English,
    Persian
}

public sealed class PingTarget
{
    public string Address { get; set; } = "";

    public string Label { get; set; } = "";
}

public sealed class AppSettings
{
    public const int MaxTargets = 10;
    public const int MaxLabelLength = 20;
    public const int MinIntervalMs = 500, MaxIntervalMs = 60000;
    public const int MinTimeoutMs = 500, MaxTimeoutMs = 10000;
    public const int MaxWarningMs = 10000;
    public const int MaxBarCount = 60;
    public const int MinFontSize = 9, MaxFontSize = 20;
    public const int MinBarOpacity = 5, MaxBarOpacity = 100;
    public const int MaxOffset = 3000;
    public const int MinOutageThreshold = 2, MaxOutageThreshold = 100;

    public UiLanguage Language { get; set; } = UiLanguage.Auto;

    public List<PingTarget> Targets { get; set; } = new();

    public int IntervalMs { get; set; } = 1000;

    public int TimeoutMs { get; set; } = 2000;

    /// <summary>Replies at or above this time use the warning color; 0 turns the warning off.</summary>
    public int WarningMs { get; set; } = 300;

    public int BarCount { get; set; } = 10;

    public int BarOpacityPercent { get; set; } = 20;

    public int FontSize { get; set; } = 15;

    /// <summary>Extra distance from the system tray, in pixels at 100% scaling.</summary>
    public int Offset { get; set; }

    /// <summary>Show a Windows notification when an address stops or starts replying again.</summary>
    public bool NotifyOutages { get; set; }

    /// <summary>Write every outage to outages.csv beside the settings.</summary>
    public bool LogOutages { get; set; } = true;

    /// <summary>Ask GitHub for a newer version when the program starts.</summary>
    public bool CheckForUpdates { get; set; }

    /// <summary>Failed pings in a row that count as an outage.</summary>
    public int OutageThreshold { get; set; } = 5;

    /// <summary>"#RRGGBB", or empty to follow the light or dark taskbar.</summary>
    public string SuccessColor { get; set; } = "";

    public string WarningColor { get; set; } = "";

    public string FailureColor { get; set; } = "";

    public static AppSettings CreateDefault()
    {
        var settings = new AppSettings();
        settings.Normalize();
        return settings;
    }

    /// <summary>Brings values from a hand-edited file back into the supported range.</summary>
    public void Normalize()
    {
        if (!Enum.IsDefined(typeof(UiLanguage), Language))
            Language = UiLanguage.Auto;

        Targets = (Targets ?? new List<PingTarget>())
            .Where(target => target != null && IsValidAddress(target.Address))
            .Take(MaxTargets)
            .Select(target => new PingTarget { Address = target.Address.Trim(), Label = NormalizeLabel(target.Label) })
            .ToList();
        if (Targets.Count == 0)
            Targets.Add(new PingTarget { Address = "8.8.8.8" });

        IntervalMs = Clamp(IntervalMs, MinIntervalMs, MaxIntervalMs);
        TimeoutMs = Clamp(TimeoutMs, MinTimeoutMs, MaxTimeoutMs);
        WarningMs = Clamp(WarningMs, 0, MaxWarningMs);
        BarCount = Clamp(BarCount, 0, MaxBarCount);
        BarOpacityPercent = Clamp(BarOpacityPercent, MinBarOpacity, MaxBarOpacity);
        FontSize = Clamp(FontSize, MinFontSize, MaxFontSize);
        Offset = Clamp(Offset, 0, MaxOffset);
        OutageThreshold = Clamp(OutageThreshold, MinOutageThreshold, MaxOutageThreshold);
        SuccessColor = NormalizeColor(SuccessColor);
        WarningColor = NormalizeColor(WarningColor);
        FailureColor = NormalizeColor(FailureColor);
    }

    public static bool IsValidAddress(string? address) =>
        !string.IsNullOrWhiteSpace(address) && Uri.CheckHostName(address!.Trim()) != UriHostNameType.Unknown;

    public static Color? ParseColor(string? text)
    {
        if (text == null || text.Length != 7 || text[0] != '#')
            return null;
        return int.TryParse(text.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int rgb)
            ? Color.FromArgb(255, Color.FromArgb(rgb))
            : null;
    }

    public static string FormatColor(Color color) =>
        string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);

    private static string NormalizeColor(string? text) =>
        ParseColor(text) is Color color ? FormatColor(color) : "";

    private static string NormalizeLabel(string? label)
    {
        string text = (label ?? "").Trim();
        return text.Length > MaxLabelLength ? text.Substring(0, MaxLabelLength) : text;
    }

    private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
}
