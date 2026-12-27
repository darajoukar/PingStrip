using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PingStrip;

/// <summary>Every text the user sees, in English and Persian.</summary>
internal static class Strings
{
    public static bool IsPersian { get; private set; }

    public static string SettingsMenu => Pick("Settings...", "تنظیمات...");
    public static string Pause => Pick("Pause pinging", "توقف پینگ");
    public static string Resume => Pick("Resume pinging", "ادامهٔ پینگ");
    public static string OutageHistory => Pick("Outage history", "تاریخچهٔ قطعی‌ها");
    public static string NoOutagesLogged => Pick("No outage has been recorded yet.", "هنوز قطعی‌ای ثبت نشده است.");
    public static string CopyReport => Pick("Copy report", "کپی گزارش");
    public static string Copied => Pick("Copied", "کپی شد");
    public static string CopyFailed => Pick("Could not copy", "کپی نشد");
    public static string Paused => Pick("Paused", "متوقف شده");
    public static string Now => Pick("now", "اکنون");
    public static string Minimum => Pick("Minimum", "کمترین");
    public static string Average => Pick("Average", "میانگین");
    public static string Maximum => Pick("Maximum", "بیشترین");
    public static string Jitter => Pick("Jitter", "نوسان");
    public static string Lost => Pick("Lost", "ازدست‌رفته");
    public static string Exit => Pick("Exit", "خروج");
    public static string SettingsTitle => Pick("PingStrip settings", "تنظیمات PingStrip");
    public static string Preview => Pick("Preview", "پیش‌نمایش");
    public static string TargetsPage => Pick("Addresses", "آدرس‌ها");
    public static string AppearancePage => Pick("Appearance", "ظاهر");
    public static string GeneralPage => Pick("General", "عمومی");
    public static string UpdatesPage => Pick("Updates", "به‌روزرسانی");
    public static string CheckForUpdates => Pick("Check when the program starts", "بررسی هنگام شروع برنامه");
    public static string CheckForUpdatesHint => Pick("Asks GitHub for the latest version; installs nothing by itself", "آخرین نسخه را از GitHub می‌پرسد و خودش چیزی نصب نمی‌کند");
    public static string CheckNow => Pick("Check now", "بررسی");
    public static string Checking => Pick("Checking...", "در حال بررسی...");
    public static string NoNewerVersion => Pick("This is the latest version", "آخرین نسخه را دارید");
    public static string CheckFailed => Pick("GitHub could not be reached", "دسترسی به GitHub ممکن نشد");
    public static string Installing => Pick("Downloading...", "در حال دانلود...");
    public static string InstallHint => Pick("Saves these settings and restarts the program", "تنظیمات را ذخیره و برنامه را دوباره اجرا می‌کند");
    public static string InstallFailed => Pick("The update failed; the present version is unchanged", "به‌روزرسانی انجام نشد؛ نسخهٔ فعلی تغییری نکرد");
    public static string ReleaseNotes => Pick("What is new and manual download", "تغییرات نسخه‌ها و دانلود دستی");
    public static string OpenPage => Pick("Open page", "باز کردن صفحه");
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
    public static string OffsetHint => Pick("Moves the strip away from the clock", "نوار را از ساعت دور می‌کند");
    public static string NotifyOutages => Pick("Outage notifications", "اعلان قطع و وصل");
    public static string NotifyOutagesHint => Pick("When an address stops or starts replying", "وقتی آدرسی قطع یا دوباره وصل شود");
    public static string LogOutages => Pick("Keep outage history", "ثبت تاریخچهٔ قطعی‌ها");
    public static string OutageThreshold => Pick("Failed pings that count as an outage", "تعداد پینگ ناموفق تا ثبت قطعی");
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

    public static string GetVersion(Version version) => Pick("Version ", "نسخهٔ ") + version;

    public static string GetInstall(Version version) => Pick("Update to ", "به‌روزرسانی به ") + version;

    public static string DescribeUpdate(Version version) =>
        Pick($"Version {version} is available. Click to update.", $"نسخهٔ {version} آماده است. برای به‌روزرسانی کلیک کنید.");

    public static string GetName(PingTarget target) =>
        target.Label.Length > 0 ? target.Label + " (" + target.Address + ")" : target.Address;

    public static string DescribeState(OutageTracker outages, bool isPaused, DateTime utcNow)
    {
        if (isPaused)
            return Paused;
        if (outages.Current is Outage outage)
            return Pick("No reply for ", "قطع، ") + FormatDuration(outage.GetDuration(utcNow));
        return outages.UpSinceUtc is DateTime since
            ? Pick("Replying for ", "وصل، ") + FormatDuration(utcNow - since)
            : Pick("Waiting", "در انتظار پاسخ");
    }

    /// <summary>What stands beside the number or code of a result.</summary>
    public static string DescribeResult(PingSample sample) => sample.Outcome switch
    {
        PingOutcome.Success => Pick("ms", "میلی‌ثانیه"),
        PingOutcome.Timeout => Pick("no reply in time", "پاسخی نرسید"),
        PingOutcome.NetworkDown => Pick("network not reachable", "شبکه در دسترس نیست"),
        PingOutcome.NameNotResolved => Pick("host name not found", "نام دامنه پیدا نشد"),
        _ => Pick("error", "خطا")
    };

    public static string DescribeLastOutage(OutageTracker outages)
    {
        if (outages.Current is Outage current)
            return DescribeRouter(current);
        if (outages.Recent.Count == 0)
            return Pick("No outage since the program started", "از شروع برنامه قطعی نبوده");
        Outage last = outages.Recent[outages.Recent.Count - 1];
        return Pick("Last outage: ", "آخرین قطعی: ") + DescribePeriod(last);
    }

    public static string DescribeOutage(PingTarget target, Outage outage)
    {
        string name = GetName(target);
        if (outage.EndUtc is DateTime end)
        {
            string duration = FormatDuration(end - outage.StartUtc);
            return Pick($"{name} is back after {duration}", $"آدرس {name} بعد از {duration} وصل شد");
        }
        string router = DescribeRouter(outage);
        return Pick($"{name} is not replying", $"آدرس {name} پاسخ نمی‌دهد") + (router.Length > 0 ? Pick(". ", "؛ ") + router : "");
    }

    /// <summary>A summary to send to, for example, the internet provider.</summary>
    public static string CreateReport(PingMonitor monitor, DateTime utcNow)
    {
        DateTime from = utcNow - PingHistory.Span;
        PingStatistics statistics = monitor.History.GetStatistics(PingHistory.Span);
        var lines = new List<string>
        {
            Pick("Ping report for ", "گزارش پینگ ") + GetName(monitor.Target),
            Pick("Created: ", "زمان گزارش: ") + FormatTime(utcNow),
            Pick("Period: last hour, pings: ", "بازه: یک ساعت اخیر، تعداد پینگ: ") + statistics.Count,
            $"{Minimum}: {Milliseconds(statistics.Minimum)}",
            $"{Average}: {Milliseconds(statistics.Average)}",
            $"{Maximum}: {Milliseconds(statistics.Maximum)}",
            $"{Jitter}: {Milliseconds(statistics.Jitter)}",
            $"{Lost}: {statistics.LossPercent.ToString("0.##", CultureInfo.InvariantCulture)}%"
        };
        List<Outage> outages = monitor.Outages.Recent.Where(outage => outage.EndUtc > from).ToList();
        if (monitor.Outages.Current is Outage current)
            outages.Add(current);
        lines.Add(Pick("Outages: ", "تعداد قطعی: ") + outages.Count);
        foreach (Outage outage in outages)
        {
            string router = DescribeRouter(outage);
            lines.Add("- " + DescribePeriod(outage) + (router.Length > 0 ? Pick("; ", "؛ ") + router : ""));
        }
        return string.Join(Environment.NewLine, lines);
    }

    public static string FormatAgo(TimeSpan span) => span.TotalMinutes <= 1
        ? Pick($"{span.TotalSeconds:0} s ago", $"{span.TotalSeconds:0} ثانیه پیش")
        : Pick($"{span.TotalMinutes:0} min ago", $"{span.TotalMinutes:0} دقیقه پیش");

    private static string DescribeRouter(Outage outage) => outage.RouterReplied switch
    {
        true => Pick("The router replies, so the problem is beyond it", "مودم پاسخ می‌دهد، پس مشکل بعد از مودم است"),
        false => Pick("The router does not reply either", "مودم هم پاسخ نمی‌دهد"),
        null => ""
    };

    private static string DescribePeriod(Outage outage) =>
        FormatTime(outage.StartUtc) + Pick(", ", "، ") + (outage.EndUtc is DateTime end
            ? FormatDuration(end - outage.StartUtc)
            : Pick("still going on", "هنوز ادامه دارد"));

    private static string FormatTime(DateTime utc)
    {
        string time = utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        // Marked as left-to-right; Persian text would otherwise reorder its parts.
        return Pick(time, "\u202A" + time + "\u202C");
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
