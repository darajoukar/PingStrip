# Changelog

## 1.3.0

**New**

- Icon buttons in the hover window and the large chart: pause or resume pinging, outage history and settings
- **Settings > Updates** finds the latest version, installs it and restarts the program
- Optional check for a new version when the program starts (off at first)

**Improved**

- The hover window stays open while the mouse is over it

**Fixed**

- The hover window no longer reappears over the menu or the large chart after a click on the strip
- Exiting no longer sometimes leaves a hidden process that locks `PingStrip.exe` until Windows restarts

## 1.2.0

**New**

- Hover window with the state of the address, a chart of the last minute, jitter and the last outage
- Click an address to open a chart of up to one hour. **Copy report** puts a summary for your internet provider on the clipboard.
- Outage history: start, end, length and kind of every outage in `outages.csv` beside the settings. On by default; open it from the right-click menu.
- During an outage the router is pinged too, to tell a problem in your own network from one beyond it
- Support for a taskbar on the left or right side of the screen

**Changed**

- The setting for the number of failed pings now also decides what goes into the outage history

## 1.1.0

**New**

- Outage notifications: a Windows notification when an address stops replying, and another with the length of the outage when it is back. Off by default; the number of failed pings that counts as an outage is adjustable.
- Pause and resume pinging from the right-click menu
- Dark settings window, following the Windows app theme

**Improved**

- On a crowded taskbar the strip hides its labels first and then shortens its chart, instead of covering the buttons
- The strip moves aside for the widgets (weather) button on a left-aligned taskbar

**Fixed**

- The settings window and the statistics popup use the right sizes at display scaling above 100%
- The settings window stays within small screens

## 1.0.0

First release, for Windows 11.

- Live ping time on the taskbar, with a bar chart of the latest results behind it
- Up to 10 addresses (IP or host name), each with an optional label
- Short codes for failures: `TO`, `NET`, `DNS`, `ERR`
- Warning color for slow replies
- Statistics on hover: minimum, average, maximum and loss
- Settings window with a live preview: colors, font size, chart, interval, timeout, position, start with Windows
- English and Persian interface
