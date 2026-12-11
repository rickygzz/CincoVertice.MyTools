using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Win.Diagramming.Services;

/// <summary>
///     Draws the text alignment icons (lines of text, long and short, against the left, the middle or the right) at any
///     size, as <see cref="DiagramToolIcons"/> does, on whole pixels so they stay sharp.
/// </summary>
public static class DiagramAlignIcons
{
    private static readonly Color _ink = Color.FromArgb(50, 50, 50);

    // Each line's length on a 16 by 16 grid, top to bottom
    private static readonly float[] _lengths = [12, 8, 12, 7];

    /// <returns>A new square image; the caller disposes it.</returns>
    public static Bitmap Create(DiagramTextAlignment alignment, int size)
    {
        var icon = new Bitmap(size, size);

        using var graphics = Graphics.FromImage(icon);
        using var ink = new SolidBrush(_ink);
        float scale = size / 16f;
        int thickness = Math.Max(1, (int)Math.Round(1.5f * scale));

        for (int line = 0; line < _lengths.Length; line++)
        {
            float length = _lengths[line];
            float left = alignment switch
            {
                DiagramTextAlignment.Left => 2,
                DiagramTextAlignment.Right => 14 - length,
                _ => (16 - length) / 2,
            };
            int x = (int)Math.Round(left * scale);
            int y = (int)Math.Round((3 + line * 3.3f) * scale);
            graphics.FillRectangle(ink, x, y, (int)Math.Round(length * scale), thickness);
        }

        return icon;
    }
}
