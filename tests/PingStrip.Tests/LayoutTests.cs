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
    [InlineData(1f, false)]
    [InlineData(1.25f, false)]
    [InlineData(1.5f, false)]
    [InlineData(2f, false)]
    [InlineData(1f, true)]
    [InlineData(1.5f, true)]
    public void Measured_lengths_match_the_drawn_strip(float scale, bool isVertical)
    {
        var settings = new AppSettings { BarCount = 20, FontSize = AppSettings.MaxFontSize };
        var monitors = new List<PingMonitor>
        {
            new(new PingTarget { Address = "8.8.8.8", Label = "A rather long label" }),
            new(new PingTarget { Address = "1.1.1.1" })
        };
        for (int i = 0; i < 30; i++)
            monitors[0].History.Add(new PingSample(PingOutcome.Success, 100 + i));
        int thickness = (int)(48 * scale);

        IReadOnlyList<int> lengths = StripRenderer.MeasureLengths(monitors, settings, thickness, scale, isVertical);

        Assert.True(lengths[0] > lengths[1] && lengths[1] > lengths[2]);
        for (int level = 0; level < lengths.Count; level++)
        {
            using StripImage image = StripRenderer.Render(monitors, settings, true, thickness, scale, (Compactness)level, level == 2, isVertical);
            Assert.Equal(isVertical ? new Size(thickness, lengths[level]) : new Size(lengths[level], thickness), image.Bitmap.Size);
        }
    }

    [Theory]
    [InlineData(600, 736, 100, 32, false, 475, 466)]
    [InlineData(1300, 736, 60, 32, false, 1008, 466)]
    [InlineData(600, 0, 100, 32, false, 475, 40)]
    [InlineData(0, 500, 48, 40, true, 56, 389)]
    [InlineData(1318, 700, 48, 40, true, 960, 498)]
    public void Popup_stays_on_the_screen_beside_its_target(int x, int y, int width, int height, bool isVertical, int left, int top) =>
        Assert.Equal(new Point(left, top), HoverPopup.Place(
            new Rectangle(x, y, width, height), new Size(350, 262), new Rectangle(0, 0, 1366, 768), isVertical, 8));
}
