namespace CincoVertice.MyTools.Ui.Win.Diagramming.Services;

/// <summary>
///     The table window's toolbar icons, for <see cref="Behaviors.ToolbarIcons" />: a small grid with a plus where a row
///     or a column goes, or a minus beside the rows or columns, or its first row filled for the header. The icon font
///     has one table glyph only, and badges over it were too small to tell apart.
/// </summary>
public static class DiagramTableIcons
{
    /// <summary>Where the plus or the minus is, beside the grid.</summary>
    public enum Side
    {
        Top,
        Bottom,
        Left,
        Right,
    }

    /// <returns>A grid with a plus on that side, for a row or a column inserted there.</returns>
    public static Action<Graphics, Rectangle, Color> Insert(Side side) =>
        (graphics, area, color) => Draw(graphics, area, color, side, isPlus: true);

    /// <returns>A grid with a minus on that side: below for a row deleted, to the right for a column.</returns>
    public static Action<Graphics, Rectangle, Color> Delete(Side side) =>
        (graphics, area, color) => Draw(graphics, area, color, side, isPlus: false);

    /// <summary>A grid whose first row is filled.</summary>
    public static void Header(Graphics graphics, Rectangle area, Color color)
    {
        RectangleF grid = RectangleF.Inflate(area, -1, -2);

        using var brush = new SolidBrush(color);
        graphics.FillRectangle(brush, grid.X, grid.Y, grid.Width, grid.Height / 3);
        Grid(graphics, grid, color, 3);
    }

    private static void Draw(Graphics graphics, Rectangle area, Color color, Side side, bool isPlus)
    {
        float size = area.Width;
        float near = size * 0.4f;
        RectangleF inner = RectangleF.Inflate(area, -1, -1);

        // The grid takes the side away from the mark; the mark is centered in the rest
        (RectangleF grid, PointF mark) = side switch
        {
            Side.Top => (RectangleF.FromLTRB(inner.Left, area.Top + near, inner.Right, inner.Bottom),
                new PointF(area.Left + (size / 2), area.Top + (near / 2))),
            Side.Bottom => (RectangleF.FromLTRB(inner.Left, inner.Top, inner.Right, area.Bottom - near),
                new PointF(area.Left + (size / 2), area.Bottom - (near / 2))),
            Side.Left => (RectangleF.FromLTRB(area.Left + near, inner.Top, inner.Right, inner.Bottom),
                new PointF(area.Left + (near / 2), area.Top + (size / 2))),
            _ => (RectangleF.FromLTRB(inner.Left, inner.Top, area.Right - near, inner.Bottom),
                new PointF(area.Right - (near / 2), area.Top + (size / 2))),
        };

        Grid(graphics, grid, color, 2);

        float arm = size * 0.17f;

        using var pen = new Pen(color, Math.Max(1.5f, size / 9));
        graphics.DrawLine(pen, mark.X - arm, mark.Y, mark.X + arm, mark.Y);

        if (isPlus)
        {
            graphics.DrawLine(pen, mark.X, mark.Y - arm, mark.X, mark.Y + arm);
        }
    }

    // An outline with lines between its rows and columns, as many of each
    private static void Grid(Graphics graphics, RectangleF grid, Color color, int count)
    {
        using var pen = new Pen(color, Math.Max(1, grid.Width / 14));
        graphics.DrawRectangle(pen, grid.X, grid.Y, grid.Width, grid.Height);

        for (int line = 1; line < count; line++)
        {
            float x = grid.X + (grid.Width * line / count);
            float y = grid.Y + (grid.Height * line / count);

            graphics.DrawLine(pen, x, grid.Top, x, grid.Bottom);
            graphics.DrawLine(pen, grid.Left, y, grid.Right, y);
        }
    }
}
