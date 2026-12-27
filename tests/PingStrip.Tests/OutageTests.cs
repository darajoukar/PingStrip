using System;
using System.IO;
using Xunit;

namespace PingStrip.Tests;

public class OutageTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly PingSample Reply = new(PingOutcome.Success, 20);
    private static readonly PingSample Failure = new(PingOutcome.Timeout);

    [Fact]
    public void Outage_is_reported_once_and_ends_with_its_full_duration()
    {
        var tracker = new OutageTracker();

        Assert.Null(tracker.Add(Reply, 3, Start));
        Assert.Equal(Start, tracker.UpSinceUtc);
        Assert.Null(tracker.Add(Failure, 3, Start.AddSeconds(1)));
        Assert.Null(tracker.Add(Failure, 3, Start.AddSeconds(3)));
        Outage? outage = tracker.Add(Failure, 3, Start.AddSeconds(5));
        Assert.NotNull(outage);
        Assert.Same(outage, tracker.Current);
        Assert.Null(outage!.EndUtc);
        Assert.Null(tracker.Add(Failure, 3, Start.AddSeconds(7)));

        Assert.Same(outage, tracker.Add(Reply, 3, Start.AddSeconds(66)));
        Assert.Equal(TimeSpan.FromSeconds(65), outage.GetDuration(Start.AddDays(1)));
        Assert.Null(tracker.Current);
        Assert.Same(outage, Assert.Single(tracker.Recent));
        Assert.Equal(Start.AddSeconds(66), tracker.UpSinceUtc);
        Assert.Null(tracker.Add(Reply, 3, Start.AddSeconds(67)));
    }

    [Fact]
    public void Short_interruptions_are_not_outages_and_a_pause_cuts_one_short()
    {
        var tracker = new OutageTracker();
        tracker.Add(Failure, 2, Start);
        Assert.Null(tracker.Add(Reply, 2, Start));
        Assert.Null(tracker.Add(Failure, 2, Start));
        Outage? outage = tracker.Add(Failure, 2, Start);
        Assert.NotNull(outage);

        Assert.Same(outage, tracker.Interrupt());

        Assert.Null(tracker.Interrupt());
        Assert.Null(tracker.Add(Reply, 2, Start));
        Assert.Empty(tracker.Recent);
    }

    [Fact]
    public void Log_quotes_values_and_leaves_an_unknown_end_empty()
    {
        var target = new PingTarget { Address = "8.8.8.8", Label = "=1, \"x\"" };
        var outage = new Outage(Start, PingOutcome.Timeout) { RouterReplied = true };

        string[] row = OutageLog.Format(target, outage, Start.AddSeconds(90)).Split(new[] { ',' }, 5);

        Assert.Equal("", row[1]);
        Assert.Equal("90", row[2]);
        Assert.Equal("\"'=1, \"\"x\"\"\",Timeout,replied", row[4]);
    }

    [Fact]
    public void Log_keeps_rows_while_the_file_is_open_elsewhere()
    {
        string folder = Path.Combine(Path.GetTempPath(), "PingStrip-" + Guid.NewGuid().ToString("N"));
        try
        {
            var log = new OutageLog(Path.Combine(folder, "outages.csv"));
            var target = new PingTarget { Address = "8.8.8.8" };
            var outage = new Outage(Start, PingOutcome.Timeout) { EndUtc = Start.AddSeconds(5) };
            log.Add(target, outage, Start);
            using (new FileStream(log.Path, FileMode.Open, FileAccess.Read, FileShare.None))
                log.Add(target, outage, Start);
            Assert.Equal(2, File.ReadAllLines(log.Path).Length);

            log.Flush();

            Assert.Equal(3, File.ReadAllLines(log.Path).Length);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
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
