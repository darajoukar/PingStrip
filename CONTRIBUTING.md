# Contributing

Bug reports, compatibility reports and pull requests are welcome.

## Build and test

You need Windows and the .NET SDK 8 or newer. The program targets .NET Framework 4.8; the SDK downloads the reference assemblies by itself.

```powershell
dotnet test PingStrip.sln -c Release
.\src\PingStrip\bin\Release\net48\PingStrip.exe --settings .\artifacts\dev-settings.xml
```

`--settings` keeps your experiments away from your own settings. Only one copy of PingStrip runs at a time, so exit the installed one first.

## Where things are

| File | Purpose |
|---|---|
| `TaskbarStrip.cs` | The window inside the taskbar: attaching, position, hover, right-click |
| `StripRenderer.cs` | Draws the strip to a bitmap; also used by the preview in settings |
| `PingMonitor.cs`, `PingSample.cs`, `PingHistory.cs` | Ping loop, result codes, statistics |
| `AppSettings.cs`, `SettingsStore.cs` | Settings, their limits, and the XML file |
| `SettingsForm.cs`, `SettingsControls.cs` | Settings window |
| `Strings.cs` | All texts, English and Persian |

## Help wanted: other Windows versions

Version 1 is made for and tested on Windows 11 only. If you have another version, testing it is the most useful thing you can do. What we know so far:

- **Windows 10:** nothing known to block it. The taskbar has the same window classes, but its buttons reach up to the tray, so the strip will probably cover some of them. The button area (`ReBarWindow32`) would have to be made narrower.
- **Windows 8.1:** `GetDpiForWindow` does not exist before Windows 10 1607, so another way to read the scaling is needed. .NET Framework 4.8 has to be installed.
- **Windows 7:** as for 8.1, and [transparent child windows need Windows 8](https://learn.microsoft.com/windows/win32/winmsg/extended-window-styles). The strip would have to be a separate topmost window placed over the taskbar.

Please keep the Windows 11 code path unchanged when adding another version, and say in the pull request which builds you tested.
