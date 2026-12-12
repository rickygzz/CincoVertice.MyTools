using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     Where the quick style bar goes: the small bar of colors and font that floats over the canvas, by what is
///     selected, so they're at hand without going up to the toolbar.
/// </summary>
public static class DiagramQuickBar
{
    /// <summary>
    ///     Canvas pixels between the bar and what is selected: past the circles to connect from (14 out, 5 across)
    ///     and the arrows that add the next shape (36 out, 7 more), so the bar never covers them: closer, a selected
    ///     shape couldn't be connected from its top.
    /// </summary>
    public const int SelectionGap = 48;

    /// <summary>
    ///     The box around what is selected, on the canvas: its shapes and its connectors' lines. Null when nothing is
    ///     selected, or while a selection band or a new connector is dragged.
    /// </summary>
    public static Rectangle? SelectionOnCanvas(DiagramSceneModel scene)
    {
        if (scene.SelectionBand is not null || scene.DraftConnector is not null)
        {
            return null;
        }

        RectangleF? box = null;

        void Add(RectangleF part) => box = box is RectangleF before ? RectangleF.Union(before, part) : part;

        foreach (DiagramShapeModel shape in scene.Diagram.Shapes.Where(shape => scene.SelectedShapeIds.Contains(shape.Id)))
        {
            Add(shape.Bounds);
        }

        foreach (DiagramConnectorModel connector in scene.Diagram.Connectors
            .Where(connector => scene.SelectedConnectorIds.Contains(connector.Id)))
        {
            if (DiagramRouter.PathOf(connector, scene.Diagram) is { Points.Count: > 0 } path)
            {
                float left = path.Points.Min(point => point.X);
                float top = path.Points.Min(point => point.Y);
                Add(RectangleF.FromLTRB(left, top, path.Points.Max(point => point.X), path.Points.Max(point => point.Y)));
            }
        }

        if (box is not RectangleF diagram)
        {
            return null;
        }

        Point topLeft = scene.Viewport.ToCanvas(Point.Truncate(diagram.Location));
        Point bottomRight = scene.Viewport.ToCanvas(Point.Ceiling(new PointF(diagram.Right, diagram.Bottom)));

        return Rectangle.FromLTRB(topLeft.X, topLeft.Y, bottomRight.X, bottomRight.Y);
    }

    /// <summary>
    ///     Where a bar this large goes for a selection: above it, at its left, <paramref name="gap"/> away; under it
    ///     when there's no room above; at the top of the canvas over a selection taller than the canvas. Always inside
    ///     the canvas; null when the selection is out of sight.
    /// </summary>
    public static Point? Place(Rectangle selection, Size bar, Size canvas, int gap)
    {
        // By its edges: a level line's box has no height, which IntersectsWith never counts
        if (selection.Right < 0 || selection.Left > canvas.Width || selection.Bottom < 0 || selection.Top > canvas.Height)
        {
            return null;
        }

        int x = Math.Clamp(selection.Left, 0, Math.Max(0, canvas.Width - bar.Width));
        int above = selection.Top - gap - bar.Height;
        int below = selection.Bottom + gap;
        int y = above >= 0 ? above
            : below + bar.Height <= canvas.Height ? below
            : 0;

        return new Point(x, y);
    }
}
