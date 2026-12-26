using CincoVertice.MyTools.Ui.RegexTester.Interfaces;
using CincoVertice.MyTools.Ui.RegexTester.Models;
using CincoVertice.MyTools.Ui.RegexTester.Presenters;
using CincoVertice.MyTools.Ui.RegexTester.Services;
using CincoVertice.MyTools.Ui.RegexTester.Views;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.RegexTester;

public class RegexTesterPresenterTests
{
    private readonly FakeView _view = new();
    private readonly FakeStore _store = new();

    private RegexTesterPresenter Start(RegexInputModel? saved = null)
    {
        _store.Saved = saved;
        var presenter = new RegexTesterPresenter(_view, _store);
        presenter.Start();

        return presenter;
    }

    [Fact]
    public void Start_ShowsWhatWasSavedLast_AndWhatItGives_WithoutSavingIt()
    {
        // Act
        Start(new RegexInputModel(@"(\d)", "a1 b2", "<$1>"));

        // Assert
        Assert.Equal(@"(\d)", _view.Input.Pattern);
        Assert.Equal(("2 matches", false), (_view.Status, _view.IsProblem));
        Assert.Equal("a<1> b<2>", _view.Replaced);
        Assert.Equal(4, _view.Rows.Count);
        Assert.Empty(_store.SaveCalls);
    }

    [Fact]
    public void Start_WithNothingSaved_AsksForAPattern()
    {
        // Act
        Start();

        // Assert
        Assert.Equal("Write a pattern to see what it matches.", _view.Status);
        Assert.Empty(_view.Rows);
        Assert.Null(_view.Replaced);
    }

    [Fact]
    public void InputChanged_RunsItAgain_AndSavesIt()
    {
        // Arrange
        Start();

        // Act
        _view.Input = new RegexInputModel("[", "abc");
        _view.RaiseInputChanged();

        // Assert
        Assert.True(_view.IsProblem);
        Assert.Contains("[", _view.Status);
        Assert.Equal(_view.Input, Assert.Single(_store.SaveCalls));
    }

    [Fact]
    public void Rows_AreEachMatch_ThenItsGroups_OnOneLine()
    {
        // Arrange
        Start();

        // Act
        _view.Input = new RegexInputModel(@"(?<word>\w+)(x)?\n?", "ab\ncd");
        _view.RaiseInputChanged();

        // Assert
        Assert.Equal(
            [
                new RegexRowModel("Match 1", "ab↵", "at 0, 3 long", 0, 3, IsGroup: false),
                new RegexRowModel("  Group 1", "(took no part)", "", -1, 0, IsGroup: true),
                new RegexRowModel("  word", "ab", "at 0, 2 long", 0, 2, IsGroup: true),
                new RegexRowModel("Match 2", "cd", "at 3, 2 long", 3, 2, IsGroup: false),
                new RegexRowModel("  Group 1", "(took no part)", "", -1, 0, IsGroup: true),
                new RegexRowModel("  word", "cd", "at 3, 2 long", 3, 2, IsGroup: true),
            ],
            _view.Rows);
    }

    [Fact]
    public void Highlights_AlternateBetweenMatches_WithTheirGroupsOverThem()
    {
        // Arrange
        Start();

        // Act
        _view.Input = new RegexInputModel(@"(\w)\w", "ab cd ef");
        _view.RaiseInputChanged();

        // Assert
        Assert.Equal(
            [
                new RegexHighlightModel(0, 2, RegexHighlightKind.Match),
                new RegexHighlightModel(0, 1, RegexHighlightKind.Group, 1),
                new RegexHighlightModel(3, 2, RegexHighlightKind.OtherMatch),
                new RegexHighlightModel(3, 1, RegexHighlightKind.Group, 1),
                new RegexHighlightModel(6, 2, RegexHighlightKind.Match),
                new RegexHighlightModel(6, 1, RegexHighlightKind.Group, 1),
            ],
            _view.Highlights);
    }

    [Fact]
    public void RowChosen_SelectsItInTheText_ButNotAGroupThatTookNoPart()
    {
        // Arrange
        Start(new RegexInputModel("b(x)?", "abc"));

        // Act
        _view.RaiseRowChosen(_view.Rows[0]);
        (int, int)? selected = _view.Selected;
        _view.Selected = null;
        _view.RaiseRowChosen(_view.Rows[1]);

        // Assert
        Assert.Equal((1, 1), selected);
        Assert.Null(_view.Selected);
    }

    [Fact]
    public void Status_SaysHowMany_OneOrNone_AndWhenThereAreMore()
    {
        // Act / Assert
        Assert.Equal("No match", RegexTesterPresenter.StatusOf(new("x", ""), new([], false, null, null)));
        Assert.Equal(
            "No match: In words (Ctrl+3) says why",
            RegexTesterPresenter.StatusOf(new("x", "a"), new([], false, null, null)));
        Assert.Equal(
            "1000 matches shown; there are more",
            RegexTesterPresenter.StatusOf(
                new("x", ""),
                new([.. Enumerable.Range(1, 1000).Select(i => new RegexMatchModel(i, 0, 0, "", []))], true, null, null)));
    }

    [Fact]
    public void Rows_ALongValue_IsCut()
    {
        // Act
        Start(new RegexInputModel(".+", new string('a', RegexTesterPresenter.MaxShownLength + 10)));

        // Assert
        Assert.Equal(new string('a', RegexTesterPresenter.MaxShownLength) + "…", _view.Rows[0].Value);
    }

    [Fact]
    public void ReplacedParts_AreColoredAsTheirMatches_ButNotOneThatBecameNothing()
    {
        // Act: the second match becomes nothing
        Start(new RegexInputModel(@"\d(x)?", "a1x b2 c3x", "$1"));

        // Assert
        Assert.Equal("ax b cx", _view.Replaced);
        Assert.Equal(
            [
                new RegexHighlightModel(1, 1, RegexHighlightKind.Match),
                new RegexHighlightModel(6, 1, RegexHighlightKind.Match),
            ],
            _view.ReplacedHighlights);
    }

    [Fact]
    public void WritingAReplacement_ShowsTheResult_AndEmptyingItTheMatches_AndNothingElseChangesTheTab()
    {
        // Arrange
        Start(new RegexInputModel("a", "abc", "x"));
        bool? atStart = _view.IsResultTab;

        // Act
        _view.Input = _view.Input with { Pattern = "b" };
        _view.RaiseInputChanged();
        bool? forPattern = _view.IsResultTab;
        _view.Input = _view.Input with { Replacement = "xy" };
        _view.RaiseInputChanged();
        bool? written = _view.IsResultTab;
        _view.Input = _view.Input with { Replacement = "" };
        _view.RaiseInputChanged();

        // Assert
        Assert.Equal((null, null, true, false), (atStart, forPattern, written, _view.IsResultTab));
    }

    [Fact]
    public void CopyResult_CopiesItWithTheSystemsLineBreaks_AndNothingWithoutAResult()
    {
        // Arrange
        Start(new RegexInputModel("b", "a\nb", ""));
        _view.RaiseCopyResult();
        string? without = _view.Copied;
        _view.Input = _view.Input with { Replacement = "c" };
        _view.RaiseInputChanged();

        // Act
        _view.RaiseCopyResult();

        // Assert
        Assert.Null(without);
        Assert.Equal("a" + Environment.NewLine + "c", _view.Copied);
        Assert.Equal("Result copied.", _view.Status);
    }

    [Theory]
    [InlineData("b", "a", "No match: In words (Ctrl+3) says why", "Why it finds nothing in the text:")]
    [InlineData("(a", "a", "at offset 2. Not enough )'s. See In words (Ctrl+3)", "The pattern can't be used yet, because of this:")]
    [InlineData("a", "a", "1 match", "The pattern finds, in order:")]
    public void APatternWithNoMatch_IsToldWhyInWords(string pattern, string text, string status, string heading)
    {
        // Arrange
        Start();
        _view.Input = new RegexInputModel(pattern, text);

        // Act
        _view.RaiseInputChanged();

        // Assert
        Assert.EndsWith(status, _view.Status);
        Assert.Equal(heading, _view.Explanation[0].Meaning);
    }

    [Fact]
    public void CheckingForVsCode_SaysSoInTheStatus_AndTellsWhyAboveTheWords()
    {
        // Arrange
        Start();
        _view.Input = new RegexInputModel(@"(?<=a\s*)b", "ab", "", ChecksVsCode: true);

        // Act
        _view.RaiseInputChanged();

        // Assert
        Assert.Equal("1 match. VS Code can't use it: see In words (Ctrl+3)", _view.Status);
        Assert.True(_view.IsProblem);
        Assert.Equal("VS Code can't use this pattern:", _view.Explanation[0].Meaning);
        Assert.Equal("The pattern finds, in order:", _view.Explanation[2].Meaning);

        // Act: an example keeps the tick, saved for the next window
        _view.RaiseExampleChosen(RegexExamples.All[0]);

        // Assert
        Assert.True(_store.SaveCalls[^1].ChecksVsCode);
    }

    [Theory]
    [InlineData(false, "a+", "Pattern copied.")]
    [InlineData(true, "$0", "Replacement copied.")]
    public void CopyInput_CopiesItAsWritten_AndNothingWhenEmpty(bool isReplacement, string expected, string status)
    {
        // Arrange
        Start();
        _view.RaiseCopyInput(isReplacement);
        string? empty = _view.Copied;
        _view.Input = new RegexInputModel("a+", "aa", "$0");

        // Act: at once, before the pause that runs it
        _view.RaiseCopyInput(isReplacement);

        // Assert
        Assert.Null(empty);
        Assert.Equal((expected, status), (_view.Copied, _view.Status));
    }

    [Fact]
    public void Window_IsSavedWhenChanged_AndShownAtStart()
    {
        // Arrange
        var window = new RegexWindowModel(1000, 700, true, 0.4);
        Start();
        RegexWindowModel? first = _view.Window;

        // Act
        _view.RaiseWindowChanged(window);
        Start();

        // Assert
        Assert.Null(first);
        Assert.Equal(window, _view.Window);
    }

    [Fact]
    public void ExplanationChosen_SelectsItsPart_ButNotAHeading()
    {
        // Arrange
        Start(new RegexInputModel(@"a(\d)", "", "<$1>"));

        // Act
        _view.RaiseExplanationChosen(_view.Explanation[0]);
        (bool, int, int)? heading = _view.SelectedPart;
        _view.RaiseExplanationChosen(_view.Explanation[2]);
        (bool, int, int)? pattern = _view.SelectedPart;
        _view.RaiseExplanationChosen(_view.Explanation[5]);

        // Assert
        Assert.Null(heading);
        Assert.Equal((false, 1, 4), pattern);
        Assert.Equal((true, 1, 2), _view.SelectedPart);
    }

    private sealed class FakeStore : IRegexTesterSettingsStore
    {
        public RegexInputModel? Saved { get; set; }

        public List<RegexInputModel> SaveCalls { get; } = [];

        public RegexInputModel? Load() => Saved;

        public void Save(RegexInputModel input) => SaveCalls.Add(input);

        public RegexWindowModel? Window { get; set; }

        public RegexWindowModel? LoadWindow() => Window;

        public void SaveWindow(RegexWindowModel window) => Window = window;
    }

    [Fact]
    public void PieceChosen_WritesItIntoThePattern_AndTicksEachLineForALinePiece()
    {
        // Arrange
        Start();
        RegexPieceModel line = RegexPieces.All.Single(piece => piece.Title == "Line containing…");

        // Act: "error" selected in the pattern
        _view.RaisePieceChosen(new RegexPieceRequestModel(line, new RegexEditModel("error", 0, 5), ""));

        // Assert
        Assert.Equal((new RegexEditModel("^.*error.*$", 11, 0), true), _view.ShownPattern);
    }

    [Fact]
    public void ExampleChosen_OnAnEmptyText_ShowsItWithItsSample_RunsIt_AndSavesIt()
    {
        // Arrange
        Start();
        RegexExampleModel date = RegexExamples.All.Single(example => example.Title.StartsWith("Date, year first"));

        // Act
        _view.RaiseExampleChosen(date);

        // Assert
        Assert.Equal(new RegexInputModel(date.Pattern, date.Sample, date.Replacement), _view.Input);
        Assert.Equal("2 matches", _view.Status);
        Assert.Equal("Due 26/11/2026, paid 03/12/2026. Not a date: 2026-13-40", _view.Replaced);
        Assert.Equal(_view.Input, Assert.Single(_store.SaveCalls));
    }

    [Fact]
    public void ExampleChosen_KeepsTheUsersText_AndSetsItsOptions()
    {
        // Arrange: a text of the user's, with ignore case on
        Start(new RegexInputModel("x", "My my words", "y", IgnoreCase: false, Multiline: true));
        RegexExampleModel repeated = RegexExamples.All.Single(example => example.Title == "Repeated word");

        // Act
        _view.RaiseExampleChosen(repeated);

        // Assert
        Assert.Equal(
            new RegexInputModel(repeated.Pattern, "My my words", "$1", IgnoreCase: true, Multiline: false),
            _view.Input);
        Assert.Equal("My words", _view.Replaced);
    }

    private sealed class FakeView : IRegexTesterView
    {
        public event EventHandler? InputChanged;

        public event EventHandler<RegexRowModel>? RowChosen;

        public event EventHandler<RegexPieceRequestModel>? PieceChosen;

        public event EventHandler<RegexExampleModel>? ExampleChosen;

        public void RaiseExampleChosen(RegexExampleModel example) => ExampleChosen?.Invoke(this, example);

        public (RegexEditModel Pattern, bool EachLine)? ShownPattern { get; private set; }

        public RegexInputModel Input { get; set; } = new("", "");

        public IReadOnlyList<RegexHighlightModel> Highlights { get; private set; } = [];

        public IReadOnlyList<RegexRowModel> Rows { get; private set; } = [];

        public string Status { get; private set; } = "";

        public bool IsProblem { get; private set; }

        public string? Replaced { get; private set; }

        public (int Start, int Length)? Selected { get; set; }

        public void RaiseInputChanged() => InputChanged?.Invoke(this, EventArgs.Empty);

        public void RaiseRowChosen(RegexRowModel row) => RowChosen?.Invoke(this, row);

        public void RaisePieceChosen(RegexPieceRequestModel request) => PieceChosen?.Invoke(this, request);

        public void ShowPattern(RegexEditModel pattern, bool eachLine) => ShownPattern = (pattern, eachLine);

        public void ShowInput(RegexInputModel input) => Input = input;

        public void ShowHighlights(IReadOnlyList<RegexHighlightModel> highlights) => Highlights = highlights;

        public void ShowRows(IReadOnlyList<RegexRowModel> rows) => Rows = rows;

        public void ShowStatus(string text, bool isProblem) => (Status, IsProblem) = (text, isProblem);

        public void ShowReplaced(string? text, IReadOnlyList<RegexHighlightModel> highlights) =>
            (Replaced, ReplacedHighlights) = (text, highlights);

        public event EventHandler? CopyResultRequested;

        public event EventHandler<RegexExplanationModel>? ExplanationChosen;

        public IReadOnlyList<RegexExplanationModel> Explanation { get; private set; } = [];

        public (bool IsReplacement, int Start, int Length)? SelectedPart { get; private set; }

        public void RaiseExplanationChosen(RegexExplanationModel line) => ExplanationChosen?.Invoke(this, line);

        public void ShowExplanation(IReadOnlyList<RegexExplanationModel> lines) => Explanation = lines;

        public void SelectPart(bool isReplacement, int start, int length) => SelectedPart = (isReplacement, start, length);

        public event EventHandler<RegexWindowModel>? WindowChanged;

        public IReadOnlyList<RegexHighlightModel> ReplacedHighlights { get; private set; } = [];

        public bool? IsResultTab { get; set; }

        public RegexWindowModel? Window { get; private set; }

        public string? Copied { get; private set; }

        public event EventHandler<bool>? CopyInputRequested;

        public void RaiseCopyInput(bool isReplacement) => CopyInputRequested?.Invoke(this, isReplacement);

        public void RaiseCopyResult() => CopyResultRequested?.Invoke(this, EventArgs.Empty);

        public void RaiseWindowChanged(RegexWindowModel window) => WindowChanged?.Invoke(this, window);

        public void ShowResultTab(bool isResult) => IsResultTab = isResult;

        public void ShowWindow(RegexWindowModel window) => Window = window;

        public void WriteClipboard(string text) => Copied = text;

        public void SelectText(int start, int length) => Selected = (start, length);
    }
}
