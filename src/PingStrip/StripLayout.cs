using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace PingStrip;

/// <summary>How much the strip leaves out to make room for taskbar buttons.</summary>
internal enum Compactness
{
    Full,
    NoLabels,
    NarrowChart
}

/// <summary>Decides where the strip goes and how compact it is. Separate from the window so it can be tested.</summary>
internal static class StripLayout
{
    // Windows this close to the tray count as part of it.
    private const int NeighbourDistance = 16;
    // Extra room needed before growing again, so that a neighbour changing by a few pixels does not make the strip flicker.
    private const int GrowMargin = 12;

    /// <summary>Swaps the axes, so that a vertical taskbar can be handled as a horizontal one.</summary>
    public static Rectangle Transpose(Rectangle area) => new(area.Y, area.X, area.Height, area.Width);

    /// <summary>Left edge of the tray, or of the things lined up directly beside it.</summary>
    public static int FindRightEdge(int trayLeft, IEnumerable<Rectangle> neighbours, float scale)
    {
        int edge = trayLeft;
        foreach (Rectangle area in neighbours.OrderByDescending(area => area.Right))
        {
            if (area.Left < edge && Math.Abs(edge - area.Right) <= NeighbourDistance * scale)
                edge = area.Left;
        }
        return edge;
    }

    /// <param name="lengths">Length of the strip for each <see cref="Compactness"/> value, longest first.</param>
    public static Compactness Choose(IReadOnlyList<int> lengths, int available, Compactness current, float scale)
    {
        for (int level = 0; level < lengths.Count - 1; level++)
        {
            int margin = level < (int)current ? (int)(GrowMargin * scale) : 0;
            if (lengths[level] + margin <= available)
                return (Compactness)level;
        }
        return (Compactness)(lengths.Count - 1);
    }
}
