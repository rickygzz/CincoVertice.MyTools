using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

/// <summary>
///     Draws a text over the video's picture, as the preview shows it and a save writes it: the same layout at any
///     size, since its place and line height are parts of the picture.
/// </summary>
public static class VideoTextRenderer
{
    private const string FontName = "Segoe UI Semibold";

    // The background's room around the text, and its corners, as parts of the font's size
    private const float PaddingX = 0.35f;
    private const float PaddingY = 0.12f;
    private const float Corner = 0.25f;

    /// <summary>Where the text's box is drawn over a picture drawn in this frame: whole inside it when it fits.</summary>
    public static RectangleF BoundsOf(VideoTextModel text, RectangleF frame)
    {
        using var font = FontOf(text, frame);

        return BoxOf(text, frame, font, Measure(text.Text, font));
    }

    /// <summary>Draws the text over a picture drawn in this frame.</summary>
    public static void Draw(Graphics graphics, VideoTextModel text, RectangleF frame)
    {
        if (text.Text.Length == 0 || frame.Width <= 0 || frame.Height <= 0)
        {
            return;
        }

        using var font = FontOf(text, frame);
        SizeF size = Measure(text.Text, font);
        RectangleF box = BoxOf(text, frame, font, size);
        GraphicsState state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoClip | StringFormatFlags.MeasureTrailingSpaces,
        };

        if (text.HasBackground)
        {
            using GraphicsPath path = RoundedBox(box, font.Size * Corner);
            using var background = new SolidBrush(Color.FromArgb(160, 0, 0, 0));
            graphics.FillPath(background, path);
        }
        else
        {
            // A shadow, so it reads over a picture of its own color
            float offset = Math.Max(1, font.Size * 0.06f);
            using var shadow = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
            graphics.DrawString(text.Text, font, shadow, Offset(box, offset), format);
        }

        using var ink = new SolidBrush(ColorOf(text.Color));
        graphics.DrawString(text.Text, font, ink, box, format);
        graphics.Restore(state);
    }

    /// <summary>The text alone on a transparent picture of the video's size, as a save lays it over the video.</summary>
    public static Bitmap Render(VideoTextModel text, Size size)
    {
        var image = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height), PixelFormat.Format32bppArgb);

        using (var graphics = Graphics.FromImage(image))
        {
            graphics.Clear(Color.Transparent);
            Draw(graphics, text, new RectangleF(0, 0, image.Width, image.Height));
        }

        return image;
    }

    /// <summary>The color #RRGGBB says; white for one it doesn't.</summary>
    public static Color ColorOf(string color)
    {
        try
        {
            Color parsed = ColorTranslator.FromHtml(color);

            return Color.FromArgb(255, parsed);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            return Color.White;
        }
    }

    // The font whose lines are as high as the text's size says, in pixels of the frame
    private static Font FontOf(VideoTextModel text, RectangleF frame)
    {
        using var family = new FontFamily(FontName);
        float lineToEm = family.GetLineSpacing(FontStyle.Regular) / (float)family.GetEmHeight(FontStyle.Regular);
        float line = (float)Math.Max(1, text.Size * frame.Height);

        return new Font(family, Math.Max(1, line / lineToEm), FontStyle.Regular, GraphicsUnit.Pixel);
    }

    private static SizeF Measure(string text, Font font)
    {
        using var image = new Bitmap(1, 1);
        using var graphics = Graphics.FromImage(image);
        graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            FormatFlags = StringFormatFlags.MeasureTrailingSpaces,
        };

        // An empty line still has its height
        SizeF size = graphics.MeasureString(text.Length == 0 ? " " : text, font, PointF.Empty, format);

        return new SizeF(size.Width, Math.Max(size.Height, font.GetHeight(graphics)));
    }

    private static RectangleF BoxOf(VideoTextModel text, RectangleF frame, Font font, SizeF size)
    {
        float width = size.Width + 2 * font.Size * PaddingX;
        float height = size.Height + 2 * font.Size * PaddingY;
        float left = frame.Left + (float)(text.X * frame.Width) - width / 2;
        float top = frame.Top + (float)(text.Y * frame.Height) - height / 2;

        // Inside the picture when it fits, else centered on it
        left = width <= frame.Width ? Math.Clamp(left, frame.Left, frame.Right - width) : frame.Left + (frame.Width - width) / 2;
        top = height <= frame.Height ? Math.Clamp(top, frame.Top, frame.Bottom - height) : frame.Top + (frame.Height - height) / 2;

        return new RectangleF(left, top, width, height);
    }

    private static RectangleF Offset(RectangleF box, float offset) =>
        new(box.X + offset, box.Y + offset, box.Width, box.Height);

    private static GraphicsPath RoundedBox(RectangleF box, float radius)
    {
        var path = new GraphicsPath();
        float diameter = Math.Min(2 * radius, Math.Min(box.Width, box.Height));

        if (diameter <= 0)
        {
            path.AddRectangle(box);

            return path;
        }

        path.AddArc(box.Left, box.Top, diameter, diameter, 180, 90);
        path.AddArc(box.Right - diameter, box.Top, diameter, diameter, 270, 90);
        path.AddArc(box.Right - diameter, box.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(box.Left, box.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        return path;
    }
}
