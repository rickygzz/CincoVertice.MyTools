using System.ComponentModel;
using System.Globalization;
using CincoVertice.Common.Application.Calculator;
using CincoVertice.MyTools.Ui.Calculator.Interfaces;
using CincoVertice.MyTools.Ui.Calculator.Models;
using CincoVertice.MyTools.Ui.Calculator.Presenters;
using CincoVertice.MyTools.Ui.Calculator.Services;
using CincoVertice.MyTools.Ui.Calculator.Views;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Calculator;

public class CalculatorPresenterTests
{
    private readonly FakeCalculatorView _view = new();
    private readonly CalculatorPresenter _presenter;

    public CalculatorPresenterTests()
    {
        _presenter = new CalculatorPresenter(_view, new ExpressionCalculator());
    }

    [Fact]
    public void Show_ShowsAndActivatesTheView()
    {
        // Act
        _presenter.Show();

        // Assert
        Assert.Equal(1, _view.ShowCount);
    }

    [Theory]
    [InlineData("2+2*3", "8")]
    [InlineData("10000", "10,000")]
    [InlineData("1/4", "0.25")]
    [InlineData("3 km to m", "3,000 m")]
    public void EvaluateRequested_ShowsFormattedResult(string expression, string expected)
    {
        // Arrange
        _view.Expression = expression;

        // Act
        _view.RequestEvaluate();

        // Assert
        Assert.Equal(expected, _view.Result);
        Assert.Null(_view.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EvaluateRequested_WhenExpressionIsEmpty_ShowsNothing(string expression)
    {
        // Arrange
        _view.Expression = expression;

        // Act
        _view.RequestEvaluate();

        // Assert
        Assert.Null(_view.Result);
        Assert.Null(_view.Error);
    }

    [Fact]
    public void EvaluateRequested_WhenErrorIsInsideExpression_SelectsTheCharacterAtFault()
    {
        // Arrange
        _view.Expression = "2+)";

        // Act
        _view.RequestEvaluate();

        // Assert
        Assert.NotNull(_view.Error);
        Assert.Null(_view.Result);
        Assert.Equal((2, 1), _view.Selection);
    }

    [Fact]
    public void EvaluateRequested_WhenErrorIsAtTheEnd_PutsTheCaretAtTheEnd()
    {
        // Arrange
        _view.Expression = "2+";

        // Act
        _view.RequestEvaluate();

        // Assert
        Assert.NotNull(_view.Error);
        Assert.Equal((2, 0), _view.Selection);
    }

    [Fact]
    public void ToggleHistoryRequested_BeforeAnyOperation_ShowsThatThereAreNone()
    {
        // Act
        _view.RequestToggleHistory();

        // Assert
        Assert.Equal([], _view.History!);
        Assert.Equal(CalculatorPresenter.NoHistoryText, _view.HistoryEmptyText);
    }

    [Fact]
    public void ToggleHistoryRequested_ShowsEachOperationOldestFirst()
    {
        // Arrange
        Calculate("2+2*3");
        Calculate("  10000 ");

        // Act
        _view.RequestToggleHistory();

        // Assert
        Assert.Equal(
            [
                new CalculatorHistoryEntryModel("2+2*3", "8"),
                new CalculatorHistoryEntryModel("10000", "10,000"),
            ],
            _view.History!);
    }

    [Fact]
    public void Base64ToPdf_SavesThePdfWhereChosen_AndKeepsTheLastAnswer()
    {
        // Arrange
        byte[] pdf = "%PDF-1.4\n%%EOF\n"u8.ToArray();
        string path = Path.Combine(Path.GetTempPath(), $"calc-{Guid.NewGuid():N}.pdf");
        _view.SavePath = path;
        Calculate("2");

        try
        {
            // Act
            Calculate($"base64topdf(\"{Convert.ToBase64String(pdf)}\")");
            string saved = _view.Result!;
            Calculate("ans");

            // Assert
            Assert.Equal(["document.pdf"], _view.SaveAsked);
            Assert.Equal(pdf, File.ReadAllBytes(path));
            Assert.Equal($"A PDF of 15 bytes, saved to {path}", saved);
            Assert.Equal("2", _view.Result);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Base64ToPdf_Cancelled_SavesNothing()
    {
        // Arrange: the dialog is cancelled
        _view.SavePath = null;

        // Act
        Calculate($"base64topdf(\"{Convert.ToBase64String("%PDF-1.4\n"u8.ToArray())}\")");

        // Assert
        Assert.Equal("A PDF of 9 bytes, not saved", _view.Result);
    }

    [Fact]
    public void History_ShortensALongLine()
    {
        // Arrange
        string line = string.Join("+", Enumerable.Repeat("1", 60));

        // Act
        Calculate(line);
        _view.RequestToggleHistory();

        // Assert
        CalculatorHistoryEntryModel entry = Assert.Single(_view.History!);
        Assert.Equal(CalculatorPresenter.MaxOperationLength, entry.Operation.Length);
        Assert.EndsWith("…", entry.Operation);
        Assert.Equal("60", entry.Result);
    }

    [Theory]
    [InlineData("2+)")]
    [InlineData("")]
    [InlineData("   ")]
    public void History_LeavesOutWhatCouldNotBeEvaluated(string expression)
    {
        // Arrange
        Calculate("1+1");
        Calculate(expression);

        // Act
        _view.RequestToggleHistory();

        // Assert
        Assert.Equal(new CalculatorHistoryEntryModel("1+1", "2"), Assert.Single(_view.History!));
    }

    [Fact]
    public void History_KeepsTheNewestOperations()
    {
        // Arrange
        for (int i = 1; i <= CalculatorPresenter.MaxHistory + 1; i++)
        {
            Calculate(i.ToString(CultureInfo.InvariantCulture));
        }

        // Act
        _view.RequestToggleHistory();

        // Assert
        Assert.Equal(CalculatorPresenter.MaxHistory, _view.History!.Count);
        Assert.Equal(new CalculatorHistoryEntryModel("2", "2"), _view.History[0]);
    }

    [Fact]
    public void EvaluateRequested_WhileTheHistoryIsShown_AddsToItInsteadOfShowingTheResult()
    {
        // Arrange
        _view.RequestToggleHistory();

        // Act
        Calculate("1+1");

        // Assert
        Assert.Equal(new CalculatorHistoryEntryModel("1+1", "2"), Assert.Single(_view.History!));
        Assert.Null(_view.Result);
    }

    [Fact]
    public void EvaluateRequested_WhenErrorWhileTheHistoryIsShown_DrawsTheHistoryAndThenTheError()
    {
        // Arrange
        Calculate("1+1");
        _view.RequestToggleHistory();
        _view.Calls.Clear();

        // Act
        Calculate("2+)");
        Calculate("3+)");

        // Assert
        Assert.Equal(["History", "Error", "History", "Error"], _view.Calls);
    }

    [Fact]
    public void ToggleHistoryRequested_Twice_HidesItAndShowsTheCurrentResult()
    {
        // Arrange
        _view.RequestToggleHistory();
        Calculate("1+1");
        _view.Calls.Clear();

        // Act
        _view.RequestToggleHistory();

        // Assert
        Assert.Equal(["HideHistory", "Result"], _view.Calls);
        Assert.Equal("2", _view.Result);
    }

    [Fact]
    public void ToggleHistoryRequested_Twice_AfterAnError_ShowsTheErrorAgain()
    {
        // Arrange
        Calculate("2+)");
        _view.RequestToggleHistory();
        _view.Calls.Clear();

        // Act
        _view.RequestToggleHistory();

        // Assert
        Assert.Equal(["HideHistory", "Error"], _view.Calls);
        Assert.Equal((2, 1), _view.Selection);
    }

    [Fact]
    public void ToggleHistoryRequested_Twice_BeforeAnyOperation_ShowsAnEmptyResult()
    {
        // Act
        _view.RequestToggleHistory();
        _view.RequestToggleHistory();

        // Assert
        Assert.Equal(string.Empty, _view.Result);
    }

    private void Calculate(string expression)
    {
        _view.Expression = expression;
        _view.RequestEvaluate();
    }

    [Fact]
    public void Suggestions_ATimeThenPlaces_WriteTheConversion_WhichCalculates()
    {
        // Arrange: in winter, so Mexico City is UTC-6
        var view = new FakeCalculatorView();
        var winter = new DateTime(2026, 1, 15, 12, 0, 0);
        var presenter = new CalculatorPresenter(view, new ExpressionCalculator(), () => winter);

        // Act / Assert: the first place writes "to", so the second follows
        view.Type("10:30 ");
        Assert.Equal("Mexico City (UTC-6)", view.Suggestions![0]);

        view.Choose(0);
        Assert.Equal(("10:30 Mexico City to ", 21), (view.Expression, view.Caret));
        Assert.Contains("India (UTC+5:30)", view.Suggestions!);

        view.Type("10:30 Mexico City to ind");
        Assert.Equal(["India (UTC+5:30)"], view.Suggestions);

        view.Choose(0);
        Assert.Equal("10:30 Mexico City to India", view.Expression);

        presenter.Evaluate();
        Assert.Null(view.Suggestions);
        Assert.Null(view.Error);
    }

    [Fact]
    public void Suggestions_ANumberThenUnits_WriteTheConversion_WithUnitsOfTheSameKind()
    {
        // Act / Assert
        _view.Type("10 ");
        Assert.Contains("km (kilometer, length)", _view.Suggestions!);
        Assert.Contains("kg (kilogram, mass)", _view.Suggestions!);

        _view.Choose(_view.Suggestions!.ToList().IndexOf("km (kilometer, length)"));
        Assert.Equal("10 km to ", _view.Expression);
        Assert.All(_view.Suggestions!, item => Assert.EndsWith("length)", item));
        Assert.DoesNotContain("km (kilometer, length)", _view.Suggestions!);

        _view.Type("10 km to mi");
        _view.Choose(0);
        Assert.Equal("10 km to mi", _view.Expression);
    }

    [Fact]
    public void Suggestions_AChoiceWhenNoneAreShown_DoesNothing()
    {
        // Arrange
        _view.Type("2+2");

        // Act
        _view.Choose(0);

        // Assert
        Assert.Null(_view.Suggestions);
        Assert.Equal("2+2", _view.Expression);
    }

    [Fact]
    public void Suggestions_TheNamesGivenValues_AndTheLastAnswer_WithTheirValues()
    {
        // Arrange
        Enter("rate = 1500");
        Enter("2 * 21");

        // Act
        _view.Type("10 * r");
        IReadOnlyList<string> named = _view.Suggestions!;
        _view.Type("an");

        // Assert
        Assert.Equal(["rate: 1,500", "round(x, decimals): rounds; decimals are optional"], named);
        Assert.Equal(["ans: the last answer, 42"], _view.Suggestions);
    }

    private void Enter(string expression)
    {
        _view.Type(expression);
        _view.RequestEvaluate();
    }

    [Fact]
    public void Recall_UpGoesBackThroughTheLinesEntered_AndDownPastTheNewestBringsBackWhatWasTyped()
    {
        // Arrange: a line that failed comes back too, to be fixed; the same line twice is there once
        Enter("1+1");
        Enter("2+");
        Enter("2+");
        _view.Type("3");

        // Act / Assert
        _view.Recall(-1);
        Assert.Equal(("2+", 2), (_view.Expression, _view.Caret));
        _view.Recall(-1);
        Assert.Equal("1+1", _view.Expression);
        _view.Recall(-1);
        Assert.Equal("1+1", _view.Expression);
        _view.Recall(1);
        Assert.Equal("2+", _view.Expression);
        _view.Recall(1);
        Assert.Equal("3", _view.Expression);
        _view.Recall(1);
        Assert.Equal("3", _view.Expression);
    }

    [Fact]
    public void Recall_TheLinesOfTheRunBefore_ComeBackWithUp_AndNewOnesAreKept()
    {
        // Arrange: what the run before entered
        var store = new MemoryRecallStore(["1+1", "x = 5"]);
        var view = new FakeCalculatorView();
        _ = new CalculatorPresenter(view, new ExpressionCalculator(), recallStore: store);

        // Act
        view.Recall(-1);
        string newest = view.Expression;
        view.Expression = "2*3";
        view.RequestEvaluate();

        // Assert
        Assert.Equal("x = 5", newest);
        Assert.Equal(["1+1", "x = 5", "2*3"], store.Lines);
    }

    [Fact]
    public void History_OfTheRunBefore_IsShown_AndNewOperationsAreKeptAfterIt()
    {
        // Arrange: what the run before calculated
        var store = new MemoryRecallStore([]) { History = [new CalculatorHistoryEntryModel("1+1", "2")] };
        var view = new FakeCalculatorView();
        _ = new CalculatorPresenter(view, new ExpressionCalculator(), recallStore: store);

        // Act
        view.Expression = "2*3";
        view.RequestEvaluate();
        view.RequestToggleHistory();

        // Assert
        CalculatorHistoryEntryModel[] expected =
            [new CalculatorHistoryEntryModel("1+1", "2"), new CalculatorHistoryEntryModel("2*3", "6")];
        Assert.Equal(expected, view.History!);
        Assert.Equal(expected, store.History);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Clear_EmptiesTheHistory_AlsoTheOneKept_AndKeepsTheLinesForUp(bool historyShown)
    {
        // Arrange: a run before's history, and one of this run
        var store = new MemoryRecallStore(["1+1"]) { History = [new CalculatorHistoryEntryModel("1+1", "2")] };
        var view = new FakeCalculatorView();
        _ = new CalculatorPresenter(view, new ExpressionCalculator(), recallStore: store);
        view.Expression = "2*3";
        view.RequestEvaluate();

        if (historyShown)
        {
            view.RequestToggleHistory();
        }

        // Act
        view.Expression = "  Clear ";
        view.RequestEvaluate();

        // Assert
        Assert.Empty(store.History);
        Assert.Equal(["1+1", "2*3", "Clear"], store.Lines);

        if (historyShown)
        {
            Assert.Empty(view.History!);
        }
        else
        {
            Assert.Equal(CalculatorPresenter.ClearedText, view.Result);
            view.RequestToggleHistory();
            Assert.Empty(view.History!);
        }
    }

    [Fact]
    public void Clear_AsAName_StillGetsAValue()
    {
        // Act
        _view.Expression = "clear = 5";
        _view.RequestEvaluate();
        _view.Expression = "clear * 2";
        _view.RequestEvaluate();

        // Assert
        Assert.Equal("10", _view.Result);
    }

    [Fact]
    public void History_AResultAsLongAsAPastedLine_IsShownThisRun_ButIsntKept()
    {
        // Arrange
        var store = new MemoryRecallStore([]);
        var view = new FakeCalculatorView();
        _ = new CalculatorPresenter(view, new ExpressionCalculator(), recallStore: store);

        // Act: base64 of a text as long as the longest line kept, a third longer than it
        view.Expression = "1+1";
        view.RequestEvaluate();
        view.Expression = $"base64(\"{new string('a', CalculatorSuggester.MaxLength - 10)}\")";
        view.RequestEvaluate();
        view.RequestToggleHistory();

        // Assert
        Assert.Equal(2, view.History!.Count);
        Assert.Equal([new CalculatorHistoryEntryModel("1+1", "2")], store.History);
    }

    [Fact]
    public void Recall_APastedLine_ComesBackThisRun_ButIsntKept()
    {
        // Arrange
        var store = new MemoryRecallStore([]);
        var view = new FakeCalculatorView();
        _ = new CalculatorPresenter(view, new ExpressionCalculator(), recallStore: store);
        string pasted = $"len(\"{new string('a', CalculatorSuggester.MaxLength)}\")";

        // Act
        view.Expression = "1+1";
        view.RequestEvaluate();
        view.Expression = pasted;
        view.RequestEvaluate();
        view.Recall(-1);

        // Assert
        Assert.Equal(pasted, view.Expression);
        Assert.Equal(["1+1"], store.Lines);
    }

    [Fact]
    public void Recall_KeepsTheNewestLines_AsManyAsItGoesBackThrough()
    {
        // Arrange
        IEnumerable<string> lines = Enumerable.Range(1, CalculatorPresenter.MaxRecalled + 5).Select(n => $"{n}");
        var store = new MemoryRecallStore([.. lines]);
        var view = new FakeCalculatorView();
        _ = new CalculatorPresenter(view, new ExpressionCalculator(), recallStore: store);

        // Act: back past the oldest
        for (int i = 0; i < CalculatorPresenter.MaxRecalled + 10; i++)
        {
            view.Recall(-1);
        }

        // Assert
        Assert.Equal("6", view.Expression);
    }

    [Fact]
    public void Recall_ALineBroughtBack_OffersNoSuggestions_AndTypingStartsOver()
    {
        // Arrange
        Enter("10 km to mi");
        Enter("2+2");

        // Act / Assert: else Up would go through the suggestions
        _view.Recall(-1);
        _view.Recall(-1);
        Assert.Equal("10 km to mi", _view.Expression);
        Assert.Null(_view.Suggestions);

        _view.Type("5");
        _view.Recall(-1);
        Assert.Equal("2+2", _view.Expression);
    }

    [Fact]
    public void Recall_WithNothingEntered_DoesNothing()
    {
        // Arrange
        _view.Type("7");

        // Act
        _view.Recall(-1);
        _view.Recall(1);

        // Assert
        Assert.Equal("7", _view.Expression);
    }

    [Fact]
    public void Names_TheLastAnswerAndNamesGiven_AreKeptForTheNextLines()
    {
        // Act / Assert
        Enter("2+3");
        Enter("ans * 2");
        Assert.Equal("10", _view.Result);

        Enter("x = 4");
        Assert.Equal("4", _view.Result);

        Enter("x * ans");
        Assert.Equal("16", _view.Result);

        // A time in another place has no value, so the last answer stays
        Enter("10:00 to UTC");
        Enter("ans");
        Assert.Equal("16", _view.Result);
    }

    [Fact]
    public void Names_ALineThatFails_LeavesThemAsTheyWere()
    {
        // Arrange
        Enter("x = 4");

        // Act
        Enter("x = 1/0");
        Enter("x");

        // Assert
        Assert.Equal("4", _view.Result);
    }

    [Fact]
    public void CopyingWithNothingSelected_CopiesTheResultShowing_ButNotAnError()
    {
        // Arrange
        bool beforeAny = _view.RequestCopy();
        _view.Expression = "6 * 7";
        _view.RequestEvaluate();

        // Act
        bool copied = _view.RequestCopy();
        string? result = _view.Copied;
        _view.Expression = "6 *";
        _view.RequestEvaluate();
        bool afterError = _view.RequestCopy();

        // Assert: the key goes on to the text box when there's nothing to copy
        Assert.False(beforeAny);
        Assert.True(copied);
        Assert.Equal("42", result);
        Assert.False(afterError);
    }

    private sealed class MemoryRecallStore(IReadOnlyList<string> lines) : ICalculatorRecallStore
    {
        public IReadOnlyList<string> Lines { get; private set; } = lines;

        public IReadOnlyList<string> Load() => Lines;

        public void Save(IReadOnlyList<string> lines) => Lines = lines;

        public IReadOnlyList<CalculatorHistoryEntryModel> History { get; set; } = [];

        public IReadOnlyList<CalculatorHistoryEntryModel> LoadHistory() => History;

        public void SaveHistory(IReadOnlyList<CalculatorHistoryEntryModel> history) => History = history;
    }

    private sealed class FakeTranslator : ITextTranslator
    {
        public List<(string Text, string Target)> Asked { get; } = [];

        // Answers at once unless the test holds it
        public TaskCompletionSource<TranslatedTextModel>? Held { get; set; }

        public Exception? Failure { get; set; }

        public Task<TranslatedTextModel> TranslateAsync(
            string text,
            string target,
            CancellationToken cancellation = default)
        {
            Asked.Add((text, target));

            return Failure is not null ? Task.FromException<TranslatedTextModel>(Failure)
                : Held is not null ? Held.Task
                : Task.FromResult(new TranslatedTextModel($"[{target}] {text}", "es"));
        }
    }

    [Fact]
    public void ATranslationLine_ShowsTheTranslation_KeepsItInTheHistory_AndCopiesIt()
    {
        // Arrange
        var translator = new FakeTranslator();
        var presenter = new CalculatorPresenter(_view, new ExpressionCalculator(), translator: translator);
        _view.Expression = "bR: ¿Dónde está la estación?";

        // Act
        presenter.Evaluate();

        // Assert
        Assert.Equal([("¿Dónde está la estación?", "pt")], translator.Asked);
        Assert.Equal("[pt] ¿Dónde está la estación?", _view.Result);
        Assert.True(_view.RequestCopy());
        Assert.Equal("[pt] ¿Dónde está la estación?", _view.Copied);
        presenter.ToggleHistory();
        CalculatorHistoryEntryModel entry = Assert.Single(_view.History!);
        Assert.Equal(new CalculatorHistoryEntryModel("bR: ¿Dónde está la estación?", "[pt] ¿Dónde está la estación?"), entry);
    }

    [Fact]
    public void ATranslationWaiting_SaysSo_AndALineEnteredMeanwhile_KeepsShowing()
    {
        // Arrange
        var translator = new FakeTranslator { Held = new TaskCompletionSource<TranslatedTextModel>() };
        var presenter = new CalculatorPresenter(_view, new ExpressionCalculator(), translator: translator);
        _view.Expression = "en: Bom dia";

        // Act
        presenter.Evaluate();

        // Assert
        Assert.Equal(CalculatorPresenter.TranslatingText, _view.Result);
        Assert.False(_view.RequestCopy());

        // Act: another line, then the answer
        _view.Expression = "2+2";
        presenter.Evaluate();
        translator.Held.SetResult(new TranslatedTextModel("Good morning", "pt"));

        // Assert: the answer goes to the history only
        Assert.Equal("4", _view.Result);
        presenter.ToggleHistory();
        Assert.Equal(["4", "Good morning"], _view.History!.Select(entry => entry.Result));
    }

    [Fact]
    public void ATranslationThatFails_SaysWhy()
    {
        // Arrange
        var translator = new FakeTranslator { Failure = new TranslationException("Google Translate refused: 403 Forbidden") };
        var presenter = new CalculatorPresenter(_view, new ExpressionCalculator(), translator: translator);
        _view.Expression = "sp: Good morning";

        // Act
        presenter.Evaluate();

        // Assert
        Assert.Equal("Google Translate refused: 403 Forbidden", _view.Error);
        Assert.False(_view.RequestCopy());
    }

    [Fact]
    public void TypingTheTextToTranslate_OffersNothing()
    {
        // Arrange
        _ = new CalculatorPresenter(_view, new ExpressionCalculator(), translator: new FakeTranslator());

        // Act
        _view.Type("en: the time");

        // Assert
        Assert.Null(_view.Suggestions);
    }

    [Fact]
    public void TheStartOfALine_OffersTheTranslations()
    {
        // Arrange
        _ = new CalculatorPresenter(_view, new ExpressionCalculator(), translator: new FakeTranslator());

        // Act
        _view.Type("br");
        int index = _view.Suggestions!.ToList().FindIndex(item => item.StartsWith("br:", StringComparison.Ordinal));
        _view.Choose(index);

        // Assert
        Assert.Equal("br: ", _view.Expression);
    }

    private sealed class FakeCalculatorView : ICalculatorView
    {
        public event EventHandler? EvaluateRequested;

        public event EventHandler? ToggleHistoryRequested;

        public event EventHandler? ExpressionChanged;

        public event EventHandler<int>? SuggestionChosen;

        public event EventHandler<int>? RecallRequested;

        public event EventHandler<HandledEventArgs>? CopyResultRequested;

        public string? Copied { get; private set; }

        public void CopyResult(string result) => Copied = result;

        /// <summary>What AskSavePath answers; null as a cancel.</summary>
        public string? SavePath { get; set; }

        /// <summary>The file names AskSavePath offered.</summary>
        public List<string> SaveAsked { get; } = [];

        public string? AskSavePath(string fileName, string kind, string extension)
        {
            SaveAsked.Add(fileName);

            return SavePath;
        }

        public bool RequestCopy()
        {
            var copy = new HandledEventArgs();
            CopyResultRequested?.Invoke(this, copy);

            return copy.Handled;
        }

        public void Recall(int direction) => RecallRequested?.Invoke(this, direction);

        public int Caret { get; set; }

        public IReadOnlyList<string>? Suggestions { get; private set; }

        public void Type(string expression) => SetExpression(expression, expression.Length);

        public void Choose(int index) => SuggestionChosen?.Invoke(this, index);

        public void SetExpression(string expression, int caret)
        {
            (Expression, Caret) = (expression, caret);
            ExpressionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ShowSuggestions(IReadOnlyList<string> items) => Suggestions = items;

        public void HideSuggestions() => Suggestions = null;

        public List<string> Calls { get; } = [];

        public IReadOnlyList<CalculatorHistoryEntryModel>? History { get; private set; }

        public string? HistoryEmptyText { get; private set; }

        public string Expression { get; set; } = string.Empty;

        public int ShowCount { get; private set; }

        public string? Result { get; private set; }

        public string? Error { get; private set; }

        public (int Start, int Length) Selection { get; private set; }

        public void RequestEvaluate() => EvaluateRequested?.Invoke(this, EventArgs.Empty);

        public void ShowAndActivate() => ShowCount++;

        public void RequestToggleHistory() => ToggleHistoryRequested?.Invoke(this, EventArgs.Empty);

        public void ShowResult(string result)
        {
            Calls.Add("Result");
            Result = result;
        }

        public void ShowHistory(IReadOnlyList<CalculatorHistoryEntryModel> entries, string emptyText)
        {
            Calls.Add("History");
            History = [.. entries];
            HistoryEmptyText = emptyText;
        }

        public void HideHistory() => Calls.Add("HideHistory");

        public void ShowError(string message, int selectionStart, int selectionLength)
        {
            Calls.Add("Error");
            Error = message;
            Selection = (selectionStart, selectionLength);
        }
    }
}
