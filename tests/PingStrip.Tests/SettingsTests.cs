using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using Xunit;

namespace PingStrip.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "PingStrip.Tests." + Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_folder, "settings.xml");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    [Fact]
    public void Missing_file_gives_the_default_target()
    {
        AppSettings settings = SettingsStore.Load(FilePath);

        Assert.Equal("8.8.8.8", Assert.Single(settings.Targets).Address);
    }

    [Fact]
    public void Settings_survive_saving_twice()
    {
        var settings = new AppSettings
        {
            Language = UiLanguage.Persian,
            BarCount = 25,
            SuccessColor = "#12AB34",
            Targets = new List<PingTarget>
            {
                new() { Address = "1.1.1.1", Label = "کلادفلر" },
                new() { Address = "example.com" }
            }
        };
        SettingsStore.Save(FilePath, AppSettings.CreateDefault());
        SettingsStore.Save(FilePath, settings);

        AppSettings loaded = SettingsStore.Load(FilePath);

        Assert.Equal(UiLanguage.Persian, loaded.Language);
        Assert.Equal(25, loaded.BarCount);
        Assert.Equal("#12AB34", loaded.SuccessColor);
        Assert.Equal(2, loaded.Targets.Count);
        Assert.Equal("کلادفلر", loaded.Targets[0].Label);
    }

    [Fact]
    public void Damaged_file_is_backed_up_and_replaced_by_defaults()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, "<AppSettings><oops");

        Assert.Single(SettingsStore.Load(FilePath).Targets);
        Assert.Equal("<AppSettings><oops", File.ReadAllText(FilePath + ".bak"));
    }

    [Fact]
    public void Out_of_range_values_are_corrected()
    {
        var settings = new AppSettings
        {
            IntervalMs = 0,
            BarCount = 5000,
            FontSize = -1,
            FailureColor = "red",
            Targets = new List<PingTarget> { new() { Address = "not a host" }, new() { Address = " 1.1.1.1 " } }
        };

        settings.Normalize();

        Assert.Equal(AppSettings.MinIntervalMs, settings.IntervalMs);
        Assert.Equal(AppSettings.MaxBarCount, settings.BarCount);
        Assert.Equal(AppSettings.MinFontSize, settings.FontSize);
        Assert.Equal("", settings.FailureColor);
        Assert.Equal("1.1.1.1", Assert.Single(settings.Targets).Address);
    }

    [Theory]
    [InlineData("8.8.8.8", true)]
    [InlineData("2001:4860:4860::8888", true)]
    [InlineData("dns.google", true)]
    [InlineData("", false)]
    [InlineData("http://example.com", false)]
    [InlineData("two words", false)]
    public void Addresses_are_validated(string address, bool expected) =>
        Assert.Equal(expected, AppSettings.IsValidAddress(address));

    [Fact]
    public void Colors_round_trip()
    {
        Assert.Equal(Color.FromArgb(18, 171, 52), AppSettings.ParseColor("#12AB34"));
        Assert.Equal("#12AB34", AppSettings.FormatColor(Color.FromArgb(18, 171, 52)));
        Assert.Null(AppSettings.ParseColor("#12AB3"));
    }
}
