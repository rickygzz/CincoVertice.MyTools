using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     Where the next shape of a flow goes, added from a shape's side in one step (its arrows, or Ctrl+Alt+Arrow): one
///     gap away, lined up with it, in the first place free of other shapes that way.
/// </summary>
public static class DiagramNextShape
{
    /// <summary>The space between the two, when the shape has no connected shape that way whose gap it can take.</summary>
    public const int DefaultGap = 60;

    /// <summary>How far from other shapes a new one stays, so it never touches one.</summary>
    private const int Margin = 10;

    /// <summary>How many places further it looks for a free one before it takes the first.</summary>
    private const int MostTries = 50;

    /// <summary>
    ///     The box of a shape of this size added on the side of the one given: as far from it as the nearest shape it's
    ///     connected to that way, else <see cref="DefaultGap"/>; its middle on the shape's middle line. Where another
    ///     shape is in the way, it goes on past it, a shape and a gap at a time.
    /// </summary>
    public static Rectangle PlaceOf(DiagramModel diagram, DiagramShapeModel from, DiagramSide side, Size size)
    {
        Rectangle source = from.Bounds;
        int gap = GapOf(diagram, from, side) ?? DefaultGap;
        (int dx, int dy) = DiagramRouter.DirectionOf(side);
        int middleX = source.X + (source.Width / 2);
        int middleY = source.Y + (source.Height / 2);
        Point first = side switch
        {
            DiagramSide.Right => new Point(source.Right + gap, middleY - (size.Height / 2)),
            DiagramSide.Left => new Point(source.Left - gap - size.Width, middleY - (size.Height / 2)),
            DiagramSide.Bottom => new Point(middleX - (size.Width / 2), source.Bottom + gap),
            _ => new Point(middleX - (size.Width / 2), source.Top - gap - size.Height),
        };
        var step = new Size(dx * (size.Width + gap), dy * (size.Height + gap));

        // A container the shape is in isn't in the way: the new one goes in it too, or past its edge
        List<Rectangle> others =
        [
            .. diagram.Shapes
                .Where(shape => shape.Id != from.Id && !shape.Bounds.Contains(source))
                .Select(shape => shape.Bounds),
        ];
        var place = new Rectangle(first, size);

        for (int i = 0; i < MostTries; i++)
        {
            Rectangle spaced = Rectangle.Inflate(place, Margin, Margin);

            if (!others.Any(other => other.IntersectsWith(spaced)))
            {
                return place;
            }

            place.Offset(step.Width, step.Height);
        }

        return new Rectangle(first, size);
    }

    /// <summary>The space to the nearest shape connected to this one on that side; null when there's none.</summary>
    private static int? GapOf(DiagramModel diagram, DiagramShapeModel from, DiagramSide side)
    {
        Rectangle source = from.Bounds;
        int? gap = null;

        foreach (DiagramConnectorModel connector in diagram.Connectors)
        {
            int? otherId = connector.FromShapeId == from.Id ? connector.ToShapeId
                : connector.ToShapeId == from.Id ? connector.FromShapeId
                : null;

            if (otherId is null || diagram.Shapes.FirstOrDefault(shape => shape.Id == otherId) is not { } other)
            {
                continue;
            }

            Rectangle box = other.Bounds;
            int dx = (box.X + (box.Width / 2)) - (source.X + (source.Width / 2));
            int dy = (box.Y + (box.Height / 2)) - (source.Y + (source.Height / 2));
            DiagramSide way = Math.Abs(dx) >= Math.Abs(dy)
                ? dx > 0 ? DiagramSide.Right : DiagramSide.Left
                : dy > 0 ? DiagramSide.Bottom : DiagramSide.Top;
            int space = side switch
            {
                DiagramSide.Right => box.Left - source.Right,
                DiagramSide.Left => source.Left - box.Right,
                DiagramSide.Bottom => box.Top - source.Bottom,
                _ => source.Top - box.Bottom,
            };

            if (way == side && space > 0 && (gap is null || space < gap))
            {
                gap = space;
            }
        }

        return gap;
    }
}
