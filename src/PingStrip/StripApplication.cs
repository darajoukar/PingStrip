using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace PingStrip;

/// <summary>Connects settings, ping loops, the taskbar strip and its menu.</summary>
internal sealed class StripApplication : IDisposable
{
    private readonly string _settingsPath;
    private readonly TaskbarStrip _strip;
    private readonly ContextMenuStrip _menu = new();
    private readonly Notifier _notifier = new();
    private AppSettings _settings;
    private List<PingMonitor> _monitors = new();
    private SettingsForm? _settingsForm;
    private bool _isPaused;

    public StripApplication(string settingsPath)
    {
        _settingsPath = settingsPath;
        _settings = SettingsStore.Load(settingsPath);
        _strip = new TaskbarStrip(ShowMenu);
    }

    public void Start() => Apply(_settings);

    public void Dispose()
    {
        StopMonitors();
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

        _strip.Show(_monitors, settings, _isPaused);
        if (_isPaused)
            return;
        foreach (PingMonitor monitor in _monitors)
            monitor.Start(settings, _strip.Redraw, OnOutage);
    }

    private void TogglePause()
    {
        _isPaused = !_isPaused;
        foreach (PingMonitor monitor in _monitors)
            monitor.ResetOutage();
        Apply(_settings);
    }

    private void OnOutage(PingMonitor monitor, OutageChange change)
    {
        if (_settings.NotifyOutages)
            _notifier.Add(Strings.DescribeOutage(monitor.Target, change), change.IsStart);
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
        _menu.Items.Add(Strings.SettingsMenu, null, delegate { ShowSettings(); });
        _menu.Items.Add(_isPaused ? Strings.Resume : Strings.Pause, null, delegate { TogglePause(); });
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(Strings.Exit, null, delegate { Application.Exit(); });

        // Without foreground the menu would stay open after a click elsewhere.
        Native.SetForegroundWindow(_menu.Handle);
        _menu.Show(Cursor.Position, ToolStripDropDownDirection.AboveRight);
    }

    private void ShowSettings()
    {
        if (_settingsForm != null)
        {
            _settingsForm.Activate();
            return;
        }

        SettingsTheme.Refresh();
        using (_settingsForm = new SettingsForm(_settings))
        {
            if (_settingsForm.ShowDialog() == DialogResult.OK)
                Save(_settingsForm.Result, _settingsForm.RunAtSignIn);
        }
        _settingsForm = null;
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
