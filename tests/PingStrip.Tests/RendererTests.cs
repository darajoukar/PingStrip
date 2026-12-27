using System.Collections.Generic;
using Xunit;

namespace PingStrip.Tests;

public class RendererTests
{
    [Theory]
    [InlineData(150, 300, 13)]
    [InlineData(300, 300, 26)]
    [InlineData(0, 100, 1)]
    public void Bar_height_is_proportional(long milliseconds, long peak, int expected) =>
        Assert.Equal(expected, StripRenderer.GetBarHeight(new PingSample(PingOutcome.Success, milliseconds), peak, 26));

    [Fact]
    public void Failed_ping_fills_the_height() =>
        Assert.Equal(26, StripRenderer.GetBarHeight(new PingSample(PingOutcome.Timeout), 300, 26));

    [Theory]
    [InlineData(0, 1f, true)]
    [InlineData(10, 1f, false)]
    [InlineData(60, 1.5f, true)]
    public void Cells_are_side_by_side_and_fit_the_bitmap(int barCount, float scale, bool isLight)
    {
        var settings = new AppSettings { BarCount = barCount };
        var monitors = new List<PingMonitor>
        {
            new(new PingTarget { Address = "8.8.8.8", Label = "Google" }),
            new(new PingTarget { Address = "1.1.1.1" })
        };
        for (int i = 0; i < 70; i++)
            monitors[0].History.Add(new PingSample(i % 7 == 0 ? PingOutcome.Timeout : PingOutcome.Success, i * 10));

        using StripImage image = StripRenderer.Render(monitors, settings, isLight, 48, scale);

        Assert.Equal(2, image.Cells.Count);
        Assert.True(image.Cells[0].Width > image.Cells[1].Width);
        Assert.True(image.Cells[1].Left > image.Cells[0].Right);
        Assert.Equal(image.Bitmap.Width, image.Cells[1].Right);
        Assert.Equal(48, image.Bitmap.Height);
    }
}
