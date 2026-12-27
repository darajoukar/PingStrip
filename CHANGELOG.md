# Changelog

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
