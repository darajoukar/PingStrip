<p align="center"><img src="docs/icon.png" width="96" alt=""></p>

<h1 align="center">PingStrip</h1>

<p align="center" dir="rtl">نمایش زندهٔ زمان پینگ روی تسک‌بار ویندوز ۱۱، با یک نمودار کوچک از آخرین نتایج پشت هر عدد.</p>

<p align="center">
  <a href="https://github.com/darajoukar/PingStrip/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/darajoukar/PingStrip?label=release&color=2ea44f"></a>
  <a href="https://github.com/darajoukar/PingStrip/releases"><img alt="Downloads" src="https://img.shields.io/github/downloads/darajoukar/PingStrip/total?label=downloads&color=0078D4"></a>
  <a href="https://github.com/darajoukar/PingStrip/actions/workflows/build.yml"><img alt="Build" src="https://github.com/darajoukar/PingStrip/actions/workflows/build.yml/badge.svg"></a>
</p>

<p align="center" dir="rtl">
  <a href="https://github.com/darajoukar/PingStrip/releases/latest/download/PingStrip.exe"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/download-fa-dark.svg"><img src="docs/ui/download-fa-light.svg" alt="دانلود"></picture></a>
  <a href="https://github.com/darajoukar/PingStrip/releases/latest"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/releases-fa-dark.svg"><img src="docs/ui/releases-fa-light.svg" alt="نسخه‌ها"></picture></a>
  <a href="CHANGELOG.fa.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/changelog-fa-dark.svg"><img src="docs/ui/changelog-fa-light.svg" alt="فهرست تغییرات"></picture></a>
  <a href="https://github.com/darajoukar/PingStrip/issues/new/choose"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/report-fa-dark.svg"><img src="docs/ui/report-fa-light.svg" alt="گزارش مشکل"></picture></a>
  <a href="CONTRIBUTING.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/contributing-fa-dark.svg"><img src="docs/ui/contributing-fa-light.svg" alt="مشارکت"></picture></a>
  <a href="README.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/to-en-dark.svg"><img src="docs/ui/to-en-light.svg" alt="English"></picture></a>
</p>

<p align="center" dir="rtl">
  <a name="chip-win-fa"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/chip-win-fa-dark.svg"><img src="docs/ui/chip-win-fa-light.svg" alt="ویندوز ۱۱"></picture></a>
  <a name="chip-csharp-fa"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/chip-csharp-fa-dark.svg"><img src="docs/ui/chip-csharp-fa-light.svg" alt="C#"></picture></a>
  <a name="chip-dotnet-fa"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/chip-dotnet-fa-dark.svg"><img src="docs/ui/chip-dotnet-fa-light.svg" alt=".NET Framework"></picture></a>
  <a name="chip-single-fa"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/chip-single-fa-dark.svg"><img src="docs/ui/chip-single-fa-light.svg" alt="تک‌فایل، بدون نصب"></picture></a>
</p>

<p align="center"><img src="docs/strip.png" alt="نوار روی تسک‌بار روشن و تیره"></p>

<div dir="rtl">

## <a name="icon-features" id="امکانات"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-features-dark.svg"><img src="docs/ui/icon-features-light.svg" alt=""></picture></a> امکانات

- **چند آدرس کنار هم:** تا ۱۰ آی‌پی یا نام دامنه، هرکدام با برچسب اختیاری
- **نمودار پشت عدد:** هر پینگ یک میله است و جدیدترین سمت راست می‌آید؛ پینگ ناموفق میلهٔ قرمز تمام‌قد دارد
- **سه رنگ:** پاسخ موفق، پاسخ کند (از ۳۰۰ میلی‌ثانیه، قابل تغییر) و قطعی؛ هر سه رنگ قابل تغییرند
- **اعلان قطع و وصل:** اختیاری؛ قطع شدن هر آدرس و هنگام وصل شدن، مدت قطعی را خبر می‌دهد
- **پنجرهٔ هاور:** وضعیت، نمودار یک دقیقهٔ اخیر، کمترین، میانگین، بیشترین، نوسان و درصد قطعی، با دکمه‌های توقف پینگ، تاریخچهٔ قطعی‌ها و تنظیمات
- **نمودار یک‌ساعته:** با کلیک روی هر آدرس باز می‌شود و گزارشی آماده برای شرکت اینترنت کپی می‌کند
- **تاریخچهٔ قطعی‌ها:** ثبت همهٔ قطعی‌ها در فایل CSV، همراه با این که مشکل از شبکهٔ خودتان است یا بعد از مودم
- **به‌روزرسانی:** نصب آخرین نسخه از داخل تنظیمات، با بررسی اختیاری هنگام شروع برنامه
- **هماهنگ با ویندوز:** با تسک‌بار روشن یا تیره در هر سمت صفحه هماهنگ می‌شود ، کنار ساعت جا می‌گیرد و در تسک‌بار شلوغ جمع‌وجور می‌شود
- **سبک:** یک فایل حدود ۱۰۰ کیلوبایت، بدون نصب و بدون نیاز به دسترسی ادمین

![پنجرهٔ هاور](docs/hover.fa.png)

## <a name="icon-install" id="نصب"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-install-dark.svg"><img src="docs/ui/icon-install-light.svg" alt=""></picture></a> نصب

<p dir="rtl">
  <a href="https://github.com/darajoukar/PingStrip/releases/latest/download/PingStrip.exe"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/download-fa-dark.svg"><img src="docs/ui/download-fa-light.svg" alt="دانلود"></picture></a>
</p>

۱. فایل `PingStrip.exe` را دانلود کنید. نسخهٔ فشردهٔ آن هم در صفحهٔ آخرین نسخه هست.

۲. فایل را به پوشه‌ای ثابت ببرید و اجرا کنید. برنامه با پینگ `8.8.8.8` شروع می‌کند.

۳. روی نوار کلیک راست کنید و «تنظیمات» را بزنید تا آدرس‌ها یا اجرای خودکار را تغییر دهید. توقف موقت پینگ هم در همین منو است.

برنامه امضای دیجیتال ندارد و SmartScreen ممکن است بار اول هشدار بدهد. برای اطمینان، هش فایل را با `PingStrip.exe.sha256` مقایسه کنید.

**به‌روزرسانی:** از نسخهٔ 1.3.0 به بعد، در تنظیمات به صفحهٔ «به‌روزرسانی» بروید و «بررسی» را بزنید. فایل دانلودشده پیش از نصب با هش منتشرشده مقایسه می‌شود.

**حذف:** اجرای خودکار را در تنظیمات خاموش کنید، از منوی کلیک راست «خروج» را بزنید و بعد `PingStrip.exe` و پوشهٔ `%APPDATA%\PingStrip` را پاک کنید.

## <a name="icon-codes" id="معنی-نوشته‌ها"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-codes-dark.svg"><img src="docs/ui/icon-codes-light.svg" alt=""></picture></a> معنی نوشته‌ها

| نوشته | معنی |
|---|---|
| `42` | زمان پاسخ به میلی‌ثانیه |
| `TO` | پاسخی در زمان مجاز نرسید |
| `NET` | شبکه قطع است یا مقصد در دسترس نیست |
| `DNS` | نام دامنه پیدا نشد |
| `ERR` | خطاهای دیگر |

## <a name="icon-settings" id="تنظیمات"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-settings-dark.svg"><img src="docs/ui/icon-settings-light.svg" alt=""></picture></a> تنظیمات

![پنجرهٔ تنظیمات](docs/settings.fa.png)

تنظیمات در `%APPDATA%\PingStrip\settings.xml` و قطعی‌ها در `outages.csv` در همان پوشه ذخیره می‌شوند. نمودار یک‌ساعته فقط در حافظه می‌ماند.

## <a name="icon-compatibility" id="سازگاری"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-compatibility-dark.svg"><img src="docs/ui/icon-compatibility-light.svg" alt=""></picture></a> سازگاری

نسخهٔ ۱ فقط برای ویندوز ۱۱ ساخته و آزمایش شده است. اگر ویندوز ۷، ۸٫۱ یا ۱۰ دارید، با آزمایش یا توسعهٔ برنامه کمک کنید.

<p dir="rtl">
  <a href="CONTRIBUTING.md#help-wanted-other-windows-versions"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/testers-fa-dark.svg"><img src="docs/ui/testers-fa-light.svg" alt="کمک برای نسخه‌های دیگر"></picture></a>
</p>

ویندوز ۱۱ راه رسمی برای افزودن چیزی به تسک‌بار ندارد. ممکن است یک آپدیت ویندوز برنامه را تا زمان اصلاح از کار بیندازد.

نوار فقط روی نمایشگر اصلی دیده می‌شود. اگر پنجره‌های باز خیلی زیاد باشند، با وجود جمع شدن ممکن است روی بعضی دکمه‌ها بیفتد.

## <a name="icon-privacy" id="حریم-خصوصی"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-privacy-dark.svg"><img src="docs/ui/icon-privacy-light.svg" alt=""></picture></a> حریم خصوصی

برنامه فقط به آدرس‌هایی که وارد می‌کنید پینگ می‌فرستد و برای نام‌های دامنه درخواست DNS می‌دهد. وقتی آدرسی قطع شود، مودم شما را هم پینگ می‌کند. فقط وقتی به‌روزرسانی را بررسی یا نصب کنید، یا بررسی هنگام شروع را روشن کرده باشید، به GitHub وصل می‌شود. هیچ اطلاعاتی جمع نمی‌کند.

<p dir="rtl">
  <a href="LICENSE"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/license-fa-dark.svg"><img src="docs/ui/license-fa-light.svg" alt="مجوز MIT"></picture></a>
</p>

</div>
