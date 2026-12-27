using System.Collections.Generic;
using System.Drawing;
using Xunit;

namespace PingStrip.Tests;

public class LayoutTests
{
    private static readonly int[] Widths = { 300, 200, 150 };

    [Theory]
    [InlineData(300, 0, 0)]
    [InlineData(299, 0, 1)]
    [InlineData(199, 0, 2)]
    [InlineData(10, 0, 2)]
    [InlineData(305, 1, 1)]
    [InlineData(312, 1, 0)]
    [InlineData(205, 2, 2)]
    [InlineData(400, 2, 0)]
    public void Strip_shrinks_at_once_and_grows_with_a_margin(int available, int current, int expected) =>
        Assert.Equal((Compactness)expected, StripLayout.Choose(Widths, available, (Compactness)current, 1f));

    [Fact]
    public void Only_neighbours_lined_up_beside_the_tray_move_the_edge()
    {
        var neighbours = new List<Rectangle>
        {
            Rectangle.FromLTRB(100, 0, 200, 48),
            Rectangle.FromLTRB(600, 0, 796, 48),
            Rectangle.FromLTRB(800, 0, 996, 48)
        };

        Assert.Equal(600, StripLayout.FindRightEdge(1000, neighbours, 1f));
        Assert.Equal(1000, StripLayout.FindRightEdge(1000, new List<Rectangle>(), 1f));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void Measured_widths_match_the_drawn_strip(float scale)
    {
        var settings = new AppSettings { BarCount = 20 };
        var monitors = new List<PingMonitor>
        {
            new(new PingTarget { Address = "8.8.8.8", Label = "Google" }),
            new(new PingTarget { Address = "1.1.1.1" })
        };
        for (int i = 0; i < 30; i++)
            monitors[0].History.Add(new PingSample(PingOutcome.Success, 100 + i));

        IReadOnlyList<int> widths = StripRenderer.MeasureWidths(monitors, settings, scale);

        Assert.True(widths[0] > widths[1] && widths[1] > widths[2]);
        for (int level = 0; level < widths.Count; level++)
        {
            using StripImage image = StripRenderer.Render(monitors, settings, true, 48, scale, (Compactness)level, level == 2);
            Assert.Equal(widths[level], image.Bitmap.Width);
        }
    }
}
