using System.Drawing;
using System.Windows.Forms;
using CincoVertice.Common.Ui.Win.Controls.Rtf;
using CincoVertice.MyTools.Ui.RegexTester.Models;
using CincoVertice.MyTools.Ui.RegexTester.Presenters;
using CincoVertice.MyTools.Ui.RegexTester.Services;
using CincoVertice.MyTools.Ui.Win.RegexTester;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.RegexTester;

/// <summary>The form with its presenter, as the action opens it, shown off the screen.</summary>
public sealed class RegexTesterFormTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "RegexTesterFormTests_" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private RegexTesterForm Open(RegexInputModel saved)
    {
        var store = new JsonFileRegexTesterSettingsStore(Path.Combine(_folder, "regextester.json"));
        store.Save(saved);

        var form = new RegexTesterForm
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-5000, 100),
            ShowInTaskbar = false,
        };

        new RegexTesterPresenter(form, store).Start();
        form.Show();
        Application.DoEvents();

        return form;
    }

    private static Color BackColorAt(RegexTesterForm form, int index)
    {
        form.Sample.Select(index, 1);

        return form.Sample.SelectionBackColor;
    }

    [Fact]
    public void Open_ShowsWhatWasSaved_ColorsTheMatchesAndGroups_AndListsThem()
    {
        // Act: "a1" and "b2", the digit a group of each
        using RegexTesterForm form = Open(new RegexInputModel(@"\w(\d)", "a1 b2", "<$1>"));

        // Assert
        Assert.Equal(@"\w(\d)", form.Input.Pattern);
        Assert.Equal("a1 b2", form.Sample.Text);
        Assert.Equal(
            [
                RegexTesterForm.ColorOf(new RegexHighlightModel(0, 1, RegexHighlightKind.Match)).ToArgb(),
                RegexTesterForm.ColorOf(new RegexHighlightModel(0, 1, RegexHighlightKind.Group, 1)).ToArgb(),
                form.Sample.BackColor.ToArgb(),
                RegexTesterForm.ColorOf(new RegexHighlightModel(0, 1, RegexHighlightKind.OtherMatch)).ToArgb(),
            ],
            Enumerable.Range(0, 4).Select(i => BackColorAt(form, i).ToArgb()));
        Assert.Equal(
            ["Match 1", "  Group 1", "Match 2", "  Group 1"],
            form.Matches.Items.Cast<ListViewItem>().Select(item => item.Text));
    }

    [Fact]
    public void ChoosingARow_SelectsItsPartOfTheText()
    {
        // Arrange
        using RegexTesterForm form = Open(new RegexInputModel(@"\d+", "ab 123 cd"));
        form.Sample.Select(0, 0);

        // Act
        form.Matches.Items[0].Selected = true;
        Application.DoEvents();

        // Assert
        Assert.Equal((3, 3), (form.Sample.SelectionStart, form.Sample.SelectionLength));
    }

    [Fact]
    public void AddMenu_WritesThePartAroundWhatsSelectedInThePattern_AndRunsIt()
    {
        // Arrange: "b" selected in the pattern
        using RegexTesterForm form = Open(new RegexInputModel("ab", "abc ab"));
        form.Pattern.Select(1, 1);
        ToolStripItem endsWith = form.Pieces.Items.Cast<ToolStripItem>().Single(item => item.Text == "Ends with…");

        // Act
        endsWith.PerformClick();
        Thread.Sleep(400);
        Application.DoEvents();

        // Assert: only the "ab" at the end matches
        Assert.Equal("ab$", form.Input.Pattern);
        Assert.Equal(["Match 1"], form.Matches.Items.Cast<ListViewItem>().Select(item => item.Text));
        Assert.Equal("at 4, 2 long", form.Matches.Items[0].SubItems[2].Text);
    }

    [Fact]
    public void AddMenu_HasEveryPart_InItsSubmenu()
    {
        // Arrange
        using RegexTesterForm form = Open(new RegexInputModel("", ""));

        // Act
        IEnumerable<string> titles = form.Pieces.Items.OfType<ToolStripMenuItem>()
            .SelectMany(item => item.HasDropDownItems
                ? item.DropDownItems.OfType<ToolStripMenuItem>().Select(inner => inner.Text ?? "")
                : [item.Text ?? ""]);

        // Assert
        Assert.Equal(RegexPieces.All.Select(piece => piece.Title), titles);
    }

    [Fact]
    public void ExamplesMenu_OnAnEmptyText_ShowsTheExampleWithItsSample()
    {
        // Arrange
        using RegexTesterForm form = Open(new RegexInputModel("", ""));
        ToolStripMenuItem email = form.Examples.Items.OfType<ToolStripMenuItem>()
            .SelectMany(group => group.DropDownItems.OfType<ToolStripMenuItem>())
            .Single(item => item.Text == "Email address");

        // Act
        email.PerformClick();
        Application.DoEvents();

        // Assert
        RegexExampleModel example = RegexExamples.All.Single(e => e.Title == "Email address");
        Assert.Equal((example.Pattern, example.Sample), (form.Input.Pattern, form.Sample.Text));
        Assert.Equal(["Match 1", "Match 2"], form.Matches.Items.Cast<ListViewItem>().Select(item => item.Text));
    }

    [Fact]
    public void QuickReference_IsATab_WithEveryRow_AsWideAsTheTab_AndWritingAReplacementLeavesIt()
    {
        // Arrange
        using RegexTesterForm form = Open(new RegexInputModel("a", "abc"));
        ListView list = form.Reference;
        Assert.False(list.Visible);

        // Act
        form.Tabs.SelectedIndex = 3;
        form.Replacement.Text = "x";
        Thread.Sleep(400);
        Application.DoEvents();

        // Assert
        Assert.Equal("Quick reference", form.Tabs.SelectedTab?.Text);
        Assert.True(list.Visible);
        Assert.Equal(list.ClientSize.Width, list.Columns[0].Width + list.Columns[1].Width);
        Assert.Equal(
            RegexReference.All.Select(row => (row.Pattern, row.Description)),
            list.Items.Cast<ListViewItem>().Select(item => (item.Text, item.SubItems[1].Text)));
    }

    [Fact]
    public void WritingAReplacement_ShowsTheResultAsTallAsTheText_WithEachReplacedPartColored()
    {
        // Arrange
        using RegexTesterForm form = Open(new RegexInputModel(@"\d", "a1 b2", ""));
        Assert.Equal("Matches", form.Tabs.SelectedTab?.Text);
        Assert.False(form.Result.Copy.Enabled);

        // Act
        form.Replacement.Focus();
        form.Replacement.Text = "<$0>";
        form.Replacement.Select(2, 0);
        Thread.Sleep(400);
        Application.DoEvents();

        // Assert
        CodeTextControl box = form.Result.Box;
        Assert.Equal("Result", form.Tabs.SelectedTab?.Text);
        Assert.Equal((true, 2, 0), (form.Replacement.Focused, form.Replacement.SelectionStart, form.Replacement.SelectionLength));
        Assert.Equal("a<1> b<2>", box.Text);
        Assert.True(form.Result.Copy.Enabled);
        Assert.True(box.Visible && box.Height > form.Sample.Height * 0.85, $"{box.Height} of {form.Sample.Height}");
        Assert.Equal(
            [
                box.BackColor.ToArgb(),
                RegexTesterForm.ColorOf(new RegexHighlightModel(0, 1, RegexHighlightKind.Match)).ToArgb(),
                RegexTesterForm.ColorOf(new RegexHighlightModel(0, 1, RegexHighlightKind.OtherMatch)).ToArgb(),
            ],
            new[] { 0, 1, 6 }.Select(i =>
            {
                box.Select(i, 1);

                return box.SelectionBackColor.ToArgb();
            }));
    }

    [Fact]
    public void ChangingTheReplacement_KeepsWhereALongResultIsScrolledTo()
    {
        // Arrange: scrolled to line 200 of 500
        string text = string.Join('\n', Enumerable.Range(1, 500).Select(i => $"line {i}"));
        using RegexTesterForm form = Open(new RegexInputModel("line", text, "row"));
        form.Tabs.SelectedIndex = 1;
        CodeTextControl box = form.Result.Box;
        box.Select(box.TextLength, 0);
        box.ScrollToCaret();
        box.Select(box.GetFirstCharIndexFromLine(200), 0);
        box.ScrollToCaret();
        int before = FirstLineOf(box);

        // Act
        form.Replacement.Text = "longer row";
        Thread.Sleep(400);
        Application.DoEvents();

        // Assert
        Assert.StartsWith("longer row 1\n", box.Text);
        Assert.True(before > 100);
        Assert.InRange(FirstLineOf(box), before - 1, before + 1);
    }

    private static int FirstLineOf(CodeTextControl box) =>
        box.GetLineFromCharIndex(box.GetCharIndexFromPosition(Point.Empty));

    [Fact]
    public void Window_OpensWithTheSizeAndTheDividerItWasClosedWith()
    {
        // Arrange
        RegexTesterForm first = Open(new RegexInputModel("a", "abc"));
        first.Size = new Size(840, 560);
        first.Divider.SplitterDistance = 300;
        first.Close();

        // Act: Open saves the input again, which keeps the window
        using RegexTesterForm second = Open(new RegexInputModel("a", "abc"));

        // Assert
        Assert.Equal(new Size(840, 560), second.Size);
        Assert.InRange(second.Divider.SplitterDistance, 299, 301);
    }

    [Fact]
    public void InWords_TellsThePattern_AndAClickedLineSelectsItsPart_AndWritingAReplacementLeavesTheTab()
    {
        // Arrange
        using RegexTesterForm form = Open(new RegexInputModel(@"a(\d)", "a1", ""));
        form.Tabs.SelectedIndex = 2;

        // Act
        form.Replacement.Text = "<$1>";
        Thread.Sleep(400);
        Application.DoEvents();
        RegexExplanationModel? line = form.ExplanationAt(form.Words.Text.IndexOf("kept as", StringComparison.Ordinal));
        form.SelectPart(line!.IsReplacement, line.Start, line.Length);

        // Assert
        Assert.Equal("In words", form.Tabs.SelectedTab?.Text);
        Assert.Contains("2.  (\\d)   group 1, kept as $1: a digit\n", form.Words.Text);
        Assert.Contains("2.  $1   what group 1 matched\n", form.Words.Text);
        Assert.Equal(@"(\d)", form.Pattern.SelectedText);
    }

    [Theory]
    [InlineData(Keys.D1, 0)]
    [InlineData(Keys.D2, 1)]
    [InlineData(Keys.D3, 2)]
    [InlineData(Keys.NumPad4, 3)]
    [InlineData(Keys.D5, 1)]
    public void CtrlAndANumber_ChoosesThatTab_FromTheTextToo_AndTypingGoesOnWhereItWas(Keys key, int expected)
    {
        // Arrange
        using RegexTesterForm form = Open(new RegexInputModel("a", "abc"));
        form.Tabs.SelectedIndex = expected == 1 && key == Keys.D5 ? 1 : (expected + 1) % 4;
        form.Sample.Focus();
        form.Sample.Select(1, 1);

        // Act: as Windows sends it to the box with the focus, which asks its form
        var message = Message.Create(form.Sample.Handle, 0x100, (nint)key, 0);
        ModifiedKey(form.Sample, ref message, Keys.Control | key);

        // Assert
        Assert.Equal(expected, form.Tabs.SelectedIndex);
        Assert.True(form.Sample.Focused);
        Assert.Equal((1, 1), (form.Sample.SelectionStart, form.Sample.SelectionLength));
        Assert.Equal([0, 1, 2, 3], form.Tabs.TabPages.Cast<TabPage>().Select(page => page.ImageIndex));
        Assert.Equal(4, form.Tabs.ImageList!.Images.Count);
    }

    // Control.ProcessCmdKey is protected
    private static void ModifiedKey(Control box, ref Message message, Keys keys)
    {
        object[] arguments = [message, keys];

        typeof(Control)
            .GetMethod("ProcessCmdKey", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(box, arguments);
    }

    [Fact]
    public void CopyButtons_AskForTheirOwnBox_AndAreOffWhileItsEmpty()
    {
        // Arrange: another form without a presenter, so nothing goes to the clipboard
        using RegexTesterForm opened = Open(new RegexInputModel("a", "abc", ""));
        using var form = new RegexTesterForm { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, 100) };
        var asked = new List<bool>();
        form.CopyInputRequested += (_, isReplacement) => asked.Add(isReplacement);
        form.ShowInput(new RegexInputModel("a", "abc", "b"));
        form.Show();

        // Act
        form.CopyInput.Pattern.PerformClick();
        form.CopyInput.Replacement.PerformClick();

        // Assert
        Assert.Equal([false, true], asked);
        Assert.Equal((true, false), (opened.CopyInput.Pattern.Enabled, opened.CopyInput.Replacement.Enabled));
    }

    [Fact]
    public void DraggingTheDivider_SavesItAtOnce_ButNotLayingOutTheWindow()
    {
        // Arrange
        var store = new JsonFileRegexTesterSettingsStore(Path.Combine(_folder, "regextester.json"));
        using RegexTesterForm form = Open(new RegexInputModel("a", "abc"));
        form.Width += 50;
        RegexWindowModel? before = store.LoadWindow();

        // Act: as a drag does, telling where it goes, then moving it
        form.Divider.OnSplitterMoving(new SplitterCancelEventArgs(300, 10, 300, 0));
        form.Divider.SplitterDistance = 300;

        // Assert
        Assert.Null(before);
        Assert.Equal(300, Math.Round(store.LoadWindow()!.TextPart * form.Divider.Width));
    }

    [Theory]
    [InlineData(1, 6)]
    [InlineData(2, 7)]
    public void GroupColors_ComeAgainAfterTheLast(int group, int sameAs)
    {
        Assert.Equal(
            RegexTesterForm.ColorOf(new RegexHighlightModel(0, 1, RegexHighlightKind.Group, group)),
            RegexTesterForm.ColorOf(new RegexHighlightModel(0, 1, RegexHighlightKind.Group, sameAs)));
    }
}
