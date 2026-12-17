using System.Drawing;
using System.Windows.Forms;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Structs;
using CincoVertice.MyTools.Ui.Notes.Services;
using CincoVertice.MyTools.Ui.Win.Notes;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Notes;

/// <summary>
///     Nested list numbers painted as letters over the notes' editor, but as written on the caret's line: read back from
///     the screen, so the box is shown on it, in front.
/// </summary>
[Trait("Category", "Desktop")]
[Collection(KeyboardFocusCollection.Name)]
public sealed class NoteListNumberPainterTests
{
    private const string Text = "1. Plan\n   1. Flights\n   2. Hotel\n2. Pack";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ANestedNumber_ShowsAsALetter_ButAsWrittenOnTheCaretsLine(bool isDark)
    {
        // Arrange
        using Form form = ShownForm(out NoteTextControl box);
        box.IsDark = isDark;
        box.SetNote(Text, 0);
        box.SetStyles(NoteMarkdown.Find(Text));
        Settle(form);
        Rectangle nested = CellOf(box, Text.IndexOf("1. Flights", StringComparison.Ordinal), 2);
        Rectangle outer = CellOf(box, Text.IndexOf("2. Pack", StringComparison.Ordinal), 2);
        using Bitmap letter = Shot(box, nested);
        using Bitmap outerBefore = Shot(box, outer);

        // Act
        box.Select(Text.IndexOf("Flights", StringComparison.Ordinal), 0);
        Wait();

        // Assert
        using Bitmap written = Shot(box, nested);
        using Bitmap outerAfter = Shot(box, outer);
        Assert.True(Inked(letter) > 5);
        Assert.True(Differing(letter, written) > 5);
        Assert.Equal(0, Differing(outerBefore, outerAfter));
        Assert.Equal(Text, box.Text);
    }

    [Fact]
    public void AWiderNumber_GoesIntoTheIndent_NeverOverItsText()
    {
        // Arrange: iii. is wider than 3.
        const string text = "1. A\n   1. B\n      1. C\n      2. D\n      3. Eee";
        using Form form = ShownForm(out NoteTextControl box);
        box.SetNote(text, 0);
        box.SetStyles(NoteMarkdown.Find(text));
        Settle(form);
        int eee = text.IndexOf("Eee", StringComparison.Ordinal);
        using Bitmap shown = Shot(box, CellOf(box, eee, 1));

        // Act
        box.Select(eee + 3, 0);
        Wait();

        // Assert
        using Bitmap written = Shot(box, CellOf(box, eee - 3, 2));
        using Bitmap textThen = Shot(box, CellOf(box, eee, 1));
        Assert.Equal(0, Differing(shown, textThen));
        Assert.True(Inked(written) > 5);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(21)]
    public void Typing_RepaintsOnlyItsLine_NotTheNumbersAround(int caret)
    {
        // Arrange: a full repaint at every key showed the digits a moment before the letters drawn over them
        using Form form = ShownForm(out NoteTextControl box);
        box.SetNote(Text, 0);
        box.SetStyles(NoteMarkdown.Find(Text));
        box.Select(caret, 0);
        Settle(form);
        Rectangle line = CellOf(box, caret - 1, 1);

        // Act: as the presenter does at every change
        box.SelectedText = "s";
        box.SetStyles(NoteMarkdown.Find(box.Text));

        // Assert
        _ = User32.GetUpdateRect(box.Handle, out RECT pending, false);
        Assert.Equal((line.Top, line.Bottom), (pending.Top, pending.Bottom));
    }

    [Fact]
    public void BackspaceJoiningLines_KeepsTheLettersOfTheLinesMoved()
    {
        // Arrange
        const string text = "Intro\nx\n1. A\n   1. B\n   2. C";
        using Form form = ShownForm(out NoteTextControl box);
        box.SetNote(text, 0);
        box.SetStyles(NoteMarkdown.Find(text));
        Settle(form);
        using Bitmap letter = Shot(box, CellOf(box, text.IndexOf("1. B", StringComparison.Ordinal), 2));
        box.Select(text.IndexOf('x'), 0);
        Wait();

        // Act: the key as RichEdit takes it, then the styles, as the presenter gives them
        _ = User32.SendMessage(box.Handle, User32.WM_KEYDOWN, (nint)Keys.Back, 0);
        box.SetStyles(NoteMarkdown.Find(box.Text));
        Wait();

        // Assert: the line moved up a row, still showing its letter
        Assert.Equal("Introx\n1. A\n   1. B\n   2. C", box.Text);
        using Bitmap moved = Shot(box, CellOf(box, box.Text.IndexOf("1. B", StringComparison.Ordinal), 2));
        Assert.Equal(0, Differing(letter, moved));
    }

    [Fact]
    public void HoldingBackspace_LeavesNoCaretsNorDeletedTextOnTheScreen()
    {
        // Arrange
        const string text = "1. Plan\n   1. Flights\n   2. Hotel\n   3. Pay";
        using Form form = ShownForm(out NoteTextControl box);
        box.SetNote(text, text.Length);
        box.SetStyles(NoteMarkdown.Find(text));
        form.Activate();
        box.Focus();
        Settle(form);

        // Act: each key as RichEdit takes it, then the styles, as the presenter gives them at every change
        for (int i = 0; i < "   3. Pay".Length; i++)
        {
            _ = User32.SendMessage(box.Handle, User32.WM_KEYDOWN, (nint)Keys.Back, 0);
            box.SetStyles(NoteMarkdown.Find(box.Text));
            Wait();
        }

        // Assert: the emptied last line holds nothing but the caret, at its start
        Assert.Equal("1. Plan\n   1. Flights\n   2. Hotel\n", box.Text);
        Rectangle row = CellOf(box, box.TextLength - 1, 1);
        Rectangle emptied = new(6, row.Bottom, box.ClientSize.Width - 6, row.Height);
        using Bitmap shot = Shot(box, emptied);
        Assert.Equal(0, Inked(shot));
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

    private static Bitmap Shot(Control box, Rectangle area)
    {
        var shot = new Bitmap(area.Width, area.Height);
        using Graphics graphics = Graphics.FromImage(shot);
        graphics.CopyFromScreen(box.PointToScreen(area.Location), Point.Empty, area.Size);

        return shot;
    }

    // Pixels not of the background, the color of the first
    private static int Inked(Bitmap shot)
    {
        int back = shot.GetPixel(0, 0).ToArgb();
        int count = 0;

        for (int y = 0; y < shot.Height; y++)
        {
            for (int x = 0; x < shot.Width; x++)
            {
                count += shot.GetPixel(x, y).ToArgb() != back ? 1 : 0;
            }
        }

        return count;
    }

    private static int Differing(Bitmap one, Bitmap other)
    {
        int count = 0;

        for (int y = 0; y < Math.Min(one.Height, other.Height); y++)
        {
            for (int x = 0; x < Math.Min(one.Width, other.Width); x++)
            {
                count += one.GetPixel(x, y).ToArgb() != other.GetPixel(x, y).ToArgb() ? 1 : 0;
            }
        }

        return count;
    }
}
