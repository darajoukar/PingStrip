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
        for (int i = 0; i < PingHistory.Capacity + 5; i++)
            history.Add(new PingSample(PingOutcome.Success, i));

        Assert.Equal(PingHistory.Capacity, history.Count);
        Assert.Collection(history.Last(2),
            sample => Assert.Equal(103, sample.Milliseconds),
            sample => Assert.Equal(104, sample.Milliseconds));
    }
}
