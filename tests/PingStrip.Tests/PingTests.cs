using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Xunit;

namespace PingStrip.Tests;

public class PingTests
{
    [Theory]
    [InlineData(IPStatus.Success, "287")]
    [InlineData(IPStatus.TimedOut, "TO")]
    [InlineData(IPStatus.DestinationHostUnreachable, "NET")]
    [InlineData((IPStatus)11050, "NET")]
    [InlineData(IPStatus.TtlExpired, "ERR")]
    public void Reply_status_maps_to_short_text(IPStatus status, string expected) =>
        Assert.Equal(expected, PingSample.FromReply(status, 287).Text);

    [Fact]
    public void Exceptions_map_to_short_text()
    {
        Assert.Equal("NET", PingSample.FromException(new PingException("", new Win32Exception(1231)), true).Text);
        Assert.Equal("DNS", PingSample.FromException(new PingException("", new SocketException(11001)), true).Text);
        Assert.Equal("NET", PingSample.FromException(new PingException("", new SocketException(11001)), false).Text);
        Assert.Equal("ERR", PingSample.FromException(new PingException(""), true).Text);
    }

    [Fact]
    public void Statistics_ignore_failures_except_for_loss()
    {
        var history = new PingHistory();
        history.Add(new PingSample(PingOutcome.Success, 100));
        history.Add(new PingSample(PingOutcome.Timeout));
        history.Add(new PingSample(PingOutcome.Success, 201));
        history.Add(new PingSample(PingOutcome.Success, 300));

        PingStatistics statistics = history.GetStatistics();

        Assert.Equal(4, statistics.Count);
        Assert.Equal(100, statistics.Minimum);
        Assert.Equal(200, statistics.Average);
        Assert.Equal(300, statistics.Maximum);
        Assert.Equal(100, statistics.Jitter);
        Assert.Equal(25, statistics.LossPercent);
    }

    [Fact]
    public void Statistics_without_replies_have_no_times()
    {
        var history = new PingHistory();
        history.Add(new PingSample(PingOutcome.Timeout));

        Assert.Null(history.GetStatistics().Average);
        Assert.Equal(100, history.GetStatistics().LossPercent);
    }

    [Fact]
    public void History_keeps_the_newest_samples_oldest_first()
    {
        var history = new PingHistory();
        for (int i = 0; i < 105; i++)
            history.Add(new PingSample(PingOutcome.Success, i));

        Assert.Equal(PingHistory.StatisticsCount, history.GetStatistics().Count);
        Assert.Collection(history.Last(2),
            sample => Assert.Equal(103, sample.Milliseconds),
            sample => Assert.Equal(104, sample.Milliseconds));
    }

    [Fact]
    public void History_keeps_one_hour()
    {
        var history = new PingHistory();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < 10000; i++)
            history.Add(new PingSample(PingOutcome.Success, i), start.AddSeconds(i));

        Assert.Equal(3600, history.Recent(PingHistory.Span).Count);
        Assert.Equal(60, history.GetStatistics(TimeSpan.FromMinutes(1)).Count);
        Assert.InRange(history.Last(int.MaxValue).Count, 3600, 4000);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(6, 15)]
    [InlineData(31, 60)]
    [InlineData(64, 60)]
    public void History_window_starts_with_a_shorter_time(int age, int expected) =>
        Assert.Equal(expected, HistoryForm.ChooseSpan(TimeSpan.FromMinutes(age)).TotalMinutes);

    [Fact]
    public void Chart_bars_touch_each_other_and_end_now()
    {
        var samples = new List<TimedSample>();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < 90; i++)
            samples.Add(new TimedSample(start.AddMilliseconds(i * 1013), new PingSample(PingOutcome.Success, 20)));

        IReadOnlyList<ChartBar> bars = ChartBar.Create(samples, TimeSpan.FromMinutes(1), 75, new AppSettings());

        Assert.InRange(bars.Count, 58, 61);
        Assert.Equal(0, bars[0].Start);
        Assert.Equal(1, bars[bars.Count - 1].End, 6);
        for (int i = 1; i < bars.Count; i++)
            Assert.Equal(bars[i - 1].End, bars[i].Start, 6);
    }

    [Fact]
    public void Grouped_bars_show_the_worst_result_and_pauses_stay_empty()
    {
        var samples = new List<TimedSample>();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < 1200; i++)
            samples.Add(new TimedSample(start.AddSeconds(i), i == 500 ? new PingSample(PingOutcome.Timeout) : new PingSample(PingOutcome.Success, 20)));
        for (int i = 2400; i < 3600; i++)
            samples.Add(new TimedSample(start.AddSeconds(i), new PingSample(PingOutcome.Success, 20)));

        IReadOnlyList<ChartBar> bars = ChartBar.Create(samples, TimeSpan.FromHours(1), 180, new AppSettings());

        Assert.InRange(bars.Count, 119, 122);
        Assert.Single(bars, bar => !bar.Sample.IsSuccess);
        Assert.DoesNotContain(bars, bar => bar.Start > 0.35 && bar.Start < 0.66);
        Assert.All(bars, bar => Assert.True(bar.End - bar.Start < 0.01));
    }
}
