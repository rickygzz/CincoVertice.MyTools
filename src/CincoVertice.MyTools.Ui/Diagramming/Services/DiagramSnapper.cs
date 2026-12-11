using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     Lines things up while they're dragged: with the edges and middles of the other shapes, showing a guide, or
///     spaced as evenly as the shapes in their row or column, marking the equal gaps; or else with the grid.
/// </summary>
public static class DiagramSnapper
{
    /// <summary>The distance between the lines of the grid, in diagram pixels.</summary>
    public const int GridSize = 10;

    /// <summary>How long the ticks at the ends of an equal gap's mark are, each way.</summary>
    private const int TickLength = 4;

    /// <summary>How far past the shapes an equal gap's mark is drawn.</summary>
    private const int GapMarkDistance = 8;

    /// <summary>Snaps a whole box: whichever of its edges or middle is closest to something in each direction.</summary>
    /// <param name="box">The box being dragged.</param>
    /// <param name="others">The shapes to line up with.</param>
    /// <param name="tolerance">How close it has to be, in diagram pixels.</param>
    public static DiagramSnapModel SnapBox(Rectangle box, IReadOnlyList<Rectangle> others, int tolerance)
    {
        int centerX = box.Left + box.Width / 2;
        int centerY = box.Top + box.Height / 2;
        int? alignX = Closest([box.Left, centerX, box.Right], others, vertical: true, tolerance);
        int? alignY = Closest([box.Top, centerY, box.Bottom], others, vertical: false, tolerance);
        int? spaceX = EqualGap(box, others, across: true, tolerance);
        int? spaceY = EqualGap(box, others, across: false, tolerance);

        // The closer of lining up and spacing evenly, lining up when they tie; else the grid
        int deltaX = Closer(alignX, spaceX) ?? Grid(box.Left) - box.Left;
        int deltaY = Closer(alignY, spaceY) ?? Grid(box.Top) - box.Top;

        var snapped = new Rectangle(box.X + deltaX, box.Y + deltaY, box.Width, box.Height);
        List<DiagramGuideModel> guides = [];

        AddGuides(guides, snapped, [snapped.Left, snapped.Left + snapped.Width / 2, snapped.Right], others, vertical: true);
        AddGuides(guides, snapped, [snapped.Top, snapped.Top + snapped.Height / 2, snapped.Bottom], others, vertical: false);
        AddGapMarks(guides, snapped, others, across: true);
        AddGapMarks(guides, snapped, others, across: false);

        return new DiagramSnapModel(deltaX, deltaY, guides);
    }

    private static int? Closer(int? align, int? space) =>
        align is int a && (space is not int s || Math.Abs(a) <= Math.Abs(s)) ? align : space;

    // Along an axis (across: left to right; else top to bottom), a box's start and end, and the other axis's
    private static (int Start, int End) Along(Rectangle box, bool across) =>
        across ? (box.Left, box.Right) : (box.Top, box.Bottom);

    private static (int Start, int End) Beside(Rectangle box, bool across) =>
        across ? (box.Top, box.Bottom) : (box.Left, box.Right);

    // The shapes in the same row as the box (across) or column, sorted along it: those it would pass if moved along
    private static List<Rectangle> RowOf(Rectangle box, IReadOnlyList<Rectangle> others, bool across)
    {
        (int start, int end) = Beside(box, across);

        return
        [
            .. others
                .Where(other => Beside(other, across) is var (s, e) && s < end && e > start)
                .OrderBy(other => Along(other, across).Start),
        ];
    }

    // The gaps between shapes next to each other in a row, which don't overlap
    private static List<int> GapsOf(List<Rectangle> row, bool across) =>
    [
        .. row.Zip(row.Skip(1))
            .Select(pair => Along(pair.Second, across).Start - Along(pair.First, across).End)
            .Where(gap => gap > 0)
            .Distinct(),
    ];

    /// <summary>
    ///     The shortest shift that spaces the box evenly in its row (across) or column: as far from a neighbour as two
    ///     shapes of that row are from each other, or halfway between two neighbours. Null when none is close enough.
    /// </summary>
    private static int? EqualGap(Rectangle box, IReadOnlyList<Rectangle> others, bool across, int tolerance)
    {
        List<Rectangle> row = RowOf(box, others, across);
        List<int> gaps = GapsOf(row, across);
        (int start, int end) = Along(box, across);
        int length = end - start;
        List<int> places = [];

        for (int index = 0; index < row.Count; index++)
        {
            (int otherStart, int otherEnd) = Along(row[index], across);

            // After it, or before it, at a gap of the row
            places.AddRange(gaps.Select(gap => otherEnd + gap));
            places.AddRange(gaps.Select(gap => otherStart - gap - length));

            // Halfway to the next one
            if (index + 1 < row.Count && Along(row[index + 1], across).Start - otherEnd > length)
            {
                places.Add((otherEnd + Along(row[index + 1], across).Start - length) / 2);
            }
        }

        // Only where it overlaps none of the row
        int? closest = null;

        foreach (int place in places)
        {
            int delta = place - start;
            bool isClear = row.All(other => Along(other, across) is var (s, e) && (e <= place || s >= place + length));

            if (isClear && Math.Abs(delta) <= tolerance && (closest is null || Math.Abs(delta) < Math.Abs(closest.Value)))
            {
                closest = delta;
            }
        }

        return closest;
    }

    /// <summary>
    ///     Marks the gaps of the box's row (across) or column that are as large as one of the box's own gaps to its
    ///     neighbours (within a pixel, for a halfway place): a line across each, just past its two shapes, with a tick at both ends.
    /// </summary>
    private static void AddGapMarks(List<DiagramGuideModel> guides, Rectangle box, IReadOnlyList<Rectangle> others, bool across)
    {
        List<Rectangle> row = [.. RowOf(box, others, across).Append(box).OrderBy(other => Along(other, across).Start)];
        int at = row.IndexOf(box);
        List<int> own = [];

        if (at > 0)
        {
            own.Add(Along(box, across).Start - Along(row[at - 1], across).End);
        }

        if (at + 1 < row.Count)
        {
            own.Add(Along(row[at + 1], across).Start - Along(box, across).End);
        }

        own = [.. own.Where(gap => gap > 0)];

        List<(Rectangle First, Rectangle Second, int Gap)> pairs =
        [
            .. row.Zip(row.Skip(1))
                .Select(pair => (pair.First, pair.Second, Along(pair.Second, across).Start - Along(pair.First, across).End)),
        ];

        foreach ((Rectangle first, Rectangle second, int gap) in pairs)
        {
            // Another gap the same as one of the box's, then both are marked
            bool isEqual = gap > 0
                && own.Any(mine => Math.Abs(mine - gap) <= 1)
                && pairs.Count(other => other.Gap > 0 && Math.Abs(other.Gap - gap) <= 1) >= 2;

            if (!isEqual)
            {
                continue;
            }

            // Just past the two shapes (under a row, right of a column): through their middle it would lie on the
            // middle guide of a row that's lined up too
            int middle = Math.Max(Beside(first, across).End, Beside(second, across).End) + GapMarkDistance;
            int from = Along(first, across).End;
            int to = Along(second, across).Start;

            guides.Add(across
                ? new DiagramGuideModel(new Point(from, middle), new Point(to, middle))
                : new DiagramGuideModel(new Point(middle, from), new Point(middle, to)));

            foreach (int end in (int[])[from, to])
            {
                guides.Add(across
                    ? new DiagramGuideModel(new Point(end, middle - TickLength), new Point(end, middle + TickLength))
                    : new DiagramGuideModel(new Point(middle - TickLength, end), new Point(middle + TickLength, end)));
            }
        }
    }

    /// <summary>Snaps a single position, like a point or the one edge of a box being scaled.</summary>
    public static DiagramSnapModel SnapPoint(Point point, IReadOnlyList<Rectangle> others, int tolerance)
    {
        int deltaX = Closest([point.X], others, vertical: true, tolerance) ?? Grid(point.X) - point.X;
        int deltaY = Closest([point.Y], others, vertical: false, tolerance) ?? Grid(point.Y) - point.Y;
        var snapped = new Rectangle(point.X + deltaX, point.Y + deltaY, 0, 0);
        List<DiagramGuideModel> guides = [];

        AddGuides(guides, snapped, [snapped.X], others, vertical: true);
        AddGuides(guides, snapped, [snapped.Y], others, vertical: false);

        return new DiagramSnapModel(deltaX, deltaY, guides);
    }

    private static int Grid(int value) => (int)Math.Round(value / (double)GridSize) * GridSize;

    private static int[] LinesOf(Rectangle other, bool vertical) => vertical
        ? [other.Left, other.Left + other.Width / 2, other.Right]
        : [other.Top, other.Top + other.Height / 2, other.Bottom];

    /// <returns>The shortest shift that lines up one of the values with a shape; null when none is close enough.</returns>
    private static int? Closest(int[] values, IReadOnlyList<Rectangle> others, bool vertical, int tolerance)
    {
        int? closest = null;

        foreach (Rectangle other in others)
        {
            foreach (int line in LinesOf(other, vertical))
            {
                foreach (int value in values)
                {
                    int delta = line - value;

                    if (Math.Abs(delta) <= tolerance && (closest is null || Math.Abs(delta) < Math.Abs(closest.Value)))
                    {
                        closest = delta;
                    }
                }
            }
        }

        return closest;
    }

    /// <summary>One guide per line that's lined up, long enough to reach all the shapes on it.</summary>
    private static void AddGuides(
        List<DiagramGuideModel> guides,
        Rectangle box,
        int[] values,
        IReadOnlyList<Rectangle> others,
        bool vertical)
    {
        foreach (int value in values.Distinct())
        {
            Rectangle[] lined = [.. others.Where(other => LinesOf(other, vertical).Contains(value))];

            if (lined.Length == 0)
            {
                continue;
            }

            int start = lined.Min(other => vertical ? other.Top : other.Left);
            int end = lined.Max(other => vertical ? other.Bottom : other.Right);

            start = Math.Min(start, vertical ? box.Top : box.Left);
            end = Math.Max(end, vertical ? box.Bottom : box.Right);

            guides.Add(vertical
                ? new DiagramGuideModel(new Point(value, start), new Point(value, end))
                : new DiagramGuideModel(new Point(start, value), new Point(end, value)));
        }
    }
}
