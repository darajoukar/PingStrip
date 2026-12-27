using System;
using System.Globalization;

namespace PingStrip;

/// <summary>Every text the user sees, in English and Persian.</summary>
internal static class Strings
{
    public static bool IsPersian { get; private set; }

    public static string SettingsMenu => Pick("Settings...", "تنظیمات...");
    public static string Pause => Pick("Pause pinging", "توقف پینگ");
    public static string Resume => Pick("Resume pinging", "ادامهٔ پینگ");
    public static string Exit => Pick("Exit", "خروج");
    public static string SettingsTitle => Pick("PingStrip settings", "تنظیمات PingStrip");
    public static string Preview => Pick("Preview", "پیش‌نمایش");
    public static string TargetsPage => Pick("Addresses", "آدرس‌ها");
    public static string AppearancePage => Pick("Appearance", "ظاهر");
    public static string GeneralPage => Pick("General", "عمومی");
    public static string Address => Pick("IP address or host name", "آی‌پی یا نام دامنه");
    public static string Label => Pick("Label (optional)", "برچسب (اختیاری)");
    public static string AddTarget => Pick("+  Add address", "+  افزودن آدرس");
    public static string RemoveTarget => Pick("Remove address", "حذف آدرس");
    public static string Interval => Pick("Ping every (ms)", "فاصلهٔ پینگ (میلی‌ثانیه)");
    public static string Timeout => Pick("Timeout (ms)", "تایم‌اوت (میلی‌ثانیه)");
    public static string Warning => Pick("Slow reply warning (ms)", "هشدار کندی (میلی‌ثانیه)");
    public static string WarningHint => Pick("From this time on the warning color is used; 0 = off", "از این زمان به بالا رنگ هشدار می‌گیرد؛ صفر یعنی خاموش");
    public static string BarCount => Pick("Bars in the chart", "تعداد میله‌های نمودار");
    public static string BarCountHint => Pick("0 hides the chart", "صفر یعنی بدون نمودار");
    public static string BarOpacity => Pick("Bar opacity (%)", "پررنگی میله‌ها (درصد)");
    public static string FontSize => Pick("Font size", "اندازهٔ فونت");
    public static string Offset => Pick("Distance from the tray (px)", "فاصله از کنار ساعت (پیکسل)");
    public static string OffsetHint => Pick("Moves the strip to the left", "نوار را به چپ می‌برد");
    public static string NotifyOutages => Pick("Outage notifications", "اعلان قطع و وصل");
    public static string NotifyOutagesHint => Pick("When an address stops or starts replying", "وقتی آدرسی قطع یا دوباره وصل شود");
    public static string OutageThreshold => Pick("Failed pings before notifying", "تعداد پینگ ناموفق تا اعلان");
    public static string Language => Pick("Language", "زبان");
    public static string SuccessColor => Pick("Reply", "پاسخ موفق");
    public static string WarningColor => Pick("Slow reply", "پاسخ کند");
    public static string FailureColor => Pick("Failure", "قطعی");
    public static string Automatic => Pick("Automatic", "خودکار");
    public static string AutomaticColors => Pick("Automatic colors", "رنگ‌های خودکار");
    public static string AutomaticColorsHint => Pick("Follow the light or dark taskbar", "هماهنگ با تسک‌بار روشن یا تیره");
    public static string ResetColors => Pick("Reset colors", "بازنشانی رنگ‌ها");
    public static string RunAtSignIn => Pick("Start with Windows", "اجرا هنگام ورود به ویندوز");
    public static string Save => Pick("Save", "ذخیره");
    public static string Cancel => Pick("Cancel", "انصراف");
    public static string InvalidAddress => Pick("This IP address or host name is not valid.", "این آی‌پی یا نام دامنه معتبر نیست.");
    public static string NoTargets => Pick("Add at least one address.", "حداقل یک آدرس وارد کنید.");
    public static string SaveFailed => Pick("The settings could not be saved.", "تنظیمات ذخیره نشد.");

    public static void Use(UiLanguage language) =>
        IsPersian = language == UiLanguage.Persian
            || (language == UiLanguage.Auto && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa");

    public static string Describe(PingMonitor monitor, bool isPaused)
    {
        PingTarget target = monitor.Target;
        string title = target.Label.Length > 0 ? target.Label + " - " + target.Address : target.Address;
        if (isPaused)
            title += Environment.NewLine + Pick("Paused", "متوقف شده");
        PingStatistics statistics = monitor.History.GetStatistics();
        if (statistics.Count == 0)
            return title;

        string loss = statistics.LossPercent.ToString("0.#", CultureInfo.InvariantCulture);
        return string.Join(Environment.NewLine,
            title,
            Pick($"Last {statistics.Count} pings", $"{statistics.Count} پینگ آخر"),
            Pick("Minimum: ", "کمترین: ") + Milliseconds(statistics.Minimum),
            Pick("Average: ", "میانگین: ") + Milliseconds(statistics.Average),
            Pick("Maximum: ", "بیشترین: ") + Milliseconds(statistics.Maximum),
            Pick("Lost: ", "ازدست‌رفته: ") + loss + Pick("%", " درصد"));
    }

    public static string DescribeOutage(PingTarget target, OutageChange change)
    {
        string name = target.Label.Length > 0 ? target.Label + " (" + target.Address + ")" : target.Address;
        return change.IsStart
            ? Pick($"{name} is not replying", $"آدرس {name} پاسخ نمی‌دهد")
            : Pick($"{name} is back after {FormatDuration(change.Duration)}", $"آدرس {name} بعد از {FormatDuration(change.Duration)} وصل شد");
    }

    public static string FormatDuration(TimeSpan duration)
    {
        if (duration.TotalMinutes < 1)
            return (int)duration.TotalSeconds + Pick(" s", " ثانیه");
        if (duration.TotalHours < 1)
            return Pick($"{duration.Minutes} min {duration.Seconds} s", $"{duration.Minutes} دقیقه و {duration.Seconds} ثانیه");
        return Pick($"{(int)duration.TotalHours} h {duration.Minutes} min", $"{(int)duration.TotalHours} ساعت و {duration.Minutes} دقیقه");
    }

    private static string Milliseconds(long? value) =>
        value == null ? "-" : value.Value.ToString(CultureInfo.InvariantCulture) + Pick(" ms", " میلی‌ثانیه");

    private static string Pick(string english, string persian) => IsPersian ? persian : english;
}
