using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PingStrip;

/// <summary>Connects settings, ping loops, the taskbar strip and its menu.</summary>
internal sealed class StripApplication : IDisposable
{
    // The network is often not ready yet right after sign-in.
    private const int UpdateCheckDelayMs = 10000;
    private const int UpdateCheckRetryMs = 60000;
    private const int UpdateCheckAttempts = 3;
    private const int ExitCheckMs = 50;

    private readonly string _settingsPath;
    private readonly string _programPath;
    private readonly MonitorActions _actions;
    private readonly TaskbarStrip _strip;
    private readonly ContextMenuStrip _menu = new();
    private readonly Notifier _notifier = new();
    private readonly OutageLog _outageLog;
    private AppSettings _settings;
    private List<PingMonitor> _monitors = new();
    private SettingsForm? _settingsForm;
    private HistoryForm? _historyForm;
    private bool _isPaused;
    private Version? _newerVersion;

    public StripApplication(string settingsPath, string programPath)
    {
        _programPath = programPath;
        _settingsPath = settingsPath;
        _settings = SettingsStore.Load(settingsPath);
        _outageLog = new OutageLog(Path.Combine(Path.GetDirectoryName(settingsPath)!, "outages.csv"));
        _actions = new MonitorActions(() => ShowSettings(), TogglePause, OpenOutageLog);
        _strip = new TaskbarStrip(ShowMenu, ShowHistory, _actions);
    }

    /// <summary>An update was installed; the new version has to be started.</summary>
    public bool IsRestartNeeded { get; private set; }

    public void Start()
    {
        Apply(_settings);
        _ = Updater.CleanUpAsync(_programPath);
        if (_settings.CheckForUpdates)
            CheckForUpdate();
    }

    public void Dispose()
    {
        StopMonitors();
        foreach (PingMonitor monitor in _monitors)
            Interrupt(monitor);
        _outageLog.Flush();
        _historyForm?.Dispose();
        _strip.Dispose();
        _menu.Dispose();
        _notifier.Dispose();
    }

    private void Apply(AppSettings settings)
    {
        _settings = settings;
        Strings.Use(settings.Language);

        StopMonitors();
        Dictionary<string, PingMonitor> previous = _monitors
            .GroupBy(monitor => monitor.Target.Address, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        _monitors = new List<PingMonitor>();
        foreach (PingTarget target in settings.Targets)
        {
            // Each history goes to one monitor only, even when an address is listed twice.
            if (previous.TryGetValue(target.Address, out PingMonitor? monitor))
                previous.Remove(target.Address);
            _monitors.Add(new PingMonitor(target, monitor));
        }
        foreach (PingMonitor removed in previous.Values)
            Interrupt(removed);

        _strip.Show(_monitors, settings, _isPaused);
        RefreshHistory();
        if (_isPaused)
            return;
        foreach (PingMonitor monitor in _monitors)
            monitor.Start(settings, OnUpdated, OnOutage);
    }

    private void TogglePause()
    {
        _isPaused = !_isPaused;
        foreach (PingMonitor monitor in _monitors)
            Interrupt(monitor);
        Apply(_settings);
    }

    private async void CheckForUpdate()
    {
        await Task.Delay(UpdateCheckDelayMs);
        for (int attempt = 1; attempt <= UpdateCheckAttempts; attempt++)
        {
            try
            {
                _newerVersion = await Updater.FindNewerAsync(CancellationToken.None);
                if (_newerVersion != null)
                    _notifier.Add(Strings.DescribeUpdate(_newerVersion), false, () => ShowSettings(true));
                return;
            }
            catch (Exception exception) when (Updater.IsExpected(exception))
            {
                // Not worth a message, because nobody asked just now; the settings window shows such errors.
                await Task.Delay(UpdateCheckRetryMs);
            }
        }
    }

    private void OnUpdated()
    {
        _strip.Redraw();
        if (_historyForm?.Monitor is PingMonitor monitor)
            _historyForm.Show(monitor, _settings, _isPaused);
    }

    /// <summary>Called when an outage is confirmed and again when it ends.</summary>
    private async void OnOutage(PingMonitor monitor, Outage outage)
    {
        bool isStart = outage.EndUtc == null;
        if (isStart)
        {
            outage.RouterReplied = await Router.RepliesAsync(monitor.Target.Address);
            // Over, or pinging stopped, while the router was being asked.
            if (monitor.Outages.Current != outage)
                return;
        }
        else
        {
            Log(monitor, outage);
        }

        if (_settings.NotifyOutages)
            _notifier.Add(Strings.DescribeOutage(monitor.Target, outage), isStart);
    }

    /// <summary>Records an outage whose end will not be seen.</summary>
    private void Interrupt(PingMonitor monitor)
    {
        if (monitor.Outages.Interrupt() is Outage outage)
            Log(monitor, outage);
    }

    private void Log(PingMonitor monitor, Outage outage)
    {
        if (_settings.LogOutages)
            _outageLog.Add(monitor.Target, outage, DateTime.UtcNow);
    }

    private void OpenOutageLog()
    {
        _outageLog.Flush();
        if (!File.Exists(_outageLog.Path))
        {
            MessageBox.Show(Strings.NoOutagesLogged, "PingStrip", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(_outageLog.Path) { UseShellExecute = true })?.Dispose();
        }
        catch (Win32Exception exception)
        {
            // No program is set for CSV files.
            MessageBox.Show(_outageLog.Path + Environment.NewLine + exception.Message, "PingStrip", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowHistory(PingMonitor monitor)
    {
        if (_historyForm == null)
        {
            SettingsTheme.Refresh();
            _historyForm = new HistoryForm(_actions);
            _historyForm.FormClosed += delegate { _historyForm = null; };
        }
        _historyForm.Show(monitor, _settings, _isPaused);
        _historyForm.Show();
        _historyForm.Activate();
    }

    /// <summary>After a settings change the window follows its address, or closes when that is gone.</summary>
    private void RefreshHistory()
    {
        if (_historyForm?.Monitor is not PingMonitor shown)
            return;
        PingMonitor? current = _monitors.Find(monitor => monitor.History == shown.History);
        if (current == null)
            _historyForm.Close();
        else
            _historyForm.Show(current, _settings, _isPaused);
    }

    private void StopMonitors()
    {
        foreach (PingMonitor monitor in _monitors)
            monitor.Stop();
    }

    private void ShowMenu()
    {
        _menu.Items.Clear();
        _menu.RightToLeft = Strings.IsPersian ? RightToLeft.Yes : RightToLeft.No;
        if (_newerVersion != null)
        {
            _menu.Items.Add(Strings.GetInstall(_newerVersion), null, delegate { ShowSettings(true); });
            _menu.Items.Add(new ToolStripSeparator());
        }
        _menu.Items.Add(Strings.SettingsMenu, null, delegate { ShowSettings(); });
        _menu.Items.Add(_isPaused ? Strings.Resume : Strings.Pause, null, delegate { TogglePause(); });
        _menu.Items.Add(Strings.OutageHistory, null, delegate { OpenOutageLog(); });
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(Strings.Exit, null, delegate { Exit(); });

        // Without foreground the menu would stay open after a click elsewhere.
        Native.SetForegroundWindow(_menu.Handle);
        _menu.Show(Cursor.Position, ToolStripDropDownDirection.AboveRight);
    }

    private void ShowSettings(bool showUpdates = false)
    {
        if (_settingsForm != null)
        {
            _settingsForm.Activate();
            return;
        }

        SettingsTheme.Refresh();
        bool isUpdateInstalled;
        using (_settingsForm = new SettingsForm(_settings, _programPath, _newerVersion, showUpdates))
        {
            if (_settingsForm.ShowDialog() == DialogResult.OK)
                Save(_settingsForm.Result, _settingsForm.RunAtSignIn);
            isUpdateInstalled = _settingsForm.IsUpdateInstalled;
        }
        _settingsForm = null;
        if (isUpdateInstalled)
        {
            IsRestartNeeded = true;
            Exit();
        }
    }

    /// <summary>Ends the program after the last replies. Windows can keep a process that ends during a ping, and its file, until a restart.</summary>
    private async void Exit()
    {
        _settingsForm?.Close();
        _historyForm?.Close();
        StopMonitors();
        _strip.Dispose();
        var elapsed = Stopwatch.StartNew();
        while (PingMonitor.IsAnyWaiting && elapsed.ElapsedMilliseconds < AppSettings.MaxTimeoutMs)
            await Task.Delay(ExitCheckMs);
        Application.Exit();
    }

    private void Save(AppSettings settings, bool runAtSignIn)
    {
        Apply(settings);
        try
        {
            SettingsStore.Save(_settingsPath, settings);
            if (runAtSignIn != StartupRegistration.IsEnabled)
                StartupRegistration.SetEnabled(runAtSignIn);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(Strings.SaveFailed + Environment.NewLine + exception.Message, "PingStrip", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
