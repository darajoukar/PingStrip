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
    private AppSettings _settings;
    private List<PingMonitor> _monitors = new();
    private SettingsForm? _settingsForm;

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
    }

    private void Apply(AppSettings settings)
    {
        _settings = settings;
        Strings.Use(settings.Language);

        StopMonitors();
        Dictionary<string, PingHistory> histories = _monitors
            .GroupBy(monitor => monitor.Target.Address, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().History, StringComparer.OrdinalIgnoreCase);
        _monitors = new List<PingMonitor>();
        foreach (PingTarget target in settings.Targets)
        {
            // Each history goes to one monitor only, even when an address is listed twice.
            if (histories.TryGetValue(target.Address, out PingHistory? history))
                histories.Remove(target.Address);
            _monitors.Add(new PingMonitor(target, history));
        }

        _strip.Show(_monitors, settings);
        foreach (PingMonitor monitor in _monitors)
            monitor.Start(settings.IntervalMs, settings.TimeoutMs, _strip.Redraw);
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
