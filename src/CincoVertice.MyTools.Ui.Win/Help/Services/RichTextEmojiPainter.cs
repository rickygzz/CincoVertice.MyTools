using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Enums;
using CincoVertice.Common.WinApi.Libs.Structs;
using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Win.Help.Models;
using CincoVertice.MyTools.Ui.Win.Snipping.Services;

namespace CincoVertice.MyTools.Ui.Win.Help.Services;

/// <summary>
///     Paints a RichTextBox's emoji in color over the black and white ones RichEdit draws (GDI has no color fonts),
///     only inside the area Windows repaints: drawn again over themselves, their smoothed edges would grow darker.
///     Each is placed on the ink of RichEdit's own, over the color around it, both read from what RichEdit painted:
///     so it sits on its text whatever space a paragraph has, and matches a selection, a find mark or a code box with
///     nothing to know of them. Its box calls <see cref="Paint" /> around WM_PAINT, <see cref="Forget" /> when its
///     text changes and <see cref="InvalidateShown" /> when its selection does; it finds its emoji, in its own
///     positions (<see cref="InText" /> when they're its Text's indexes), and gives each one's size in points.
/// </summary>
public sealed class RichTextEmojiPainter(
    RichTextBox box,
    Func<IReadOnlyList<RichTextEmojiModel>> find,
    Func<int, float> pointsAt)
{
    public const int WM_PAINT = 0x000F;

    // A picture of ColorEmojiRenderer this many times the font's size draws the emoji as large as the text's letters
    private const float SquarePerEm = 1.3f;

    // How far, per channel, a pixel may be from a color and still be it: smoothing and ClearType stay within it
    private const int Tolerance = 24;

    private IReadOnlyList<RichTextEmojiModel>? _emoji;

    /// <summary>The emoji of the box's text, found once per text.</summary>
    public IReadOnlyList<RichTextEmojiModel> Emoji => _emoji ??= find();

    /// <returns>The emoji of a text whose indexes are the box's positions: plain text, no tables.</returns>
    public static IReadOnlyList<RichTextEmojiModel> InText(string text) =>
        [.. EmojiText.Find(text).Select(emoji =>
            new RichTextEmojiModel(emoji.Start, emoji.Length, text.Substring(emoji.Start, emoji.Length)))];

    /// <summary>The text changed: its emoji are found again when next painted.</summary>
    public void Forget() => _emoji = null;

    /// <summary>
    ///     The emoji shown painted again: RichEdit draws a new selection and typed text itself, with no WM_PAINT, in
    ///     black and white over them. Call when the selection or the text changes.
    /// </summary>
    public void InvalidateShown()
    {
        if (!box.IsHandleCreated || box.TextLength == 0 || Emoji.Count == 0)
        {
            return;
        }

        (int first, int last) = ShownBetween(0, box.ClientSize.Height);

        foreach (RichTextEmojiModel emoji in Emoji)
        {
            if (emoji.Start > last)
            {
                break;
            }

            if (emoji.Start + emoji.Length > first)
            {
                box.Invalidate(PlaceOf(emoji).Area);
            }
        }
    }

    /// <summary>
    ///     RichTextBox's paint, then the emoji in color over it on the window; call from the box's WndProc for
    ///     WM_PAINT, with the box's own handling as <paramref name="paint" />.
    /// </summary>
    public void Paint(Action paint)
    {
        Rectangle painted = UpdateAreaOf(box);

        paint();

        if (!IsToPaint(painted))
        {
            return;
        }

        bool isCaretHidden = User32.HideCaret(box.Handle);

        try
        {
            using Graphics graphics = Graphics.FromHwnd(box.Handle);

            PaintEmoji(graphics, painted, areas => ReadWindow(graphics, areas));
        }
        finally
        {
            if (isCaretHidden)
            {
                _ = User32.ShowCaret(box.Handle);
            }
        }
    }

    /// <summary>The area Windows is about to repaint; read before RichTextBox paints, which empties it.</summary>
    public static Rectangle UpdateAreaOf(Control control) =>
        User32.GetUpdateRect(control.Handle, out RECT area, false)
            ? Rectangle.FromLTRB(area.Left, area.Top, area.Right, area.Bottom)
            : Rectangle.Empty;

    /// <summary>
    ///     The emoji in color over a picture of the box's client area as RichEdit drew it (WM_PRINTCLIENT), inside the
    ///     area painted: the box shows the picture once done, so nothing is seen half drawn.
    /// </summary>
    public void PaintOn(Bitmap canvas, Rectangle painted)
    {
        if (!IsToPaint(painted))
        {
            return;
        }

        using Graphics graphics = Graphics.FromImage(canvas);

        PaintEmoji(graphics, painted, areas => [.. areas.Select(area => CopyOf(canvas, area))]);
    }

    /// <summary>A copy of an area of a picture, as much of it as is inside; null when none is.</summary>
    internal static Bitmap? CopyOf(Bitmap canvas, Rectangle area)
    {
        Rectangle inside = Rectangle.Intersect(area, new Rectangle(Point.Empty, canvas.Size));

        return inside.Width <= 0 || inside.Height <= 0 || inside != area
            ? null
            : canvas.Clone(inside, PixelFormat.Format32bppRgb);
    }

    private bool IsToPaint(Rectangle painted) => !painted.IsEmpty && box.TextLength > 0 && Emoji.Count > 0;

    private static Bitmap?[] ReadWindow(Graphics window, IReadOnlyList<Rectangle> areas)
    {
        nint dc = window.GetHdc();

        try
        {
            return [.. areas.Select(area => Copy(dc, area))];
        }
        finally
        {
            window.ReleaseHdc(dc);
        }
    }

    private void PaintEmoji(Graphics graphics, Rectangle painted, Func<IReadOnlyList<Rectangle>, Bitmap?[]> read)
    {
        (int first, int last) = ShownBetween(painted.Top, painted.Bottom);
        List<(string Emoji, Place Place)> shown = [];

        foreach (RichTextEmojiModel emoji in Emoji)
        {
            if (emoji.Start + emoji.Length <= first)
            {
                continue;
            }

            if (emoji.Start > last)
            {
                break;
            }

            Place place = PlaceOf(emoji);

            if (place.Area.IntersectsWith(painted))
            {
                shown.Add((emoji.Emoji, place));
            }
        }

        if (shown.Count == 0)
        {
            return;
        }

        // Every place read first, as RichEdit painted it, before any emoji covers part of another's
        Ink?[] inks = InksOf(read, [.. shown.Select(item => item.Place)]);

        for (int i = 0; i < shown.Count; i++)
        {
            if (inks[i] is Ink ink)
            {
                Draw(graphics, shown[i].Emoji, shown[i].Place, ink, painted);
            }
        }
    }

    // RichEdit's emoji erased, row by row, then the emoji in color centered on its advance and on its ink; only inside
    // its place and the repaint
    private static void Draw(Graphics graphics, string emoji, Place place, Ink ink, Rectangle painted)
    {
        Rectangle area = place.Area;
        float size = place.Size;
        float middle = area.Top + ((ink.Top + ink.Bottom + 1) / 2f);
        var square = new RectangleF(place.Left + ((place.Advance - size) / 2), middle - (size / 2), size, size);

        graphics.SetClip(Rectangle.Intersect(area, painted));

        foreach (InkRow row in ink.Rows)
        {
            using var brush = new SolidBrush(Color.FromArgb(255, Color.FromArgb(row.Back)));
            graphics.FillRectangle(brush, area.Left + row.From, area.Top + row.Y, row.To - row.From, 1);
        }

        ColorEmojiRenderer.Draw(graphics, emoji, square);
    }

    // The characters from the start of the line at the top to the end of the one at the bottom
    private (int First, int Last) ShownBetween(int top, int bottom)
    {
        int first = box.GetCharIndexFromPosition(new Point(0, top));

        return (box.GetFirstCharIndexFromLine(box.GetLineFromCharIndex(first)),
            box.GetCharIndexFromPosition(new Point(box.ClientSize.Width, bottom)));
    }

    // Where RichEdit drew the emoji: from the top of its line to the next line, space above and below a paragraph
    // included; as wide as it moved the next character, with a quarter of its size more on each side, where its glyph
    // may spill over and where the color behind it is read
    private Place PlaceOf(RichTextEmojiModel emoji)
    {
        Point at = box.GetPositionFromCharIndex(emoji.Start);
        float em = pointsAt(emoji.Start) * box.DeviceDpi / 72f;
        float size = em * SquarePerEm;

        int end = emoji.Start + emoji.Length;
        Point next = end < box.TextLength ? box.GetPositionFromCharIndex(end) : Point.Empty;
        int width = next.Y == at.Y && next.X > at.X ? next.X - at.X : (int)Math.Ceiling(size);

        int nextLine = box.GetFirstCharIndexFromLine(box.GetLineFromCharIndex(emoji.Start) + 1);
        int below = nextLine > 0 ? box.GetPositionFromCharIndex(nextLine).Y : 0;
        int bottom = below > at.Y ? below : at.Y + (int)Math.Ceiling(size * 1.5f);

        int margin = Math.Max(2, (int)Math.Ceiling(size / 4));
        var area = Rectangle.FromLTRB(
            Math.Max(0, at.X - margin),
            at.Y,
            Math.Min(box.ClientSize.Width, at.X + width + margin),
            Math.Min(bottom, box.ClientSize.Height));

        return new Place(area, at.X, width, size);
    }

    private static Ink?[] InksOf(Func<IReadOnlyList<Rectangle>, Bitmap?[]> read, IReadOnlyList<Place> places)
    {
        Bitmap?[] copies = read([.. places.Select(place => place.Area)]);

        try
        {
            return [.. copies.Select((copy, i) => copy is null
                ? null
                : InkOf(copy, places[i].Left - places[i].Area.Left, places[i].Advance))];
        }
        finally
        {
            Array.ForEach(copies, copy => copy?.Dispose());
        }
    }

    /// <summary>A copy of an area of a window, from its device context; null when empty or not copied.</summary>
    internal static Bitmap? Copy(nint window, Rectangle area)
    {
        if (area.Width <= 0 || area.Height <= 0)
        {
            return null;
        }

        var copy = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb);
        bool isCopied;

        using (Graphics graphics = Graphics.FromImage(copy))
        {
            nint dc = graphics.GetHdc();

            try
            {
                isCopied = GDI32.BitBlt(dc, 0, 0, area.Width, area.Height, window, area.X, area.Y,
                    RasterOperationCode.SRCCOPY) != 0;
            }
            finally
            {
                graphics.ReleaseHdc(dc);
            }
        }

        if (!isCopied)
        {
            copy.Dispose();

            return null;
        }

        return copy;
    }

    /// <summary>
    ///     RichEdit's black and white emoji in a copy of its place, whose advance starts <paramref name="left" />
    ///     columns in: per row, the color behind it, found most beside the advance, and the columns of its ink, its
    ///     advance and as far as the ink goes on past either side. Null when no row has ink in the advance.
    /// </summary>
    private static Ink? InkOf(Bitmap copy, int left, int advance)
    {
        int width = copy.Width;
        int height = copy.Height;
        int[] pixels = new int[width * height];
        BitmapData data = copy.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly,
            PixelFormat.Format32bppRgb);

        try
        {
            for (int y = 0; y < height; y++)
            {
                Marshal.Copy(data.Scan0 + (y * data.Stride), pixels, y * width, width);
            }
        }
        finally
        {
            copy.UnlockBits(data);
        }

        int right = Math.Min(width, left + advance);
        List<InkRow> rows = [];

        for (int y = 0; y < height; y++)
        {
            Span<int> row = pixels.AsSpan(y * width, width);
            int back = BackOf(row, left, right);
            int first = -1;
            int last = -1;

            for (int x = left; x < right; x++)
            {
                if (!IsNear(row[x], back))
                {
                    first = first < 0 ? x : first;
                    last = x;
                }
            }

            if (first < 0)
            {
                continue;
            }

            // Ink that goes on past the advance, touching it, is the emoji's; a gap ends it before a neighbor's
            int from = left;
            int to = right;

            while (first == left && from > 0 && !IsNear(row[from - 1], back))
            {
                from--;
            }

            while (last == right - 1 && to < width && !IsNear(row[to], back))
            {
                to++;
            }

            rows.Add(new InkRow(y, from, to, back));
        }

        return rows.Count == 0 ? null : new Ink(rows[0].Y, rows[^1].Y, rows);
    }

    // The color found most in the row beside the advance, on both sides: the background, but where a neighbor's ink is
    private static int BackOf(Span<int> row, int left, int right)
    {
        Dictionary<int, int> counts = [];

        for (int x = 0; x < row.Length; x++)
        {
            if (x < left || x >= right)
            {
                counts[row[x]] = counts.GetValueOrDefault(row[x]) + 1;
            }
        }

        return counts.Count == 0 ? row[0] : counts.MaxBy(pair => pair.Value).Key;
    }

    /// <summary>Whether two pixels are the same color, but for smoothing and ClearType.</summary>
    internal static bool IsNear(int one, int other) =>
        Math.Abs(((one >> 16) & 0xFF) - ((other >> 16) & 0xFF)) <= Tolerance
        && Math.Abs(((one >> 8) & 0xFF) - ((other >> 8) & 0xFF)) <= Tolerance
        && Math.Abs((one & 0xFF) - (other & 0xFF)) <= Tolerance;

    // The area read and painted, wider than the emoji on both sides; where the emoji starts, how far it moves the
    // next character, and the size of its picture
    private readonly record struct Place(Rectangle Area, int Left, int Advance, float Size);

    // RichEdit's emoji in its place, from its top: its first and last rows of ink, and each row's ink to erase
    private readonly record struct Ink(int Top, int Bottom, IReadOnlyList<InkRow> Rows);

    // A row of ink, by its columns in the place, and the color behind it
    private readonly record struct InkRow(int Y, int From, int To, int Back);
}
