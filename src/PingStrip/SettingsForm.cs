using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace PingStrip;

internal sealed class SettingsForm : Form
{
    private readonly StripPreview _preview = new() { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 14) };
    private readonly NumericUpDown _outageThreshold;
    private readonly Card _targetCard = new();
    private readonly List<TargetRow> _targetRows = new();
    private readonly RoundButton _addTarget = new() { Text = Strings.AddTarget, Width = 150, Margin = new Padding(0, 0, 0, 8) };
    private readonly Label _status = new() { AutoSize = true, Anchor = AnchorStyles.Left, Margin = Padding.Empty };
    private readonly NavButton _targetsPage = new() { Text = Strings.TargetsPage, Checked = true };
    private readonly NavButton _appearancePage = new() { Text = Strings.AppearancePage };
    private readonly NavButton _generalPage = new() { Text = Strings.GeneralPage };
    private readonly NavButton _updatesPage = new() { Text = Strings.UpdatesPage };
    private readonly NumericUpDown _interval;
    private readonly NumericUpDown _timeout;
    private readonly NumericUpDown _warning;
    private readonly NumericUpDown _barCount;
    private readonly NumericUpDown _barOpacity;
    private readonly NumericUpDown _fontSize;
    private readonly NumericUpDown _offset;
    private readonly ThemedComboBox _language = new();
    private readonly RoundButton _successColor;
    private readonly RoundButton _warningColor;
    private readonly RoundButton _failureColor;
    private readonly ToggleSwitch _notifyOutages = new();
    private readonly ToggleSwitch _logOutages = new();
    private readonly ToggleSwitch _checkForUpdates = new();
    private readonly RoundButton _update = new() { Width = 170 };
    private readonly CancellationTokenSource _closing = new();
    private readonly string _programPath;
    private Label? _updateStatus;
    private Version? _newerVersion;
    private readonly ToggleSwitch _runAtSignIn = new() { Checked = StartupRegistration.IsEnabled };

    /// <param name="settings">Present settings.</param>
    /// <param name="programPath">The file an update replaces.</param>
    /// <param name="newerVersion">A newer version that is already known.</param>
    /// <param name="showUpdates">Opens the page for updates first.</param>
    public SettingsForm(AppSettings settings, string programPath, Version? newerVersion = null, bool showUpdates = false)
    {
        Result = settings;
        _programPath = programPath;
        _newerVersion = newerVersion;
        _interval = CreateNumber(settings.IntervalMs, AppSettings.MinIntervalMs, AppSettings.MaxIntervalMs, 100);
        _timeout = CreateNumber(settings.TimeoutMs, AppSettings.MinTimeoutMs, AppSettings.MaxTimeoutMs, 100);
        _warning = CreateNumber(settings.WarningMs, 0, AppSettings.MaxWarningMs, 10);
        _barCount = CreateNumber(settings.BarCount, 0, AppSettings.MaxBarCount, 1);
        _barOpacity = CreateNumber(settings.BarOpacityPercent, AppSettings.MinBarOpacity, AppSettings.MaxBarOpacity, 5);
        _fontSize = CreateNumber(settings.FontSize, AppSettings.MinFontSize, AppSettings.MaxFontSize, 1);
        _offset = CreateNumber(settings.Offset, 0, AppSettings.MaxOffset, 10);
        _outageThreshold = CreateNumber(settings.OutageThreshold, AppSettings.MinOutageThreshold, AppSettings.MaxOutageThreshold, 1);
        _notifyOutages.Checked = settings.NotifyOutages;
        _logOutages.Checked = settings.LogOutages;
        _checkForUpdates.Checked = settings.CheckForUpdates;
        _successColor = CreateColorButton(settings.SuccessColor);
        _warningColor = CreateColorButton(settings.WarningColor);
        _failureColor = CreateColorButton(settings.FailureColor);
        // Same order as the UiLanguage values.
        _language.Items.AddRange(new object[] { Strings.Automatic, "English", "فارسی" });
        _language.SelectedIndex = (int)settings.Language;

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = SystemFonts.MessageBoxFont;
        BackColor = SettingsTheme.Window;
        ForeColor = SettingsTheme.Text;
        Text = Strings.SettingsTitle;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        RightToLeft = Strings.IsPersian ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = Strings.IsPersian;
        ClientSize = new Size(640, 606);
        Padding = new Padding(16);
        Controls.Add(CreateLayout());
        foreach (PingTarget target in settings.Targets)
            AddTarget(target);
        _addTarget.Click += delegate { AddTarget(new PingTarget()).Address.Focus(); };
        ShowUpdate(newerVersion == null ? "" : Strings.InstallHint);
        if (showUpdates)
            _updatesPage.Checked = true;
        ResumeLayout(true);
        UpdatePreview();
    }

    public AppSettings Result { get; private set; }

    public bool RunAtSignIn => _runAtSignIn.Checked;

    /// <summary>The program file was replaced, so the program has to restart.</summary>
    public bool IsUpdateInstalled { get; private set; }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel)
            _closing.Cancel();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (SettingsTheme.IsDark)
            Native.UseDarkTitleBar(Handle);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        // At high scaling the window can be taller than a small screen; its pages scroll.
        Rectangle screen = Screen.FromControl(this).WorkingArea;
        if (Height > screen.Height)
        {
            Height = screen.Height;
            CenterToScreen();
        }
    }

    private Control CreateLayout()
    {
        var root = new TableLayoutPanel { ColumnCount = 2, RowCount = 4, Dock = DockStyle.Fill };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var previewCaption = new Label { AutoSize = true, ForeColor = SettingsTheme.SubtleText, Text = Strings.Preview, Margin = new Padding(0, 0, 0, 6) };
        root.Controls.Add(previewCaption, 0, 0);
        root.SetColumnSpan(previewCaption, 2);
        root.Controls.Add(_preview, 0, 1);
        root.SetColumnSpan(_preview, 2);

        var navigation = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, Margin = new Padding(0, 0, 14, 0) };
        navigation.Controls.AddRange(new Control[] { _targetsPage, _appearancePage, _generalPage, _updatesPage });
        root.Controls.Add(navigation, 0, 2);

        var pages = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        AddPage(pages, _targetsPage, _targetCard, _addTarget);
        AddPage(pages, _appearancePage, CreateBarCard(), CreateColorCard());
        AddPage(pages, _generalPage, CreatePingCard(), CreateNotificationCard(), CreateWindowsCard());
        AddPage(pages, _updatesPage, CreateUpdateCard());
        root.Controls.Add(pages, 1, 2);

        Control footer = CreateFooter();
        root.Controls.Add(footer, 0, 3);
        root.SetColumnSpan(footer, 2);
        return root;
    }

    private Card CreateBarCard()
    {
        var card = new Card();
        AddRow(card, Strings.FontSize, null, _fontSize);
        AddRow(card, Strings.BarCount, Strings.BarCountHint, _barCount);
        AddRow(card, Strings.BarOpacity, null, _barOpacity);
        AddRow(card, Strings.Offset, Strings.OffsetHint, _offset);
        return card;
    }

    private Card CreateColorCard()
    {
        var card = new Card();
        AddRow(card, Strings.SuccessColor, null, _successColor);
        AddRow(card, Strings.WarningColor, null, _warningColor);
        AddRow(card, Strings.FailureColor, null, _failureColor);
        var reset = new RoundButton { Text = Strings.ResetColors, Width = 130 };
        reset.Click += delegate
        {
            SetColor(_successColor, "");
            SetColor(_warningColor, "");
            SetColor(_failureColor, "");
        };
        AddRow(card, Strings.AutomaticColors, Strings.AutomaticColorsHint, reset);
        return card;
    }

    private Card CreatePingCard()
    {
        var card = new Card();
        AddRow(card, Strings.Interval, null, _interval);
        AddRow(card, Strings.Timeout, null, _timeout);
        AddRow(card, Strings.Warning, Strings.WarningHint, _warning);
        return card;
    }

    private Card CreateNotificationCard()
    {
        var card = new Card();
        AddRow(card, Strings.NotifyOutages, Strings.NotifyOutagesHint, _notifyOutages);
        AddRow(card, Strings.LogOutages, null, _logOutages);
        AddRow(card, Strings.OutageThreshold, null, _outageThreshold);
        return card;
    }

    private Card CreateWindowsCard()
    {
        var card = new Card();
        AddRow(card, Strings.Language, null, _language);
        AddRow(card, Strings.RunAtSignIn, null, _runAtSignIn);
        return card;
    }

    private Card CreateUpdateCard()
    {
        _update.Click += delegate
        {
            if (_newerVersion == null)
                CheckForUpdate();
            else
                InstallUpdate(_newerVersion);
        };
        var openPage = new RoundButton { Text = Strings.OpenPage, Width = _update.Width };
        openPage.Click += delegate { Process.Start(new ProcessStartInfo(Updater.LatestReleaseUrl) { UseShellExecute = true })?.Dispose(); };

        var card = new Card();
        _updateStatus = AddRow(card, Strings.GetVersion(Updater.CurrentVersion), "", _update);
        AddRow(card, Strings.CheckForUpdates, Strings.CheckForUpdatesHint, _checkForUpdates);
        AddRow(card, Strings.ReleaseNotes, null, openPage);
        return card;
    }

    private async void CheckForUpdate()
    {
        ShowUpdate(Strings.Checking, false);
        try
        {
            _newerVersion = await Updater.FindNewerAsync(_closing.Token);
            if (!IsDisposed)
                ShowUpdate(_newerVersion == null ? Strings.NoNewerVersion : Strings.InstallHint);
        }
        catch (Exception exception) when (Updater.IsExpected(exception))
        {
            if (!IsDisposed)
                ShowUpdate(Strings.CheckFailed);
        }
    }

    private async void InstallUpdate(Version version)
    {
        if (!TryReadResult())
            return;

        ShowUpdate(Strings.Installing, false);
        try
        {
            await Updater.InstallAsync(version, _programPath, _closing.Token);
        }
        catch (Exception exception) when (Updater.IsExpected(exception))
        {
            if (!IsDisposed)
                ShowUpdate(Strings.InstallFailed);
            return;
        }
        IsUpdateInstalled = true;
        // Read again, because the fields could be changed during the download.
        Save();
        if (DialogResult != DialogResult.OK)
            DialogResult = DialogResult.Cancel;
    }

    private void ShowUpdate(string status, bool isReady = true)
    {
        _updateStatus!.Text = status;
        _updateStatus.Visible = status.Length > 0;
        _update.Text = _newerVersion == null ? Strings.CheckNow : Strings.GetInstall(_newerVersion);
        _update.AccessibleName = _update.Text;
        _update.Fill = _newerVersion == null ? SettingsTheme.Card : SettingsTheme.Accent;
        _update.Enabled = isReady;
        _update.Invalidate();
    }

    private Control CreateFooter()
    {
        var save = new RoundButton { Text = Strings.Save, Fill = SettingsTheme.Accent, Margin = Padding.Empty };
        save.Click += delegate { Save(); };
        var cancel = new RoundButton { Text = Strings.Cancel, DialogResult = DialogResult.Cancel, Margin = new Padding(8, 0, 8, 0) };
        AcceptButton = save;
        CancelButton = cancel;

        var footer = new TableLayoutPanel { AutoSize = true, ColumnCount = 3, Dock = DockStyle.Fill, Margin = new Padding(0, 12, 0, 0) };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(_status);
        footer.Controls.Add(save);
        footer.Controls.Add(cancel);
        return footer;
    }

    private static void AddPage(Panel pages, NavButton button, params Control[] sections)
    {
        var content = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Top };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.Controls.AddRange(sections);
        var page = new Panel { AutoScroll = true, Dock = DockStyle.Fill, Visible = button.Checked };
        page.Controls.Add(content);
        if (SettingsTheme.IsDark)
            page.HandleCreated += delegate { Native.UseDarkScrollBars(page.Handle); };
        button.CheckedChanged += delegate { page.Visible = button.Checked; };
        pages.Controls.Add(page);
    }

    /// <summary>Returns the label of the hint, if there is one.</summary>
    private static Label? AddRow(Card card, string title, string? hint, Control control)
    {
        control.AccessibleName = title;
        if (control is NumericUpDown or ComboBox)
            control = new InputFrame(control, control is ComboBox ? 130 : 100);
        control.Anchor = AnchorStyles.None;
        control.Margin = Padding.Empty;

        var text = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Left, FlowDirection = FlowDirection.TopDown, Margin = Padding.Empty, WrapContents = false };
        text.Controls.Add(new Label { AutoSize = true, Text = title, Margin = Padding.Empty });
        Label? hintLabel = hint == null ? null : new Label { AutoSize = true, ForeColor = SettingsTheme.SubtleText, Text = hint, Margin = Padding.Empty };
        if (hintLabel != null)
            text.Controls.Add(hintLabel);

        var row = new TableLayoutPanel { BackColor = SettingsTheme.Card, ColumnCount = 2, Dock = DockStyle.Fill, Height = 42, Margin = new Padding(0, 1, 0, 0) };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        row.Controls.Add(text, 0, 0);
        row.Controls.Add(control, 1, 0);
        card.Controls.Add(row);
        return hintLabel;
    }

    private TargetRow AddTarget(PingTarget target)
    {
        var row = new TargetRow(target);
        row.Address.TextChanged += delegate { UpdatePreview(); };
        row.Label.TextChanged += delegate { UpdatePreview(); };
        row.Remove.Click += delegate
        {
            _targetRows.Remove(row);
            row.Dispose();
            UpdateTargetButtons();
        };
        _targetRows.Add(row);
        _targetCard.Controls.Add(row);
        UpdateTargetButtons();
        return row;
    }

    private void UpdateTargetButtons()
    {
        _addTarget.Enabled = _targetRows.Count < AppSettings.MaxTargets;
        foreach (TargetRow row in _targetRows)
            row.Remove.Enabled = _targetRows.Count > 1;
        _targetCard.Invalidate();
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        _status.ForeColor = SettingsTheme.SubtleText;
        _status.Text = "PingStrip " + Updater.CurrentVersion;
        _preview.Update(ReadSettings());
    }

    private AppSettings ReadSettings() => new()
    {
        Language = (UiLanguage)_language.SelectedIndex,
        Targets = _targetRows.Select(row => row.Target).Where(target => target.Address.Length > 0 || target.Label.Length > 0).ToList(),
        IntervalMs = (int)_interval.Value,
        TimeoutMs = (int)_timeout.Value,
        WarningMs = (int)_warning.Value,
        BarCount = (int)_barCount.Value,
        BarOpacityPercent = (int)_barOpacity.Value,
        FontSize = (int)_fontSize.Value,
        Offset = (int)_offset.Value,
        NotifyOutages = _notifyOutages.Checked,
        LogOutages = _logOutages.Checked,
        CheckForUpdates = _checkForUpdates.Checked,
        OutageThreshold = (int)_outageThreshold.Value,
        SuccessColor = (string)_successColor.Tag,
        WarningColor = (string)_warningColor.Tag,
        FailureColor = (string)_failureColor.Tag
    };

    private void Save()
    {
        if (TryReadResult())
            DialogResult = DialogResult.OK;
    }

    /// <summary>Puts valid settings in <see cref="Result"/>, or shows what is wrong.</summary>
    private bool TryReadResult()
    {
        AppSettings settings = ReadSettings();
        TargetRow? invalid = _targetRows.FirstOrDefault(row =>
            (row.Target.Address.Length > 0 || row.Target.Label.Length > 0) && !AppSettings.IsValidAddress(row.Target.Address));
        if (invalid != null || settings.Targets.Count == 0)
        {
            _targetsPage.Checked = true;
            _status.ForeColor = SettingsTheme.Error;
            _status.Text = invalid != null ? Strings.InvalidAddress : Strings.NoTargets;
            (invalid ?? _targetRows[0]).Address.Focus();
            return false;
        }

        settings.Normalize();
        Result = settings;
        return true;
    }

    private NumericUpDown CreateNumber(int value, int min, int max, int step)
    {
        var number = new NumericUpDown { Minimum = min, Maximum = max, Increment = step, Value = value, BorderStyle = BorderStyle.None };
        number.ValueChanged += delegate { UpdatePreview(); };
        return number;
    }

    private RoundButton CreateColorButton(string color)
    {
        var button = new RoundButton { Size = new Size(104, 28) };
        SetColor(button, color);
        button.Click += delegate
        {
            using var dialog = new ColorDialog { FullOpen = true, Color = AppSettings.ParseColor((string)button.Tag) ?? Color.Green };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                SetColor(button, AppSettings.FormatColor(dialog.Color));
                UpdatePreview();
            }
        };
        return button;
    }

    private static void SetColor(RoundButton button, string text)
    {
        button.Tag = text;
        button.Text = text.Length == 0 ? Strings.Automatic : text;
        button.Fill = AppSettings.ParseColor(text) ?? SettingsTheme.Card;
        button.Invalidate();
    }
}
