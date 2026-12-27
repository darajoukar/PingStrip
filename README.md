<p align="center"><img src="docs/icon.png" width="96" alt=""></p>

<h1 align="center">PingStrip</h1>

<p align="center">Live ping times on the Windows 11 taskbar, with a small chart of the latest results behind each number.</p>

<p align="center">
  <a href="https://github.com/darajoukar/PingStrip/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/darajoukar/PingStrip?label=release&color=2ea44f"></a>
  <a href="https://github.com/darajoukar/PingStrip/releases"><img alt="Downloads" src="https://img.shields.io/github/downloads/darajoukar/PingStrip/total?label=downloads&color=0078D4"></a>
  <a href="https://github.com/darajoukar/PingStrip/actions/workflows/build.yml"><img alt="Build" src="https://github.com/darajoukar/PingStrip/actions/workflows/build.yml/badge.svg"></a>
</p>

<p align="center">
  <a href="https://github.com/darajoukar/PingStrip/releases/latest/download/PingStrip.exe"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/download-dark.svg"><img src="docs/ui/download-light.svg" alt="Download"></picture></a>
  <a href="https://github.com/darajoukar/PingStrip/releases/latest"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/releases-dark.svg"><img src="docs/ui/releases-light.svg" alt="Releases"></picture></a>
  <a href="CHANGELOG.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/changelog-dark.svg"><img src="docs/ui/changelog-light.svg" alt="Changelog"></picture></a>
  <a href="https://github.com/darajoukar/PingStrip/issues/new/choose"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/report-dark.svg"><img src="docs/ui/report-light.svg" alt="Report a problem"></picture></a>
  <a href="CONTRIBUTING.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/contributing-dark.svg"><img src="docs/ui/contributing-light.svg" alt="Contributing"></picture></a>
  <a href="README.fa.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/to-fa-dark.svg"><img src="docs/ui/to-fa-light.svg" alt="فارسی"></picture></a>
</p>

<p align="center">
  <a name="chip-windows"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/chip-windows-dark.svg"><img src="docs/ui/chip-windows-light.svg" alt="Windows 11"></picture></a>
  <a name="chip-csharp"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/chip-csharp-dark.svg"><img src="docs/ui/chip-csharp-light.svg" alt="C#"></picture></a>
  <a name="chip-dotnet"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/chip-dotnet-dark.svg"><img src="docs/ui/chip-dotnet-light.svg" alt=".NET Framework"></picture></a>
  <a name="chip-single"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/chip-single-dark.svg"><img src="docs/ui/chip-single-light.svg" alt="Single file"></picture></a>
</p>

<p align="center"><img src="docs/strip.png" alt="The strip on a light and a dark taskbar"></p>

## <a name="icon-features" id="features"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-features-dark.svg"><img src="docs/ui/icon-features-light.svg" alt=""></picture></a> Features

- **Several addresses side by side:** up to 10 IP addresses or host names, each with an optional label
- **Chart behind the number:** one bar per ping, newest on the right; a failed ping is a full-height red bar
- **Three colors:** reply, slow reply (from 300 ms, adjustable) and failure, all of which you can change
- **Outage notifications:** optional; tells you when an address stops replying, and for how long it was gone
- **Hover window:** state, a chart of the last minute, minimum, average, maximum, jitter and loss, with buttons to pause and to open the outage history and settings
- **One-hour chart:** click an address to open it, and copy a report for your internet provider
- **Outage history:** every outage in a CSV file, with a hint whether the problem is in your own network or beyond the router
- **Updates:** install the latest version from the settings, with an optional check when the program starts
- **Fits in:** follows the light or dark taskbar at any side of the screen, moves aside for the system tray, and shrinks when the taskbar gets crowded
- **Small:** a single file of about 100 KB, no installer, no administrator rights, nothing else to install

![Hover window](docs/hover.png)

## <a name="icon-install" id="install"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-install-dark.svg"><img src="docs/ui/icon-install-light.svg" alt=""></picture></a> Install

<a href="https://github.com/darajoukar/PingStrip/releases/latest/download/PingStrip.exe"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/download-dark.svg"><img src="docs/ui/download-light.svg" alt="Download"></picture></a>

1. Download `PingStrip.exe`. The latest release also has it as a zip file.
2. Move it to a folder where it can stay, and run it. It starts by pinging `8.8.8.8`.
3. Right-click the strip and choose **Settings** to change the addresses or to start it with Windows. The same menu pauses pinging.

The program is not code-signed, so SmartScreen may show a warning the first time. To check the download, compare its hash with `PingStrip.exe.sha256` from the release:

```powershell
Get-FileHash PingStrip.exe
```

**Update:** open **Settings > Updates** and choose **Check now** (from version 1.3.0 on). The download is compared with its published checksum before it is installed.

**Uninstall:** turn off **Start with Windows** in settings, choose **Exit** from the right-click menu, then delete `PingStrip.exe` and the folder `%APPDATA%\PingStrip`.

## <a name="icon-codes" id="what-the-codes-mean"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-codes-dark.svg"><img src="docs/ui/icon-codes-light.svg" alt=""></picture></a> What the codes mean

| Text | Meaning |
|---|---|
| `42` | Reply time in milliseconds |
| `TO` | No reply within the timeout |
| `NET` | No network, or the destination cannot be reached |
| `DNS` | The host name could not be resolved |
| `ERR` | Any other error |

## <a name="icon-settings" id="settings"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-settings-dark.svg"><img src="docs/ui/icon-settings-light.svg" alt=""></picture></a> Settings

![Settings window](docs/settings.png)

Settings are stored in `%APPDATA%\PingStrip\settings.xml`, and outages in `outages.csv` in the same folder. The one-hour chart is kept in memory only.

## <a name="icon-compatibility" id="compatibility"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-compatibility-dark.svg"><img src="docs/ui/icon-compatibility-light.svg" alt=""></picture></a> Compatibility

| Windows | Status |
|---|---|
| 11 | Supported |
| 10, 8.1, 7 | Untested; testers and developers wanted |

<a href="CONTRIBUTING.md#help-wanted-other-windows-versions"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/testers-dark.svg"><img src="docs/ui/testers-light.svg" alt="Help with other versions"></picture></a>

Windows 11 has no official way to add something to the taskbar. PingStrip places its own window there, so a Windows update may break it until it is adapted.

The strip appears on the primary display only. It hides its labels and shortens its chart to make room for taskbar buttons, but with very many open windows it can still cover some.

## <a name="icon-privacy" id="privacy"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-privacy-dark.svg"><img src="docs/ui/icon-privacy-light.svg" alt=""></picture></a> Privacy

PingStrip sends pings to the addresses you enter, and DNS lookups for host names. When an address stops replying, it also pings your router. It contacts GitHub only when you check for or install an update, or when you turn on the check at program start. It sends nothing else and collects nothing.

## <a name="icon-contributing" id="contributing"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/icon-contributing-dark.svg"><img src="docs/ui/icon-contributing-light.svg" alt=""></picture></a> Contributing

Bug reports, compatibility reports and pull requests are welcome.

<a href="CONTRIBUTING.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/contributing-dark.svg"><img src="docs/ui/contributing-light.svg" alt="Contributing"></picture></a>
<a href="SECURITY.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/security-dark.svg"><img src="docs/ui/security-light.svg" alt="Security policy"></picture></a>
<a href="LICENSE"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ui/license-dark.svg"><img src="docs/ui/license-light.svg" alt="MIT License"></picture></a>
