using System.Text;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Presenters;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

public sealed class NotesPresenterTests
{
    private static readonly string Folder = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "mytools-notes-tests"));

    private readonly FakeNotesView _view = new();
    private readonly FakeNoteFiles _files = new();
    private readonly FakeNotesSettingsStore _settings = new();

    private static string NoteAt(string name) => Path.Combine(Folder, name);

    private void Start() => new NotesPresenter(_view, _files, _settings, Folder).Start();

    [Fact]
    public void Start_WithNothing_OpensANewNote_WrittenOnlyOnceItHasText()
    {
        // Act
        Start();
        _view.Tick();

        // Assert
        Assert.Equal(["Note 1"], _view.Titles);
        Assert.Empty(_files.Files);

        // Act: typing, then the autosave
        _view.Type("# Shopping\n- bread");
        _view.Tick();

        // Assert: with Windows line breaks, as a new file
        Assert.Equal("# Shopping\r\n- bread", _files.TextOf(NoteAt("Note 1.md")));
        Assert.Contains("Saved", _view.Status, StringComparison.Ordinal);
    }

    [Fact]
    public void TextEdited_ShowsItsMarkdown()
    {
        // Arrange
        Start();

        // Act
        _view.Type("# Title");

        // Assert
        Assert.Contains(_view.Styles[0], span => span.Kind == NoteSpanKind.Heading1);
    }

    [Fact]
    public void Autosave_WritesOnlyWhatChanged()
    {
        // Arrange
        Start();
        _view.Type("one");
        _view.Tick();

        // Act
        _view.Tick();
        _view.Tick();

        // Assert
        Assert.Equal(1, _files.Writes);
    }

    [Fact]
    public void Start_OpensTheTabsLeftLastTime_AtTheirCarets_TheOneShownShown()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "alpha");
        _files.Put(NoteAt("b.md"), "beta");
        _settings.Settings = new NotesSettingsModel(
            [new NoteTabSettingsModel(NoteAt("a.md"), 2), new NoteTabSettingsModel(NoteAt("gone.md"), 0),
                new NoteTabSettingsModel(NoteAt("b.md"), 99)],
            2,
            new NotesWindowModel(700, 400, true));

        // Act
        Start();

        // Assert: a file gone since is left out; a caret past the end is at the end
        Assert.Equal(["a", "b"], _view.Titles);
        Assert.Equal([2, 4], _view.Carets);
        Assert.Equal(1, _view.Shown);
        Assert.Equal(new NotesWindowModel(700, 400, true), _view.WindowSize);
    }

    [Fact]
    public void Start_WithoutASession_OpensTheNotesInTheFolder_NewestFirst()
    {
        // Arrange
        _files.Put(NoteAt("old.md"), "old");
        _files.Put(NoteAt("new.md"), "new");
        _files.Put(NoteAt("other.txt"), "not a note");

        // Act
        Start();

        // Assert
        Assert.Equal(["new", "old"], _view.Titles);
    }

    [Fact]
    public void AFileWithUnixLineBreaksAndABom_IsWrittenBackTheSameWay()
    {
        // Arrange
        var withBom = new UTF8Encoding(true);
        _files.Put(NoteAt("unix.md"), "a\nb\n", withBom);
        Start();

        // Act
        _view.Type("a\nb\nc\n");
        _view.Tick();

        // Assert
        Assert.Equal("a\nb\nc\n", _files.TextOf(NoteAt("unix.md")));
        Assert.Same(withBom, _files.Files[NoteAt("unix.md")].Encoding);
    }

    [Fact]
    public void WindowsLineBreaks_ReachTheBoxAsOne()
    {
        // Arrange
        _files.Put(NoteAt("crlf.md"), "a\r\nb");

        // Act
        Start();
        _view.Type(_view.Texts[0] + "c");
        _view.Tick();

        // Assert
        Assert.Equal("a\nb", _view.Texts[0][..3]);
        Assert.Equal("a\r\nbc", _files.TextOf(NoteAt("crlf.md")));
    }

    [Fact]
    public void ACharacterTheOldEncodingHasnt_MakesTheNoteUtf8_RatherThanLoseIt()
    {
        // Arrange
        _files.Put(NoteAt("latin.md"), "caf\u00e9", Encoding.Latin1);
        Start();

        // Act
        _view.Type("caf\u00e9 \u2615");
        _view.Tick();

        // Assert
        Assert.Equal("caf\u00e9 \u2615", _files.TextOf(NoteAt("latin.md")));
        Assert.Equal(Encoding.UTF8.CodePage, _files.Files[NoteAt("latin.md")].Encoding.CodePage);
    }

    [Fact]
    public void New_TakesTheLowestFreeNumber()
    {
        // Arrange
        _files.Put(NoteAt("Note 1.md"), "taken");
        Start();

        // Act: Note 2 is in a tab, not yet written
        _view.New();
        _view.New();

        // Assert
        Assert.Equal(["Note 1", "Note 2", "Note 3"], _view.Titles);
        Assert.Equal(2, _view.Shown);
    }

    [Fact]
    public void AFailedWrite_KeepsTheChange_AndTriesAgain()
    {
        // Arrange
        _files.Put(NoteAt("locked.md"), "old");
        Start();
        _files.Locked.Add(NoteAt("locked.md"));

        // Act
        _view.Type("new");
        _view.Tick();

        // Assert
        Assert.Equal("old", _files.TextOf(NoteAt("locked.md")));
        Assert.Contains("Not saved", _view.Status, StringComparison.Ordinal);

        // Act: unlocked, the next autosave writes it
        _files.Locked.Clear();
        _view.Tick();

        // Assert
        Assert.Equal("new", _files.TextOf(NoteAt("locked.md")));
    }

    [Fact]
    public void Closing_WithANoteThatCantBeSaved_AsksFirst()
    {
        // Arrange
        _files.Put(NoteAt("locked.md"), "old");
        Start();
        _files.Locked.Add(NoteAt("locked.md"));
        _view.Type("new");

        // Act
        NotesClosingModel closing = _view.CloseWindow();

        // Assert
        Assert.Equal(1, _view.CloseUnsavedAsked);
        Assert.True(closing.Cancel);
    }

    [Fact]
    public void Closing_WhenWindowsShutsDown_NeverAsks()
    {
        // Arrange
        _files.Put(NoteAt("locked.md"), "old");
        Start();
        _files.Locked.Add(NoteAt("locked.md"));
        _view.Type("new");

        // Act
        NotesClosingModel closing = _view.CloseWindow(isUserClosing: false);

        // Assert
        Assert.Equal(0, _view.CloseUnsavedAsked);
        Assert.False(closing.Cancel);
    }

    [Fact]
    public void Closing_SavesEverything_AndTheSession()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "alpha");
        Start();
        _view.New();
        _view.Type("second");
        _view.New();

        // Act: the third, empty, isn't kept
        NotesClosingModel closing = _view.CloseWindow();

        // Assert
        Assert.False(closing.Cancel);
        Assert.Equal("second", _files.TextOf(NoteAt("Note 1.md")));
        NotesSettingsModel saved = Assert.IsType<NotesSettingsModel>(_settings.Settings);
        Assert.Equal([NoteAt("a.md"), NoteAt("Note 1.md")], saved.Tabs.Select(tab => tab.Path));
        Assert.Equal(new NotesWindowModel(800, 500, false), saved.Window);
    }


    [Fact]
    public void Closing_WithAnEmptiedNote_DeletesItsFile_AndLeavesItOutOfTheSession()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "alpha");
        _files.Put(NoteAt("b.md"), "beta");
        Start();
        _view.Choose(_view.Titles.IndexOf("b"));
        _view.Type(string.Empty);

        // Act
        _view.CloseWindow();

        // Assert
        Assert.False(_files.Files.ContainsKey(NoteAt("b.md")));
        Assert.Equal([NoteAt("a.md")], _settings.Settings!.Tabs.Select(tab => tab.Path));
    }

    [Fact]
    public void NewNote_ShowsTheEmptyNewOne_ElseAddsOne()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "alpha");
        var presenter = new NotesPresenter(_view, _files, _settings, Folder);
        presenter.Start();

        // Act
        presenter.NewNote();

        // Assert
        Assert.Equal(["a", "Note 1"], _view.Titles);
        Assert.Equal(1, _view.Shown);

        // Act: again, from another tab, nothing typed in it
        _view.Choose(0);
        presenter.NewNote();

        // Assert: the same one
        Assert.Equal(["a", "Note 1"], _view.Titles);
        Assert.Equal(1, _view.Shown);

        // Act: once it has text, a new one
        _view.Type("idea");
        presenter.NewNote();

        // Assert
        Assert.Equal(["a", "Note 1", "Note 2"], _view.Titles);
        Assert.Equal(2, _view.Shown);
    }
    [Fact]
    public void CloseTab_OfAnEmptiedNote_DeletesItsFile()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "alpha");
        _files.Put(NoteAt("b.md"), "beta");
        Start();
        int b = _view.Titles.IndexOf("b");
        _view.Choose(b);
        _view.Type(string.Empty);

        // Act
        _view.Close(b);

        // Assert
        Assert.False(_files.Files.ContainsKey(NoteAt("b.md")));
        Assert.True(_files.Files.ContainsKey(NoteAt("a.md")));
        Assert.Equal(["a"], _view.Titles);
    }

    [Fact]
    public void CloseTab_TheLastOne_LeavesANewNote()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "alpha");
        Start();

        // Act
        _view.Close(0);

        // Assert: its file stays
        Assert.Equal(["Note 1"], _view.Titles);
        Assert.Equal("alpha", _files.TextOf(NoteAt("a.md")));
    }

    [Fact]
    public void CloseTab_ShowsTheOneAfter()
    {
        // Arrange
        Start();
        _view.New();
        _view.New();
        _view.Choose(1);

        // Act
        _view.Close(1);

        // Assert
        Assert.Equal(["Note 1", "Note 3"], _view.Titles);
        Assert.Equal(1, _view.Shown);
    }

    [Fact]
    public void Open_AFileOpenAlready_ShowsItsTab()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "alpha");
        _files.Put(NoteAt("b.md"), "beta");
        Start();
        _view.OpenPath = NoteAt("A.MD");

        // Act
        _view.Open();

        // Assert
        Assert.Equal(2, _view.Titles.Count);
        Assert.Equal("a", _view.Titles[_view.Shown]);
    }

    [Fact]
    public void Open_AFileElsewhere_AddsItsTab_WithItsExtension()
    {
        // Arrange
        string elsewhere = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "elsewhere", "todo.txt"));
        _files.Put(elsewhere, "buy milk");
        Start();
        _view.OpenPath = elsewhere;

        // Act
        _view.Open();

        // Assert
        Assert.Equal("todo.txt", _view.Titles[_view.Shown]);
        Assert.Equal("buy milk", _view.Texts[_view.Shown]);
    }

    [Fact]
    public void Rename_MovesTheFile_KeepingItsExtension()
    {
        // Arrange
        Start();
        _view.Type("text");
        _view.NameTyped = "  Groceries ";

        // Act: it's written first
        _view.Rename();

        // Assert
        Assert.Equal(["Groceries"], _view.Titles);
        Assert.Equal("text", _files.TextOf(NoteAt("Groceries.md")));
        Assert.False(_files.Files.ContainsKey(NoteAt("Note 1.md")));
    }

    [Theory]
    [InlineData("a/b")]
    [InlineData("what?")]
    [InlineData("..")]
    public void Rename_ToANameNoFileCanHave_IsRefused(string name)
    {
        // Arrange
        Start();
        _view.NameTyped = name;

        // Act
        _view.Rename();

        // Assert
        Assert.Single(_view.Errors);
        Assert.Equal(["Note 1"], _view.Titles);
    }

    [Fact]
    public void Rename_ToANameTaken_IsRefused()
    {
        // Arrange
        _files.Put(NoteAt("taken.md"), "mine");
        _files.Put(NoteAt("other.md"), "other");
        Start();
        _view.Choose(_view.Titles.IndexOf("other"));
        _view.NameTyped = "taken";

        // Act
        _view.Rename();

        // Assert
        Assert.Single(_view.Errors);
        Assert.Equal("mine", _files.TextOf(NoteAt("taken.md")));
        Assert.Equal("other", _files.TextOf(NoteAt("other.md")));
    }

    [Fact]
    public void WindowActivated_ReadsAgainANoteChangedOutside()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "alpha");
        Start();

        // Act: another program writes it
        _files.Put(NoteAt("a.md"), "# changed");
        _view.Activate();

        // Assert
        Assert.Equal("# changed", _view.Texts[0]);
        Assert.Contains(_view.Styles[0], span => span.Kind == NoteSpanKind.Heading1);
    }

    [Fact]
    public void WindowActivated_LeavesANoteBeingTyped()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "alpha");
        Start();
        _view.Type("typed here");

        // Act
        _files.Put(NoteAt("a.md"), "outside");
        _view.Activate();

        // Assert
        Assert.Equal("typed here", _view.Texts[0]);
    }
}
