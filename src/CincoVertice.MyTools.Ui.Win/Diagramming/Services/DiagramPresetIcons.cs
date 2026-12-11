using System.Drawing.Drawing2D;
using System.Drawing.Text;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Win.Diagramming.Services;

/// <summary>
///     Draws what a ready-made look gives a shape, for its menu item: a rounded box in its fill and border, with "Aa" in
///     its text color, at the size asked for so it's sharp at any scaling.
/// </summary>
public static class DiagramPresetIcons
{
    /// <returns>A new image; the caller disposes it.</returns>
    public static Bitmap Create(DiagramStylePresetModel preset, Size size)
    {
        var icon = new Bitmap(size.Width, size.Height);

        using var graphics = Graphics.FromImage(icon);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        float border = Math.Max(1, size.Height / 14f);
        var box = new RectangleF(border, border, size.Width - 2 * border - 1, size.Height - 2 * border - 1);
        float radius = size.Height / 4f;

        using GraphicsPath outline = Rounded(box, radius);
        using (var fill = new SolidBrush(preset.Fill.IsEmpty ? Color.White : preset.Fill))
        {
            graphics.FillPath(fill, outline);
        }

        using (var pen = new Pen(preset.Line, border))
        {
            graphics.DrawPath(pen, outline);
        }

        using var font = new Font("Segoe UI", size.Height * 0.45f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var ink = new SolidBrush(preset.TextColor);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.DrawString("Aa", font, ink, box, format);

        return icon;
    }

    private static GraphicsPath Rounded(RectangleF box, float radius)
    {
        float diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(box.Left, box.Top, diameter, diameter, 180, 90);
        path.AddArc(box.Right - diameter, box.Top, diameter, diameter, 270, 90);
        path.AddArc(box.Right - diameter, box.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(box.Left, box.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        return path;
    }
}
