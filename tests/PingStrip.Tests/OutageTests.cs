using System;
using Xunit;

namespace PingStrip.Tests;

public class OutageTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Outage_is_reported_once_and_ends_with_its_full_duration()
    {
        var tracker = new OutageTracker();

        Assert.Null(tracker.Add(true, 3, Start));
        Assert.Null(tracker.Add(false, 3, Start.AddSeconds(1)));
        Assert.Null(tracker.Add(false, 3, Start.AddSeconds(3)));
        OutageChange? start = tracker.Add(false, 3, Start.AddSeconds(5));
        Assert.True(start!.IsStart);
        Assert.Null(tracker.Add(false, 3, Start.AddSeconds(7)));

        OutageChange? end = tracker.Add(true, 3, Start.AddSeconds(66));
        Assert.False(end!.IsStart);
        Assert.Equal(TimeSpan.FromSeconds(65), end.Duration);
        Assert.Null(tracker.Add(true, 3, Start.AddSeconds(67)));
    }

    [Fact]
    public void Short_interruptions_and_resets_are_not_outages()
    {
        var tracker = new OutageTracker();
        tracker.Add(false, 2, Start);
        Assert.Null(tracker.Add(true, 2, Start));
        Assert.Null(tracker.Add(false, 2, Start));
        Assert.NotNull(tracker.Add(false, 2, Start));

        tracker.Reset();

        Assert.Null(tracker.Add(true, 2, Start));
    }

    [Theory]
    [InlineData(42, "42 s")]
    [InlineData(65, "1 min 5 s")]
    [InlineData(90061, "25 h 1 min")]
    public void Durations_are_readable(int seconds, string expected)
    {
        Strings.Use(UiLanguage.English);
        Assert.Equal(expected, Strings.FormatDuration(TimeSpan.FromSeconds(seconds)));
    }
}
