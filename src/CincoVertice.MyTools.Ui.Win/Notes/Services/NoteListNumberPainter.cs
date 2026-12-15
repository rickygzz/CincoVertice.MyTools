using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Win.Help.Services;

namespace CincoVertice.MyTools.Ui.Win.Notes.Services;

/// <summary>
///     Paints a list's numbers as they show (<see cref="NoteListNumberModel" />: "b." over "2."), over what
///     RichEdit drew, only inside the area Windows repaints; the text keeps its numbers. The color behind them and
///     their baseline are read from what RichEdit painted, so a find mark or a taller line needs nothing of its own.
///     A number on a line the caret or the selection is on shows as written, so what's edited is what's seen. Its box
///     calls <see cref="PaintOver" /> after WM_PAINT and <see cref="InvalidateShown" /> when its selection or text
///     changes.
/// </summary>
public sealed class NoteListNumberPainter(
    RichTextBox box,
    Func<Font> font,
    Func<Color> color,
    Func<int, bool> showsWritten)
{
    private const TextFormatFlags Flags =
        TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    private IReadOnlyList<NoteListNumberModel> _numbers = [];

    // The text's length the numbers were found for: none is painted from numbers of another text
    private int _numbersLength = -1;

    // What shows of each visible number, where: its letter, or null where it shows as written
    private HashSet<(Rectangle Area, string? Shown)> _shown = [];

    /// <summary>The numbers to show otherwise, in the box's positions; what changes is repainted when set.</summary>
    public IReadOnlyList<NoteListNumberModel> Numbers
    {
        get => _numbers;
        set
        {
            _numbers = value;
            _numbersLength = box.TextLength;
            InvalidateShown();
        }
    }

    /// <summary>
    ///     Repaints only the numbers whose look or place changed since last asked: the caret left or reached their line,
    ///     or the lines moved, which RichEdit draws itself with no WM_PAINT. Repainting one shows its digits a moment
    ///     before its letter, so they blinked when all were repainted at every key.
    /// </summary>
    public void InvalidateShown()
    {
        // A text changed and not yet styled: its numbers come next
        if (box.TextLength != _numbersLength)
        {
            return;
        }

        HashSet<(Rectangle Area, string? Shown)> shown = Wanted();

        foreach ((Rectangle area, string? _) in shown.Except(_shown).Concat(_shown.Except(shown)))
        {
            box.Invalidate(area);
        }

        _shown = shown;
    }

    /// <summary>The view scrolled or was resized: the numbers moved with their lines, and nothing needs painting.</summary>
    public void Rebase()
    {
        if (box.TextLength == _numbersLength)
        {
            _shown = Wanted();
        }
    }

    private HashSet<(Rectangle Area, string? Shown)> Wanted()
    {
        if (!box.IsHandleCreated || _numbers.Count == 0 || box.TextLength == 0)
        {
            return [];
        }

        using Font font = PixelFont();

        return [.. Visible(0, box.ClientSize.Height)
            .Select(number => (DrawnArea(number, font), showsWritten(number.Start) ? null : number.Shown))];
    }

    /// <summary>The numbers over what RichTextBox just painted of this area.</summary>
    public void PaintOver(Rectangle painted)
    {
        if (painted.IsEmpty || _numbers.Count == 0 || box.TextLength == 0 || box.TextLength != _numbersLength)
        {
            return;
        }

        using Font shown = PixelFont();
        List<(NoteListNumberModel Number, Rectangle Area)> places = [];

        foreach (NoteListNumberModel number in Visible(painted.Top, painted.Bottom))
        {
            if (!showsWritten(number.Start) && DrawnArea(number, shown).IntersectsWith(painted))
            {
                places.Add((number, WrittenArea(number, shown)));
            }
        }

        if (places.Count == 0)
        {
            return;
        }

        bool isCaretHidden = User32.HideCaret(box.Handle);

        try
        {
            using Graphics graphics = Graphics.FromHwnd(box.Handle);

            // Every place read first, as RichEdit painted it
            (int Back, int InkBottom)?[] looks = LooksOf(graphics, [.. places.Select(place => place.Area)]);

            graphics.SetClip(painted);

            for (int i = 0; i < places.Count; i++)
            {
                if (looks[i] is (int back, int inkBottom))
                {
                    Color behind = Color.FromArgb(255, Color.FromArgb(back));

                    Draw(graphics, places[i].Number.Shown, places[i].Area, shown, behind, inkBottom);
                }
            }
        }
        finally
        {
            if (isCaretHidden)
            {
                _ = User32.ShowCaret(box.Handle);
            }
        }
    }

    // The written number covered with the color behind it, then the shown one on the same baseline: where it starts,
    // or ending where it ends when wider, into the indent, so it never runs into the text
    private void Draw(Graphics graphics, string text, Rectangle area, Font shown, Color back, int inkBottom)
    {
        using (var brush = new SolidBrush(back))
        {
            graphics.FillRectangle(brush, area);
        }

        FontFamily family = shown.FontFamily;
        float ascent = shown.Size * family.GetCellAscent(shown.Style) / family.GetEmHeight(shown.Style);
        int top = inkBottom >= 0 ? area.Top + inkBottom + 1 - (int)Math.Round(ascent) : area.Top;

        TextRenderer.DrawText(graphics, text, shown, new Point(LeftOf(text, area, shown), top), color(), back, Flags);
    }

    // The numbers on the lines from the top to the bottom, in client pixels
    private IEnumerable<NoteListNumberModel> Visible(int top, int bottom)
    {
        int topChar = box.GetCharIndexFromPosition(new Point(0, top));
        int first = box.GetFirstCharIndexFromLine(box.GetLineFromCharIndex(topChar));
        int last = box.GetCharIndexFromPosition(new Point(box.ClientSize.Width, bottom));

        return _numbers
            .SkipWhile(number => number.Start + number.Length <= first)
            .TakeWhile(number => number.Start <= last);
    }

    // Where RichEdit drew the number as written: up to the space after it, from the top of its row to the next row
    private Rectangle WrittenArea(NoteListNumberModel number, Font shown)
    {
        Point at = box.GetPositionFromCharIndex(number.Start);
        Point after = box.GetPositionFromCharIndex(Math.Min(number.Start + number.Length, box.TextLength - 1));
        int right = after.Y == at.Y && after.X > at.X
            ? after.X
            : at.X + TextRenderer.MeasureText(number.Shown, shown).Width;

        int nextRow = box.GetFirstCharIndexFromLine(box.GetLineFromCharIndex(number.Start) + 1);
        int below = nextRow > 0 ? box.GetPositionFromCharIndex(nextRow).Y : 0;
        int bottom = below > at.Y ? below : at.Y + shown.Height;

        return Rectangle.Intersect(Rectangle.FromLTRB(at.X, at.Y, right, bottom), box.ClientRectangle);
    }

    // As written and as shown
    private Rectangle DrawnArea(NoteListNumberModel number, Font shown)
    {
        Rectangle area = WrittenArea(number, shown);
        int left = LeftOf(number.Shown, area, shown);
        int width = TextRenderer.MeasureText(number.Shown, shown, Size.Empty, Flags).Width;

        return Rectangle.Union(area, new Rectangle(left, area.Top, width + 2, area.Height));
    }

    private static int LeftOf(string text, Rectangle area, Font shown)
    {
        int width = TextRenderer.MeasureText(text, shown, Size.Empty, Flags).Width;

        return width > area.Width ? Math.Max(0, area.Right - width) : area.Left;
    }

    // The marks' font in the box's pixels, as RichEdit sizes it for the box's monitor
    private Font PixelFont()
    {
        Font marks = font();

        return new Font(marks.FontFamily, marks.SizeInPoints * box.DeviceDpi / 72f, marks.Style, GraphicsUnit.Pixel);
    }

    // Per place, the color found most (the background) and the last row with ink (the digits' baseline); null when not
    // read
    private static (int Back, int InkBottom)?[] LooksOf(Graphics graphics, IReadOnlyList<Rectangle> areas)
    {
        List<Bitmap?> copies = [];
        nint window = graphics.GetHdc();

        try
        {
            copies.AddRange(areas.Select(area => RichTextEmojiPainter.Copy(window, area)));
        }
        finally
        {
            graphics.ReleaseHdc(window);
        }

        try
        {
            return [.. copies.Select(copy => copy is null ? ((int, int)?)null : LookOf(copy))];
        }
        finally
        {
            copies.ForEach(copy => copy?.Dispose());
        }
    }

    private static (int Back, int InkBottom) LookOf(Bitmap copy)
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

        int back = pixels.GroupBy(pixel => pixel).MaxBy(group => group.Count())!.Key;
        int inkBottom = -1;

        for (int y = height - 1; y >= 0 && inkBottom < 0; y--)
        {
            for (int x = 0; x < width; x++)
            {
                if (!RichTextEmojiPainter.IsNear(pixels[(y * width) + x], back))
                {
                    inkBottom = y;
                    break;
                }
            }
        }

        return (back, inkBottom);
    }
}
