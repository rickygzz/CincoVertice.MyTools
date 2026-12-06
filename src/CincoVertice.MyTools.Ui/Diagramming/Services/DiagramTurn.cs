using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     Shapes turned a quarter at a time and mirrored (<see cref="DiagramShapeModel.QuarterTurns"/>,
///     <see cref="DiagramShapeModel.IsMirrored"/>). A shape's bounds is always its box on the canvas, so handles,
///     snapping, alignment and connectors see an upright box as before; what's drawn in it is drawn upright in
///     <see cref="UprightBounds"/>, then mirrored and turned onto the bounds (<see cref="Map(DiagramShapeModel, PointF)"/>,
///     <see cref="MatrixOf"/>). Every turn is kept as a mirror, then turns, so each look has one way to be written.
/// </summary>
public static class DiagramTurn
{
    /// <returns>
    ///     True for the shapes that can be turned: those with an outline or an image of their own. A text, a container's
    ///     title band, a Mermaid flowchart and a table read only one way up.
    /// </returns>
    public static bool CanTurn(DiagramShapeKind kind) =>
        kind is not (DiagramShapeKind.Text or DiagramShapeKind.Container or DiagramShapeKind.Mermaid
            or DiagramShapeKind.Table);

    public static bool IsTurned(DiagramShapeModel shape) => Quarters(shape) != 0 || shape.IsMirrored;

    /// <summary>
    ///     The box the shape is drawn in before it's turned: its bounds, around the same middle, its width and height
    ///     swapped for a quarter or three quarters.
    /// </summary>
    public static Rectangle UprightBounds(DiagramShapeModel shape)
    {
        Rectangle bounds = shape.Bounds;

        if (Quarters(shape) % 2 == 0)
        {
            return bounds;
        }

        return new Rectangle(
            bounds.Left + ((bounds.Width - bounds.Height) / 2),
            bounds.Top + ((bounds.Height - bounds.Width) / 2),
            bounds.Height,
            bounds.Width);
    }

    /// <summary>
    ///     The matrix that takes a point of <see cref="UprightBounds"/> to the canvas, as a, b, c, d, e, f: x' = a x +
    ///     c y + e, y' = b x + d y + f, as SVG's matrix() and PDF's cm read them.
    /// </summary>
    public static float[] MatrixOf(DiagramShapeModel shape)
    {
        PointF from = CenterOf(UprightBounds(shape));
        PointF to = CenterOf(shape.Bounds);
        float mirror = shape.IsMirrored ? -1 : 1;

        // Clockwise on the screen, whose y goes down: (x, y) to (-y, x) for each quarter
        (float a, float b, float c, float d) = Quarters(shape) switch
        {
            1 => (0f, mirror, -1f, 0f),
            2 => (-mirror, 0f, 0f, -1f),
            3 => (0f, -mirror, 1f, 0f),
            _ => (mirror, 0f, 0f, 1f),
        };

        return [a, b, c, d, to.X - (a * from.X) - (c * from.Y), to.Y - (b * from.X) - (d * from.Y)];
    }

    /// <summary>A point of <see cref="UprightBounds"/> as it's drawn on the canvas.</summary>
    public static PointF Map(DiagramShapeModel shape, PointF point) => Map(MatrixOf(shape), point);

    /// <summary>A part of <see cref="UprightBounds"/> as it's drawn: a box again, a quarter turn keeping it upright.</summary>
    public static RectangleF Map(DiagramShapeModel shape, RectangleF area)
    {
        float[] matrix = MatrixOf(shape);
        PointF first = Map(matrix, area.Location);
        PointF second = Map(matrix, new PointF(area.Right, area.Bottom));

        return RectangleF.FromLTRB(
            Math.Min(first.X, second.X),
            Math.Min(first.Y, second.Y),
            Math.Max(first.X, second.X),
            Math.Max(first.Y, second.Y));
    }

    /// <summary>The figures drawn upright, mirrored and turned onto the shape's bounds.</summary>
    public static IReadOnlyList<DiagramFigureModel> Map(DiagramShapeModel shape, IReadOnlyList<DiagramFigureModel> figures)
    {
        float[] matrix = MatrixOf(shape);

        return
        [
            .. figures.Select(figure => figure with
            {
                Segments =
                [
                    .. figure.Segments.Select(segment => segment with
                    {
                        Points = [.. segment.Points.Select(point => Map(matrix, point))],
                    }),
                ],
            }),
        ];
    }

    /// <summary>
    ///     The shape turned a quarter clockwise (or back), around its middle: its box's width and height swap.
    /// </summary>
    public static DiagramShapeModel Rotated(DiagramShapeModel shape, bool clockwise)
    {
        Rectangle bounds = shape.Bounds;
        int x = bounds.Left + ((bounds.Width - bounds.Height) / 2);
        int y = bounds.Top + ((bounds.Height - bounds.Width) / 2);

        return shape with
        {
            QuarterTurns = (Quarters(shape) + (clockwise ? 1 : 3)) % 4,
            Bounds = new Rectangle(x, y, bounds.Height, bounds.Width),
        };
    }

    /// <summary>
    ///     The shape flipped in its box, left to right or top to bottom, as the canvas shows it. A flip after turns is
    ///     the same mirror before turns the other way; top to bottom is also a half turn.
    /// </summary>
    public static DiagramShapeModel Flipped(DiagramShapeModel shape, bool horizontally) => shape with
    {
        QuarterTurns = ((horizontally ? 0 : 2) - Quarters(shape) + 4) % 4,
        IsMirrored = !shape.IsMirrored,
    };

    private static int Quarters(DiagramShapeModel shape) => ((shape.QuarterTurns % 4) + 4) % 4;

    private static PointF CenterOf(Rectangle bounds) =>
        new(bounds.Left + (bounds.Width / 2f), bounds.Top + (bounds.Height / 2f));

    private static PointF Map(float[] m, PointF point) =>
        new((m[0] * point.X) + (m[2] * point.Y) + m[4], (m[1] * point.X) + (m[3] * point.Y) + m[5]);
}
