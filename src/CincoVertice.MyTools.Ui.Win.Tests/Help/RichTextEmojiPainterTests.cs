using System.Drawing;
using System.Windows.Forms;
using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Win.Help;
using CincoVertice.MyTools.Ui.Win.Notes;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Help;

/// <summary>
///     Emoji painted in color over RichEdit's black and white ones, in the notes' editor and the preview: read back
///     from the screen, so the boxes are shown on it, in front.
/// </summary>
[Trait("Category", "Desktop")]
[Collection(KeyboardFocusCollection.Name)]
public sealed class RichTextEmojiPainterTests
{
    // A pixel this far from grey is colored. ClearType gives letters colored edges: patches of them as far as an
    // emoji's pale colors, none as far as the text's check
    private const int Colorful = 60;
    private const int TextColorful = 90;

    [Fact]
    public void TheNotesEditor_DrawsEmojiInColor_AndTextAsBefore()
    {
        // Arrange
        const string text = "Pack the 🍉 and sunscreen";
        using Form form = ShownForm(out NoteTextControl box);

        // Act
        box.SetNote(text, 0);
        box.SetStyles([]);
        Settle(form);

        // Assert
        Assert.True(ColorfulPixels(box, text.IndexOf("🍉", StringComparison.Ordinal), 2) > 10);
        Assert.Equal(0, ColorfulPixels(box, text.IndexOf("sun", StringComparison.Ordinal), 3, TextColorful));
        Assert.Equal(text, box.Text);
    }

    [Fact]
    public void AnEmojiInAHeading_IsAsLargeAsTheHeading()
    {
        // Arrange
        const string text = "# Trip 🏖\nPlain 🏖";
        using Form form = ShownForm(out NoteTextControl box);
        box.SetNote(text, 0);

        // Act
        box.SetStyles([new NoteSpanModel(0, text.IndexOf('\n'), NoteSpanKind.Heading1)]);
        Settle(form);

        // Assert
        int inHeading = ColoredHeight(box, text.IndexOf("🏖", StringComparison.Ordinal));
        int inText = ColoredHeight(box, text.LastIndexOf("🏖", StringComparison.Ordinal));
        Assert.True(inText > 8);
        Assert.True(inHeading > inText * 4 / 3, $"{inHeading} pixels high in the heading, {inText} in the text");
    }

    [Fact]
    public void ASelectedEmoji_StaysSelected_OnTheSelectionsColor()
    {
        // Arrange
        const string text = "Snacks 🍪 for later";
        using Form form = ShownForm(out NoteTextControl box);
        box.SetNote(text, 0);
        box.SetStyles([]);
        int start = text.IndexOf("Snacks", StringComparison.Ordinal);

        // Act: RichEdit draws a selection itself, with no paint
        box.Select(start, 12);
        Wait();

        // Assert
        Assert.Equal((start, 12), (box.SelectionStart, box.SelectionLength));
        Rectangle cell = CellOf(box, text.IndexOf("🍪", StringComparison.Ordinal), 2);
        using Bitmap shot = Shot(box, cell);
        Color selected = Shot(box, CellOf(box, start, 1)).GetPixel(0, 0);
        Assert.Equal(selected.ToArgb(), shot.GetPixel(0, 0).ToArgb());
        Assert.True(Count(shot, selected) > 10);
    }

    [Fact]
    public void TypingOnTheLine_KeepsItsEmojiInColor()
    {
        // Arrange
        const string text = "Snacks 🍪 for";
        using Form form = ShownForm(out NoteTextControl box);
        box.SetNote(text, text.Length);
        box.SetStyles([]);
        Settle(form);

        // Act: RichEdit draws what's typed itself, with no paint
        box.Focus();
        SendKeys.SendWait(" later");
        Wait();

        // Assert
        Assert.Equal(text + " later", box.Text);
        Assert.True(ColorfulPixels(box, text.IndexOf("🍪", StringComparison.Ordinal), 2) > 10);
    }

    [Fact]
    public void ThePreview_DrawsEmojiInColor()
    {
        // Arrange
        using var form = new Form
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(100, 100),
            ClientSize = new Size(500, 200),
            TopMost = true,
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
        };
        using var preview = new MarkdownPreviewControl { Dock = DockStyle.Fill };
        form.Controls.Add(preview);
        form.Show();

        // Act
        preview.ShowDocument(MarkdownParser.Parse("# Beach 🏖\n\nPack the 🍉, **and 😀**"));
        Settle(form);

        // Assert
        string shown = preview.Text;
        Assert.True(ColorfulPixels(preview, shown.IndexOf("🏖", StringComparison.Ordinal), 2) > 10);
        Assert.True(ColorfulPixels(preview, shown.IndexOf("🍉", StringComparison.Ordinal), 2) > 10);
        Assert.True(ColorfulPixels(preview, shown.IndexOf("😀", StringComparison.Ordinal), 2) > 10);
        Assert.Equal(0, ColorfulPixels(preview, shown.IndexOf("Pack", StringComparison.Ordinal), 4, TextColorful));
    }

    private static Form ShownForm(out NoteTextControl box)
    {
        var form = new Form
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(100, 100),
            ClientSize = new Size(500, 200),
            TopMost = true,
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
        };
        box = new NoteTextControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11f) };
        form.Controls.Add(box);
        form.Show();

        return form;
    }

    private static void Settle(Form form)
    {
        form.Refresh();
        Wait();
    }

    private static void Wait()
    {
        for (int i = 0; i < 10; i++)
        {
            Application.DoEvents();
            Thread.Sleep(20);
        }
    }

    // The characters' cell, as RichEdit placed them, a line high
    private static Rectangle CellOf(RichTextBox box, int index, int length)
    {
        Point at = box.GetPositionFromCharIndex(index);
        Point end = box.GetPositionFromCharIndex(index + length);
        int nextLine = box.GetFirstCharIndexFromLine(box.GetLineFromCharIndex(index) + 1);
        int height = box.GetPositionFromCharIndex(nextLine).Y - at.Y;

        return new Rectangle(at.X, at.Y, Math.Max(1, end.X - at.X), height > 0 ? height : box.Font.Height);
    }

    private static int ColorfulPixels(RichTextBox box, int index, int length, int colorful = Colorful)
    {
        using Bitmap shot = Shot(box, CellOf(box, index, length));

        return Count(shot, colorful: colorful);
    }

    // How many rows of the emoji's cell have colored pixels, from the first to the last
    private static int ColoredHeight(RichTextBox box, int index)
    {
        using Bitmap shot = Shot(box, CellOf(box, index, 2));
        List<int> rows = [];

        for (int y = 0; y < shot.Height; y++)
        {
            for (int x = 0; x < shot.Width; x++)
            {
                if (IsColored(shot.GetPixel(x, y)))
                {
                    rows.Add(y);

                    break;
                }
            }
        }

        return rows.Count == 0 ? 0 : rows[^1] - rows[0] + 1;
    }

    private static bool IsColored(Color pixel, int colorful = Colorful) =>
        Math.Max(pixel.R, Math.Max(pixel.G, pixel.B)) - Math.Min(pixel.R, Math.Min(pixel.G, pixel.B)) >= colorful;

    private static Bitmap Shot(Control box, Rectangle area)
    {
        var shot = new Bitmap(area.Width, area.Height);
        using Graphics graphics = Graphics.FromImage(shot);
        graphics.CopyFromScreen(box.PointToScreen(area.Location), Point.Empty, area.Size);

        return shot;
    }

    // The colored pixels inside a patch of them, 3 by 3; none of the background's color
    private static int Count(Bitmap shot, Color? background = null, int colorful = Colorful)
    {
        bool[,] colored = new bool[shot.Width, shot.Height];

        for (int y = 0; y < shot.Height; y++)
        {
            for (int x = 0; x < shot.Width; x++)
            {
                Color pixel = shot.GetPixel(x, y);
                colored[x, y] = IsColored(pixel, colorful) && pixel.ToArgb() != background?.ToArgb();
            }
        }

        int count = 0;

        for (int y = 1; y < shot.Height - 1; y++)
        {
            for (int x = 1; x < shot.Width - 1; x++)
            {
                bool isPatch = true;

                for (int dy = -1; dy <= 1 && isPatch; dy++)
                {
                    for (int dx = -1; dx <= 1 && isPatch; dx++)
                    {
                        isPatch = colored[x + dx, y + dy];
                    }
                }

                count += isPatch ? 1 : 0;
            }
        }

        return count;
    }
}
