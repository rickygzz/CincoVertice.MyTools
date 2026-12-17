using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Presenters;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

public sealed class NotesPresenterToolsTests
{
    private static readonly string Folder = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "mytools-notes-tools"));

    private readonly FakeNotesView _view = new();
    private readonly FakeNoteFiles _files = new();
    private readonly FakeNotesSettingsStore _settings = new();
    private readonly TestClock _time = new(new DateTimeOffset(2026, 12, 13, 14, 30, 5, TimeSpan.Zero));

    private static string NoteAt(string name) => Path.Combine(Folder, name);

    private void Start() => new NotesPresenter(_view, _files, _settings, Folder, _time).Start();

    [Fact]
    public void Find_MarksEveryMatch_AndSelectsTheFirstFromTheCaret()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "tea, tea and tea");
        Start();
        _view.Carets[0] = 2;

        // Act
        _view.Find("TEA");

        // Assert
        (IReadOnlyList<NoteRangeModel> matches, int current) = _view.Marked[0];
        Assert.Equal([0, 5, 13], matches.Select(match => match.Start));
        Assert.Equal(1, current);
        Assert.Equal("2 of 3", _view.FindStatus);
    }

    [Fact]
    public void FindStep_GoesOn_RoundTheEnd()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "tea, tea");
        Start();
        _view.Carets[0] = 0;
        _view.Find("tea");

        // Act
        _view.FindStep(1);
        _view.FindStep(1);

        // Assert
        Assert.Equal(0, _view.Marked[0].Current);
        Assert.Equal("1 of 2", _view.FindStatus);
    }

    [Fact]
    public void Find_FollowsTyping_AndAnotherTab_AndStopsWhenClosed()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "one");
        _files.Put(NoteAt("b.md"), "one one");
        Start();
        int a = _view.Titles.IndexOf("a");
        int b = _view.Titles.IndexOf("b");
        _view.Choose(a);
        _view.Find("one");

        // Act: typed, the matches move without selecting
        _view.Type("one, one");

        // Assert
        Assert.Equal((2, -1), (_view.Marked[a].Matches.Count, _view.Marked[a].Current));
        Assert.Equal("2 matches", _view.FindStatus);

        // Act: another tab
        _view.Choose(b);

        // Assert: the first tab's marks are gone, the second's shown
        Assert.Empty(_view.Marked[a].Matches);
        Assert.Equal(2, _view.Marked[b].Matches.Count);

        // Act
        _view.CloseFind();
        _view.Type("one one one");

        // Assert
        Assert.Empty(_view.Marked[b].Matches);
    }

    [Fact]
    public void Search_ListsTheNotesOpen_AsTyped_AndTheOthers_AsSaved()
    {
        // Arrange
        _files.Put(NoteAt("open.md"), "nothing yet");
        _settings.Settings = new NotesSettingsModel([new NoteTabSettingsModel(NoteAt("open.md"), 0)], 0);
        Start();
        _files.Put(NoteAt("closed.md"), "a\r\ncamping tent");
        _view.Type("tent, typed not saved");

        // Act
        _view.SearchAll("tent");

        // Assert
        Assert.Equal(["open:1", "closed:2"], _view.Hits.Select(hit => $"{hit.Title}:{hit.Line}"));
        Assert.Equal("2 matches in 2 notes", _view.SearchStatus);
    }

    [Fact]
    public void SearchHit_OpensItsNote_AtTheMatch()
    {
        // Arrange
        _files.Put(NoteAt("open.md"), "x");
        _settings.Settings = new NotesSettingsModel([new NoteTabSettingsModel(NoteAt("open.md"), 0)], 0);
        Start();
        _files.Put(NoteAt("closed.md"), "a\r\ncamping tent");
        _view.SearchAll("tent");

        // Act
        _view.ChooseHit(_view.Hits.Single());

        // Assert: the text has \n only, so the match is 2 after the line break
        Assert.Equal("closed", _view.Titles[_view.Shown]);
        Assert.Equal(new NoteRangeModel(10, 4), _view.ShownRange);
        Assert.Equal("tent", _view.Texts[_view.Shown].Substring(10, 4));
    }

    [Fact]
    public void Link_ToAnAddress_OpensOutside()
    {
        // Arrange
        Start();
        _view.Type("see [site](https://example.com)");

        // Act
        _view.CtrlClick(0, 6);

        // Assert
        Assert.Equal(["https://example.com"], _view.OpenedExternally);
    }

    [Fact]
    public void Link_ToANote_OpensItInATab_AndToAPicture_OpensOutside()
    {
        // Arrange
        _files.Put(NoteAt("Trip plan.md"), "plan");
        _files.Put(NoteAt(Path.Combine("images", "map.png")), string.Empty);
        Start();
        _view.New();
        _view.Type("[plan](Trip%20plan.md) ![map](images/map.png)");

        // Act
        _view.CtrlClick(_view.Shown, 2);

        // Assert
        Assert.Equal("Trip plan", _view.Titles[_view.Shown]);

        // Act
        _view.Choose(_view.Titles.IndexOf("Note 1"));
        _view.CtrlClick(_view.Shown, 30);

        // Assert
        Assert.Equal([NoteAt(Path.Combine("images", "map.png"))], _view.OpenedExternally);
    }

    [Fact]
    public void Link_ToAFileThatIsntThere_SaysSo()
    {
        // Arrange
        Start();
        _view.Type("[gone](gone.md)");

        // Act
        _view.CtrlClick(0, 2);

        // Assert
        Assert.Single(_view.Errors);
    }

    [Fact]
    public void ImagePasted_IsSavedBesideTheNote_AndLinkedWhereItWasPasted()
    {
        // Arrange
        Start();
        _view.Type("Look: ");
        byte[] png = [137, 80, 78, 71];

        // Act: twice in the same second
        _view.PasteImage(png);
        _view.PasteImage(png);

        // Assert
        string first = NoteAt(Path.Combine("images", "Note-1-20261213-143005.png"));
        string second = NoteAt(Path.Combine("images", "Note-1-20261213-143005-2.png"));
        Assert.Same(png, _files.Pictures[first]);
        Assert.True(_files.Pictures.ContainsKey(second));
        Assert.Equal(
            "Look: ![screenshot](images/Note-1-20261213-143005.png)![screenshot](images/Note-1-20261213-143005-2.png)",
            _view.Texts[0]);
    }

    [Fact]
    public void TabMoved_IsTheOrderSaved()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "a");
        _files.Put(NoteAt("b.md"), "b");
        _files.Put(NoteAt("c.md"), "c");
        _settings.Settings = new NotesSettingsModel(
            [new NoteTabSettingsModel(NoteAt("a.md"), 0), new NoteTabSettingsModel(NoteAt("b.md"), 0),
                new NoteTabSettingsModel(NoteAt("c.md"), 0)],
            0);
        Start();

        // Act: a dragged to the end, still shown
        _view.MoveTab(0, 2);
        _view.Type("a changed");
        _view.Tick();

        // Assert
        Assert.Equal(
            [NoteAt("b.md"), NoteAt("c.md"), NoteAt("a.md")],
            _settings.Settings!.Tabs.Select(tab => tab.Path));
        Assert.Equal(2, _settings.Settings.Shown);
        Assert.Equal("a changed", _files.TextOf(NoteAt("a.md")));
    }

    [Fact]
    public void Theme_FollowsWindows_UntilChosen_ThenIsKept()
    {
        // Arrange
        Start();
        Assert.False(_view.IsDark);

        // Act
        _view.ToggleTheme();

        // Assert
        Assert.True(_view.IsDark);
        Assert.True(_settings.Settings!.IsDark);

        // Act: the next window
        var next = new FakeNotesView();
        new NotesPresenter(next, _files, _settings, Folder, _time).Start();

        // Assert
        Assert.True(next.IsDark);
    }

    [Fact]
    public void Preview_IsShownOnlyOnceAsked_AsTheNoteIs_AndKeptForNextTime()
    {
        // Arrange
        Start();
        _view.Type("# Trip");

        // Assert: hidden, nothing made for it
        Assert.Equal(0, _view.PreviewsShown);

        // Act
        _view.TogglePreview();
        _view.Type("# Trip\n\n- tent");

        // Assert
        Assert.True(_view.IsPreviewShown);
        Assert.Equal("Trip", _view.Preview!.Title);
        Assert.True(_settings.Settings!.IsPreviewShown);

        // Act: the next window
        var next = new FakeNotesView();
        new NotesPresenter(next, _files, _settings, Folder, _time).Start();

        // Assert
        Assert.True(next.IsPreviewShown);
        Assert.NotNull(next.Preview);
    }

    [Fact]
    public void PreviewOnly_ShowsThePreviewFirst_IsKept_AndEndsWithThePreview()
    {
        // Arrange
        Start();
        _view.Type("# Trip");

        // Act
        _view.TogglePreviewOnly();

        // Assert
        Assert.True(_view.IsPreviewShown);
        Assert.True(_view.IsPreviewOnly);
        Assert.Equal("Trip", _view.Preview!.Title);
        Assert.True(_settings.Settings!.IsPreviewOnly);

        // Act: the next window
        var next = new FakeNotesView();
        new NotesPresenter(next, _files, _settings, Folder, _time).Start();

        // Assert
        Assert.True(next.IsPreviewOnly);

        // Act: hiding the preview shows the note
        _view.TogglePreview();

        // Assert
        Assert.False(_view.IsPreviewShown);
        Assert.False(_view.IsPreviewOnly);
        Assert.False(_settings.Settings!.IsPreviewOnly);
    }

    [Fact]
    public void PreviewOnly_EndsForANewNote_AndForALineFound()
    {
        // Arrange
        Start();
        _view.Type("camping tent");
        _view.TogglePreviewOnly();

        // Act
        _view.New();

        // Assert: the preview stays beside the note
        Assert.False(_view.IsPreviewOnly);
        Assert.True(_view.IsPreviewShown);

        // Act
        _view.TogglePreviewOnly();
        _view.SearchAll("tent");
        _view.ChooseHit(_view.Hits.Single());

        // Assert
        Assert.False(_view.IsPreviewOnly);
    }

    [Fact]
    public void Preview_HasThePicturesBesideTheNote()
    {
        // Arrange
        Start();
        _view.TogglePreview();
        _view.PasteImage([1, 2, 3]);
        string link = "images/Note-1-20261213-143005.png";

        // Act
        _view.Type(_view.Texts[0] + " more");

        // Assert
        Assert.Equal([1, 2, 3], _view.Preview!.Images![link]);
    }

    [Fact]
    public void Preview_APictureNotThere_IsLeftOut()
    {
        // Arrange
        Start();
        _view.TogglePreview();

        // Act
        _view.Type("![map](images/gone.png)");

        // Assert
        Assert.Empty(_view.Preview!.Images!);
    }

    [Fact]
    public void PreviewLink_OpensAsCtrlClickDoes_ButAHeadingsLinkDoesNothing()
    {
        // Arrange
        _files.Put(NoteAt("Plan.md"), "plan");
        _settings.Settings = new NotesSettingsModel([new NoteTabSettingsModel(NoteAt("Plan.md"), 0)], 0);
        Start();
        _view.New();

        // Act
        _view.ClickPreviewLink("#packing");
        _view.ClickPreviewLink("www.example.com");
        _view.ClickPreviewLink("Plan.md");

        // Assert
        Assert.Equal(["https://www.example.com"], _view.OpenedExternally);
        Assert.Equal("Plan", _view.Titles[_view.Shown]);
        Assert.Empty(_view.Errors);
    }

    [Fact]
    public void LineNumbers_AreShownAtFirst_AndKeptHiddenOnceHidden()
    {
        // Act
        Start();

        // Assert
        Assert.True(_view.AreLineNumbersShown);

        // Act
        _view.ToggleLineNumbers();
        var next = new FakeNotesView();
        new NotesPresenter(next, _files, _settings, Folder, _time).Start();

        // Assert
        Assert.False(_view.AreLineNumbersShown);
        Assert.False(_settings.Settings!.ShowLineNumbers);
        Assert.False(next.AreLineNumbersShown);
    }

    [Fact]
    public void WordWrap_IsOnAtFirst_AndKeptOffOnceTurnedOff()
    {
        // Act
        Start();

        // Assert
        Assert.True(_view.WrapsLines);

        // Act
        _view.ToggleWordWrap();
        var next = new FakeNotesView();
        new NotesPresenter(next, _files, _settings, Folder, _time).Start();

        // Assert
        Assert.False(_view.WrapsLines);
        Assert.False(_settings.Settings!.WrapsLines);
        Assert.False(next.WrapsLines);
    }

    [Fact]
    public void EmojiInserted_GoesFirstAmongTheRecent_OnceEach_AndIsKept()
    {
        // Arrange
        Start();
        Assert.Equal([], _view.RecentEmojis);

        // Act
        _view.InsertEmoji("\u2705");
        _view.InsertEmoji("\U0001F680");
        _view.InsertEmoji("\u2705");
        var next = new FakeNotesView();
        new NotesPresenter(next, _files, _settings, Folder, _time).Start();

        // Assert
        Assert.Equal(["\u2705", "\U0001F680"], _view.RecentEmojis);
        Assert.Equal(["\u2705", "\U0001F680"], next.RecentEmojis);
    }

    [Fact]
    public void RecentEmojis_KeepTheNewestTen()
    {
        // Arrange
        Start();
        string[] emojis = [.. Enumerable.Range(0, 12).Select(i => char.ConvertFromUtf32(0x1F600 + i))];

        // Act
        foreach (string emoji in emojis)
        {
            _view.InsertEmoji(emoji);
        }

        // Assert
        Assert.Equal(emojis.Reverse().Take(10), _view.RecentEmojis);
    }

    [Fact]
    public void Zoom_StepsInAndOut_IsKept_AndResets()
    {
        // Act
        Start();

        // Assert: nothing to change at first
        Assert.Null(_view.Zoom);

        // Act
        _view.AskZoom(NoteZoomStep.In);
        _view.AskZoom(NoteZoomStep.In);
        var next = new FakeNotesView();
        new NotesPresenter(next, _files, _settings, Folder, _time).Start();

        // Assert
        Assert.Equal(125, _view.Zoom);
        Assert.Equal(125, _settings.Settings!.Zoom);
        Assert.Equal(125, next.Zoom);

        // Act
        _view.AskZoom(NoteZoomStep.Out);

        // Assert
        Assert.Equal(110, _view.Zoom);

        // Act
        _view.AskZoom(NoteZoomStep.Reset);

        // Assert
        Assert.Equal(100, _view.Zoom);
        Assert.Equal(100, _settings.Settings!.Zoom);
    }
}
