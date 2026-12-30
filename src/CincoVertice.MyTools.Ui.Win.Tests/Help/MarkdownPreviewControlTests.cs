using System.Drawing;
using System.Windows.Forms;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Win.Help;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Help;

/// <summary>A formatted page's tables as wide as the box, whatever size its text is drawn at.</summary>
public sealed class MarkdownPreviewControlTests
{
    private const string LongText =
        "Brings to the front the window whose title has the text in it, restored when it was minimized before, "
        + "and says whether there was one to bring, among the windows that the user can switch to.";

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(-3)]
    public void CtrlAndTheWheel_ZoomThePage_ItsTableStillAsWideAsTheBox(int notches)
    {
        // Arrange
        using Form form = Shown(out MarkdownPreviewControl page);

        // Act
        for (int i = 0; i < Math.Abs(notches); i++)
        {
            Wheel(page, 120 * Math.Sign(notches));
        }

        // Assert
        Assert.Equal(notches > 0, page.ZoomFactor > 1);
        Assert.Equal(page.Zoom, page.ZoomFactor, 0.01f);
        AssertTableFits(page);
    }

    [Fact]
    public void ATouchpadsSmallTurns_ZoomAStepOnlyOnceTheyMakeANotch()
    {
        // Arrange
        using Form form = Shown(out MarkdownPreviewControl page);

        // Act
        Wheel(page, 60);
        float half = page.Zoom;
        Wheel(page, 60);

        // Assert
        Assert.Equal(1, half);
        Assert.Equal(1.1f, page.Zoom, 0.001f);
    }

    [Theory]
    [InlineData(0.8)]
    [InlineData(1.25)]
    public void ThePage_FitsTheBox_WhenRichEditDrawsAtAnotherScalingThanWinFormsSays(double ratio)
    {
        // Arrange: WinForms' scaling, wrong for what RichEdit draws at, as between monitors
        var page = new PageAtAnotherScaling(ratio);
        using Form form = Shown(page);

        // Act
        page.LayOutAgain();

        // Assert
        AssertTableFits(page);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(6)]
    [InlineData(40)]
    public void TheWidthChanged_WhereTheScrollBarComesAndGoes_LaysThePageOutOnce_WithoutHanging(int paragraphs)
    {
        // Arrange: on a thread of its own, left behind should it hang
        Exception? failure = null;
        int width = 0;
        var thread = new Thread(() =>
        {
            try
            {
                using Form form = Shown(out MarkdownPreviewControl page);
                page.ShowDocument(MarkdownParser.Parse(string.Join("\n\n", Enumerable.Range(0, paragraphs)
                    .Select(i => $"## Heading {i}\n\nSome words that wrap in a narrow box, and [a link](a.md)."))));

                // Act
                for (width = 900; width >= 150; width -= 25)
                {
                    form.ClientSize = new Size(width, 500);

                    // Assert: every mark taken out, so each link is where its words are
                    Assert.True(page.IsLaidOutAtWidth && page.ReadOnly);
                    Assert.Equal(paragraphs, page.Links.Count);
                    page.Select(page.Links[^1].Start, page.Links[^1].Length);
                    Assert.Equal("a link", page.SelectedText);
                }
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        })
        {
            IsBackground = true,
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), $"It hung at a width of {width}.");
        Assert.Null(failure);
    }

    // The words of the last column reach nearly to the box's right edge, and none past it
    private static void AssertTableFits(MarkdownPreviewControl page)
    {
        int right = Enumerable.Range(0, page.TextLength).Max(index => page.GetPositionFromCharIndex(index).X);

        Assert.InRange(right, page.ClientSize.Width * 3 / 4, page.ClientSize.Width);
    }

    private static void Wheel(MarkdownPreviewControl page, int delta)
    {
        const uint WM_MOUSEWHEEL = 0x020A;
        const int MK_CONTROL = 0x0008;

        _ = User32.SendMessage(page.Handle, WM_MOUSEWHEEL, (nint)((delta << 16) | MK_CONTROL), 0);
    }

    private static Form Shown(out MarkdownPreviewControl page) => Shown(page = new MarkdownPreviewControl());

    private static Form Shown(MarkdownPreviewControl page)
    {
        var form = new Form
        {
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-5000, 100),
            ClientSize = new Size(900, 500),
        };
        page.Dock = DockStyle.Fill;
        form.Controls.Add(page);
        form.Show();
        page.ShowDocument(MarkdownParser.Parse(
            $"| Function | Returns |\n| --- | --- |\n| `window.activate(title)` | {LongText} |\n| `b` | {LongText} |"));

        return form;
    }

    private sealed class PageAtAnotherScaling(double ratio) : MarkdownPreviewControl
    {
        protected override int ExpectedDpi => (int)(DeviceDpi * ratio);
    }
}
