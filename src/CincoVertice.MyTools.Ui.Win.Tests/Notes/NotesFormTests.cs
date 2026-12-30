using System.Drawing;
using System.Windows.Forms;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Notes.Interfaces;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Presenters;
using CincoVertice.MyTools.Ui.Notes.Services;
using CincoVertice.MyTools.Ui.Snipping.Services;
using CincoVertice.MyTools.Ui.Win.Help;
using CincoVertice.MyTools.Ui.Win.Notes;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Notes;

/// <summary>The notes window on a folder of its own, shown for a moment out of sight.</summary>
public sealed class NotesFormTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"notes-{Guid.NewGuid():N}");
    private readonly MemorySettings _settings = new();

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private NotesForm Open()
    {
        var form = new NotesForm(isDark: false)
        {
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-5000, 100),
        };
        new NotesPresenter(form, new DiskNoteFiles(), _settings, _folder).Start();
        form.Show();
        Application.DoEvents();

        return form;
    }

    private static void Type(NoteTextControl editor, string text)
    {
        editor.Select(editor.TextLength, 0);
        editor.SelectedText = text;
    }

    private static Font FontAt(NoteTextControl editor, int index)
    {
        editor.Select(index, 1);

        return editor.SelectionFont!;
    }

    [Fact]
    public void Typing_AutosavesTheNote_InTheFolder()
    {
        // Arrange
        using NotesForm form = Open();

        // Act
        Type(form.EditorOf(0), "first line\nsecond");
        form.Autosave();

        // Assert
        Assert.Equal("first line\r\nsecond", File.ReadAllText(Path.Combine(_folder, "Note 1.md")));
        Assert.Contains("Saved", form.Status, StringComparison.Ordinal);
    }

    [Fact]
    public void AHeading_IsLargerAndBold_AndPlainAgainOnceItIsNoHeading()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);

        // Act
        Type(editor, "# Title\nplain");

        // Assert
        Font heading = FontAt(editor, 3);
        Assert.True(heading.Bold);
        Assert.True(heading.Size > editor.Font.Size * 1.5f, $"{heading.Size} against {editor.Font.Size}");
        Assert.Equal(editor.Font.Size, FontAt(editor, 9).Size);

        // Act: the # taken away
        editor.Select(0, 2);
        editor.SelectedText = string.Empty;

        // Assert
        Font plain = FontAt(editor, 1);
        Assert.False(plain.Bold);
        Assert.Equal(editor.Font.Size, plain.Size);
    }

    [Fact]
    public void Styles_AreNoStepOfUndo()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "**bold**");
        Type(editor, " more");

        // Act
        editor.UndoEdit();

        // Assert
        Assert.Equal("**bold**", editor.Text);

        // Act
        editor.UndoEdit();

        // Assert
        Assert.Equal(string.Empty, editor.Text);
    }

    [Fact]
    public void CtrlB_PutsStarsAroundTheSelection_KeepingItSelected()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "make this bold");
        editor.Select(10, 4);

        // Act
        editor.WrapSelection("**");

        // Assert
        Assert.Equal("make this **bold**", editor.Text);
        Assert.Equal("bold", editor.SelectedText);
        Assert.True(FontAt(editor, 12).Bold);
    }

    [Fact]
    public void CtrlN_AddsATab_AndClosingTheWindow_KeepsTheSession()
    {
        // Arrange
        using NotesForm form = Open();
        Type(form.EditorOf(0), "one");

        // Act
        Assert.True(form.PressKey(Keys.Control | Keys.N));
        Type(form.EditorOf(1), "two");
        form.Close();

        // Assert
        Assert.Equal(["Note 1", "Note 2"], form.TabTitles);
        NotesSettingsModel saved = Assert.IsType<NotesSettingsModel>(_settings.Saved);
        Assert.Equal(2, saved.Tabs.Count);
        Assert.Equal(1, saved.Shown);
        Assert.Equal("two", File.ReadAllText(Path.Combine(_folder, "Note 2.md")));
    }

    [Fact]
    public void TheNextWindow_OpensTheSameNotes()
    {
        // Arrange
        using (NotesForm first = Open())
        {
            Type(first.EditorOf(0), "# kept");
            first.Close();
        }

        // Act
        using NotesForm form = Open();

        // Assert
        Assert.Equal(["Note 1"], form.TabTitles);
        Assert.Equal("# kept", form.EditorOf(0).Text);
        Assert.True(FontAt(form.EditorOf(0), 3).Bold);
    }

    [Fact]
    public void Enter_InAList_StartsTheNextItem_AndCtrlEnter_TicksTheTask()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "- [ ] tent");

        // Act
        Assert.True(editor.ContinueList());
        Type(editor, "stove");
        editor.Select(2, 0);
        editor.ToggleTask();

        // Assert
        Assert.Equal("- [x] tent\n- [ ] stove", editor.Text);
        Assert.Equal(2, editor.SelectionStart);
    }

    [Fact]
    public void Tab_InAList_IndentsTheItem_ShiftTab_OutdentsIt_EachOneStepOfUndo()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "1. Plan\n2. ");
        var tab = Message.Create(editor.Handle, User32.WM_KEYDOWN, (nint)Keys.Tab, 0);

        // Act
        Assert.True(editor.PreProcessMessage(ref tab));
        Type(editor, "Flights");
        string indented = editor.Text;
        Assert.True(editor.ShiftListLevel(isIndent: false));
        string outdented = editor.Text;
        editor.UndoEdit();

        // Assert
        Assert.Equal("1. Plan\n   1. Flights", indented);
        Assert.Equal("1. Plan\n2. Flights", outdented);
        Assert.Equal(indented, editor.Text);
    }

    [Fact]
    public void CtrlF_MarksTheMatches_AndSelectsTheFirst()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "tent, stove, tent");
        editor.Select(0, 0);

        // Act
        Assert.True(form.PressKey(Keys.Control | Keys.F));
        form.TypeFind("tent");

        // Assert
        Assert.True(form.IsFindShown);
        Assert.Equal(2, editor.Matches.Count);
        Assert.Equal("1 of 2", form.FindStatus);
        Assert.Equal((0, 4), (editor.SelectionStart, editor.SelectionLength));

        // Act: F3, then Esc
        form.PressKey(Keys.F3);
        Assert.Equal("2 of 2", form.FindStatus);
        Assert.Equal((13, 4), (editor.SelectionStart, editor.SelectionLength));
        editor.Select(1, 1);
        Assert.NotEqual(editor.BackColor.ToArgb(), editor.SelectionBackColor.ToArgb());
        form.PressKey(Keys.Escape);

        // Assert: the marks are gone
        Assert.False(form.IsFindShown);
        Assert.Empty(editor.Matches);
        editor.Select(1, 1);
        Assert.Equal(editor.BackColor.ToArgb(), editor.SelectionBackColor.ToArgb());
    }

    [Fact]
    public void SearchAllNotes_ListsTheLines_AndAClickOpensTheNoteThere()
    {
        // Arrange: a note not open
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "Trip.md"), "# Trip\r\npack the tent");
        _settings.Save(new NotesSettingsModel([], 0));
        using NotesForm form = Open();

        // Act
        Assert.True(form.PressKey(Keys.Control | Keys.Shift | Keys.F));
        form.TypeSearch("tent");

        // Assert
        Assert.True(form.IsSearchShown);
        Assert.Equal("1 match in 1 note", form.SearchStatus);
        Assert.Equal("pack the tent", form.SearchResults.Items[0].SubItems[2].Text);

        // Act
        form.ChooseSearchHit(0);

        // Assert
        Assert.Equal("Trip", form.TabTitles[form.ShownTab]);
        NoteTextControl editor = form.EditorOf(form.ShownTab);
        Assert.Equal("tent", editor.SelectedText);
    }

    [Fact]
    public void DraggingATab_MovesIt_AndTheOrderIsKept()
    {
        // Arrange
        using NotesForm form = Open();
        Type(form.EditorOf(0), "one");
        form.PressKey(Keys.Control | Keys.N);
        Type(form.EditorOf(1), "two");

        // Act
        form.DragTab(1, 0);
        form.Close();

        // Assert
        Assert.Equal(["Note 2", "Note 1"], form.TabTitles);
        NotesSettingsModel saved = Assert.IsType<NotesSettingsModel>(_settings.Saved);
        Assert.Equal(
            [Path.Combine(_folder, "Note 2.md"), Path.Combine(_folder, "Note 1.md")],
            saved.Tabs.Select(tab => tab.Path));
        Assert.Equal(0, saved.Shown);
    }

    [Fact]
    public void Dark_ColorsTheNote_KeepingItsStyles()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "# Title\nplain");

        // Act
        form.ShowTheme(isDark: true);

        // Assert
        Assert.True(editor.IsDark);
        Assert.True(editor.BackColor.GetBrightness() < 0.2f);
        Assert.True(FontAt(editor, 3).Bold);
        editor.Select(9, 1);
        Assert.Equal(editor.ForeColor.ToArgb(), editor.SelectionColor.ToArgb());
    }

    [Fact]
    public void CtrlShiftV_ShowsTheNoteAsAPage_FollowingTyping()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "# Trip\n\n- [ ] **tent**\n\nSee [the map](https://example.com/map).");

        // Act
        Assert.True(form.PressKey(Keys.Control | Keys.P));

        // Assert: the marks are gone, the link is a link
        Assert.True(form.IsPreviewShown);
        MarkdownPreviewControl preview = form.Preview;
        Assert.Contains("Trip", preview.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("**", preview.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("#", preview.Text, StringComparison.Ordinal);
        (int start, int length, string target) = Assert.Single(preview.Links);
        Assert.Equal("the map", preview.Text.Substring(start, length));
        Assert.Equal("https://example.com/map", target);

        // Act: typed on
        Type(editor, "\n\nmore");

        // Assert
        Assert.Contains("more", form.Preview.Text, StringComparison.Ordinal);

        // Act: hidden, kept so
        form.PressKey(Keys.Control | Keys.P);
        form.Close();

        // Assert
        Assert.False(form.IsPreviewShown);
        Assert.False(_settings.Saved!.IsPreviewShown);
    }

    [Fact]
    public void APage_ShownOnceTheWindowIsClosed_IsLeftOut_NotLaidOutLater()
    {
        // Arrange: a preview shown, its window closed
        using NotesForm form = Open();
        Type(form.EditorOf(0), "# Trip");
        form.PressKey(Keys.Control | Keys.P);
        Assert.NotEqual(0, form.Preview.TextLength);
        Type(form.EditorOf(0), "\n\ntent");
        Assert.True(form.IsPreviewPending);
        form.Close();
        Assert.False(form.IsPreviewPending);

        // Act: as the window being activated while it closes does
        form.ShowPreviewDocument(MarkdownParser.Parse("# Late"));

        // Assert: its timer would lay the page out in a box that is gone, which crashed
        Assert.False(form.IsPreviewPending);
    }

    [Fact]
    public void PreviewOnly_FillsTheWindow_UntilFindNeedsTheNote_ThenGoesBackToItsWidth()
    {
        // Arrange
        using NotesForm form = Open();
        Type(form.EditorOf(0), "# Trip\n\ncamping tent");
        form.PressKey(Keys.Control | Keys.P);
        Control panel = form.Preview.Parent!;
        int width = panel.Width;

        // Act
        Assert.True(form.PressKey(Keys.Control | Keys.Shift | Keys.P));

        // Assert
        Assert.True(form.IsPreviewOnly);
        Assert.False(form.IsNoteShown);
        Assert.Equal(DockStyle.Fill, panel.Dock);
        Assert.Contains("camping tent", form.Preview.Text, StringComparison.Ordinal);

        // Act: find works in the note
        form.PressKey(Keys.Control | Keys.F);

        // Assert
        Assert.False(form.IsPreviewOnly);
        Assert.True(form.IsNoteShown);
        Assert.True(form.IsPreviewShown);
        Assert.Equal(DockStyle.Right, panel.Dock);
        Assert.Equal(width, panel.Width);

        // Act: by the View menu, kept for next time
        form.ClickPreviewOnly();
        form.Close();

        // Assert
        Assert.True(_settings.Saved!.IsPreviewOnly);
    }

    [Fact]
    public void LineNumbers_NumberTheFilesLines_NotTheWrappedRows_AndViewHidesThem()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        string wrapped = string.Join(" ", Enumerable.Repeat("a long line that wraps", 30));

        // Act
        Type(editor, "# Title\n" + wrapped + "\nthird");

        // Assert: three numbers, the third below all the rows of the second
        IReadOnlyList<(int Number, int Top, int Y)> shown = form.LineNumbers.Numbers();
        Assert.Equal([1, 2, 3], shown.Select(line => line.Number));
        int rows = editor.GetLineFromCharIndex(editor.LineStarts[2]) - editor.GetLineFromCharIndex(editor.LineStarts[1]);
        Assert.True(rows > 1, "The second line doesn't wrap.");
        Assert.Equal(editor.GetPositionFromCharIndex(editor.LineStarts[2]).Y, shown[2].Top);

        // Act
        form.ClickLineNumbers();
        form.Close();

        // Assert
        Assert.False(form.LineNumbers.Visible);
        Assert.False(_settings.Saved!.ShowLineNumbers);
    }

    [Fact]
    public void WordWrap_Off_KeepsTheNoteItsStylesAndCaret_AndIsSaved()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        string wrapped = string.Join(" ", Enumerable.Repeat("a long line that wraps", 30));
        Type(editor, "# Title\n" + wrapped + "\nthird");
        editor.Select(12, 0);
        float plain = editor.Font.Size;
        int changes = 0;
        editor.NoteChanged += (_, _) => changes++;

        // Act
        form.ClickWordWrap();

        // Assert: one row per line now, nothing changed in the note, the heading still large
        Assert.False(editor.WrapsLines);
        Assert.Equal("# Title\n" + wrapped + "\nthird", editor.Text);
        Assert.Equal(0, changes);
        Assert.Equal(12, editor.SelectionStart);
        Assert.Equal(2, editor.GetLineFromCharIndex(editor.LineStarts[2]));
        editor.Select(3, 1);
        Assert.True(editor.SelectionFont!.Size > plain);
        Assert.Equal([1, 2, 3], form.LineNumbers.Numbers().Select(line => line.Number));

        // Act
        form.Close();

        // Assert
        Assert.False(_settings.Saved!.WrapsLines);
    }

    [Fact]
    public void Zoom_ScalesTheNotesAndThePreview_KeysAndMenu_AndIsSaved()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "# Trip\n\ntent and stove");
        Assert.True(form.PressKey(Keys.Control | Keys.P));
        float plain = editor.Font.Size;
        editor.Select(2, 1);
        float heading = editor.SelectionFont!.Size;

        // Act: Ctrl+= twice, as Ctrl++ without Shift
        Assert.True(form.PressKey(Keys.Control | Keys.Oemplus));
        Assert.True(form.PressKey(Keys.Control | Keys.Oemplus));

        // Assert: the text and its heading larger by as much, the note as it was, the preview as large
        Assert.Equal(plain * 1.25f, editor.Font.Size, 0.01f);
        Assert.Equal("# Trip\n\ntent and stove", editor.Text);
        editor.Select(2, 1);
        Assert.Equal(heading * 1.25f, editor.SelectionFont!.Size, 0.01f);
        Assert.Equal(1.25f, form.Preview.Zoom);
        Assert.Equal(1.25f, form.Preview.ZoomFactor, 0.01f);
        Assert.Equal(125, _settings.Saved!.Zoom);

        // Act
        Assert.True(form.PressKey(Keys.Control | Keys.OemMinus));
        form.ClickZoom(NoteZoomStep.Reset);

        // Assert
        Assert.Equal(plain, editor.Font.Size, 0.01f);
        Assert.Equal(1f, form.Preview.ZoomFactor, 0.01f);
        Assert.Equal(100, _settings.Saved!.Zoom);
    }

    [Fact]
    public void EmojiMenu_PutsTheEmojiAtTheCaret_AsOneStepOfUndo_AndShowsItAmongTheRecent()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "Done here");
        editor.Select(4, 0);
        Assert.Empty(form.ShownRecentEmojis);
        Assert.Equal(EmojiCatalog.Categories.Select(group => group.Name), form.EmojiGroups);

        // Act
        form.PickEmoji("\u2705");

        // Assert
        Assert.Equal("Done\u2705 here", editor.Text);
        Assert.Equal(5, editor.SelectionStart);
        Assert.Equal(["\u2705"], form.ShownRecentEmojis);
        Assert.Equal(["\u2705"], _settings.Saved!.RecentEmojis);

        // Act
        editor.UndoEdit();

        // Assert
        Assert.Equal("Done here", editor.Text);
    }

    [Fact]
    public void CodeBlockMenu_PutsTheSelectionInABlockOfTheLanguage()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "Run:\nGet-Date");
        editor.Select(5, 8);

        // Act
        form.ClickCodeLanguage("PowerShell");

        // Assert: the code still selected, and colored as PowerShell
        Assert.Equal("Run:\n```powershell\nGet-Date\n```", editor.Text);
        Assert.Equal("Get-Date", editor.SelectedText);
        Assert.Contains(editor.Styles, span => span.Kind == NoteSpanKind.CodeFunction);
    }

    [Fact]
    public void HelpMenu_AsksForTheGuidesSections()
    {
        // Arrange
        using NotesForm form = Open();
        string? asked = null;
        form.GuideRequested += (_, topic) => asked = topic;

        // Act
        form.ClickMarkdownHelp();

        // Assert
        Assert.Equal("23-notes.md#markdown", asked);

        // Act
        form.ClickCodeBlocksHelp();

        // Assert
        Assert.Equal("23-notes.md#code-blocks", asked);
    }

    [Fact]
    public void ExportMenu_AsksForEachFormat()
    {
        // Arrange: no presenter, which would answer with a message box
        using var form = new NotesForm(isDark: false);
        List<NoteExportFormat> asked = [];
        form.ExportRequested += (_, format) => asked.Add(format);

        // Act
        form.ClickExport(NoteExportFormat.Html);
        form.ClickExport(NoteExportFormat.Pdf);

        // Assert
        Assert.Equal([NoteExportFormat.Html, NoteExportFormat.Pdf], asked);
    }


    [Fact]
    public void ANewTab_IsAsWideAsItsTitleAndNumber_TheNumberNeverOverTheTitle()
    {
        // Arrange
        using NotesForm form = Open();

        // Act: the window shown, then a tab added, numbered once it's on the bar
        form.PressKey(Keys.Control | Keys.N);

        // Assert
        Assert.All(form.TabWidths, tab => Assert.True(tab.Width >= tab.Needed, $"{tab.Width} < {tab.Needed}"));
    }
    [Fact]
    public void Tabs_ShowTheirNumber_AndCtrlAndItChoosesOne()
    {
        // Arrange: eleven tabs
        using NotesForm form = Open();

        for (int i = 0; i < 10; i++)
        {
            form.PressKey(Keys.Control | Keys.N);
        }

        // Assert: 1 to 9, then 0, and none past the tenth
        Assert.Equal(["1", "2", "3", "4", "5", "6", "7", "8", "9", "0", null], form.TabNumbers);

        // Act
        Assert.True(form.PressKey(Keys.Control | Keys.D2));

        // Assert
        Assert.Equal(1, form.ShownTab);

        // Act: 0 is the tenth; the number pad too
        form.PressKey(Keys.Control | Keys.D0);
        int tenth = form.ShownTab;
        form.PressKey(Keys.Control | Keys.NumPad1);

        // Assert
        Assert.Equal(9, tenth);
        Assert.Equal(0, form.ShownTab);
    }

    [Fact]
    public void CtrlAltLeftAndRight_MoveTheTabShown_NotPastEitherEnd()
    {
        // Arrange: three tabs, the last one shown
        using NotesForm form = Open();
        form.PressKey(Keys.Control | Keys.N);
        form.PressKey(Keys.Control | Keys.N);
        string[] titles = [.. form.TabTitles];

        // Act
        Assert.True(form.PressKey(Keys.Control | Keys.Alt | Keys.Left));

        // Assert: it's second, still shown, numbered by its new place
        Assert.Equal([titles[0], titles[2], titles[1]], form.TabTitles);
        Assert.Equal(1, form.ShownTab);
        Assert.Equal(["1", "2", "3"], form.TabNumbers);

        // Act: first, then nowhere further
        form.PressKey(Keys.Control | Keys.Alt | Keys.Left);
        form.PressKey(Keys.Control | Keys.Alt | Keys.Left);

        // Assert
        Assert.Equal([titles[2], titles[0], titles[1]], form.TabTitles);
        Assert.Equal(0, form.ShownTab);

        // Act
        form.PressKey(Keys.Control | Keys.Alt | Keys.Right);

        // Assert
        Assert.Equal([titles[0], titles[2], titles[1]], form.TabTitles);
        Assert.Equal(1, form.ShownTab);
    }

    private sealed class MemorySettings : INotesSettingsStore
    {
        public NotesSettingsModel? Saved { get; private set; }

        public NotesSettingsModel? Load() => Saved;

        public void Save(NotesSettingsModel settings) => Saved = settings;
    }
}
