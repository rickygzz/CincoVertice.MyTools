using System.ComponentModel;
using CincoVertice.Common.Application.Calculator;
using CincoVertice.Common.Application.Calculator.Models;
using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.Calculator.Interfaces;
using CincoVertice.MyTools.Ui.Calculator.Models;
using CincoVertice.MyTools.Ui.Calculator.Services;
using CincoVertice.MyTools.Ui.Calculator.Views;

namespace CincoVertice.MyTools.Ui.Calculator.Presenters;

/// <summary>
///     Shows the calculator view, evaluates the expression typed in it, and shows the result or the error. Keeps the
///     history of the operations that worked, until the app exits, and shows it when asked. While the expression is
///     typed, offers places, units, functions and the names given values to write next
///     (<see cref="CalculatorSuggester"/>).
/// </summary>
public class CalculatorPresenter
{
    /// <summary>The oldest operations are dropped after this many.</summary>
    public const int MaxHistory = 200;

    /// <summary>How many lines typed Up and Down go back through; the oldest are dropped after this many.</summary>
    public const int MaxRecalled = 200;

    /// <summary>How long an operation is in the history, at most; a longer one ends in "…".</summary>
    public const int MaxOperationLength = 80;

    /// <summary>What the history shows before the first operation.</summary>
    public const string NoHistoryText = "No operations yet";

    /// <summary>What shows once the history is emptied.</summary>
    public const string ClearedText = "History cleared";

    /// <summary>What shows while a translation line waits for its answer.</summary>
    public const string TranslatingText = "Translating…";

    private readonly ICalculatorView _view;
    private readonly ExpressionCalculator _calculator;
    private readonly List<CalculatorHistoryEntryModel> _history = [];
    private readonly Func<DateTime> _utcNow;
    private readonly ITextTranslator? _translator;

    // Lines entered so far: a translation shows its answer only if no line came after it while it waited
    private int _evaluations;

    // What the list shows, to know what a choice in it writes
    private CalculatorSuggestionsModel? _suggestions;

    // The names given values, and the last answer, until the app exits: x = 5, ans * 2
    private readonly Dictionary<string, CalculatorValue> _names = new(StringComparer.OrdinalIgnoreCase);

    // The lines entered, the newest last, those that failed too, to fix them; which one shows, -1 for none, and
    // what was being typed before Up, which Down past the newest brings back
    private readonly List<string> _entered = [];
    private readonly ICalculatorRecallStore? _recallStore;
    private int _recalled = -1;
    private string _draft = string.Empty;
    private bool _isRecalling;

    // What the normal height output shows, for when the history is hidden again
    private Action _showCurrent;
    private bool _historyShown;

    // The result showing, for Ctrl+C; null while an error shows, or before the first
    private string? _result;

    /// <param name="view">The window.</param>
    /// <param name="calculator">Evaluates the expressions.</param>
    /// <param name="utcNow">The time now, for the UTC offsets the suggestions show; the clock's if null.</param>
    /// <param name="recallStore">
    ///     Keeps the lines entered from one run to the next, for Up and Down, and the history; null keeps them until
    ///     the app exits.
    /// </param>
    /// <param name="translator">Translates the br:, en: and sp: lines; null calculates them as any line.</param>
    public CalculatorPresenter(
        ICalculatorView view,
        ExpressionCalculator calculator,
        Func<DateTime>? utcNow = null,
        ICalculatorRecallStore? recallStore = null,
        ITextTranslator? translator = null)
    {
        _view = view;
        _calculator = calculator;
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
        _recallStore = recallStore;
        _translator = translator;
        _showCurrent = () => _view.ShowResult(string.Empty);

        if (_recallStore is not null)
        {
            _entered.AddRange(_recallStore.Load().TakeLast(MaxRecalled));
            _history.AddRange(_recallStore.LoadHistory().TakeLast(MaxHistory));
        }

        _view.EvaluateRequested += OnEvaluateRequested;
        _view.ToggleHistoryRequested += OnToggleHistoryRequested;
        _view.ExpressionChanged += OnExpressionChanged;
        _view.SuggestionChosen += OnSuggestionChosen;
        _view.RecallRequested += OnRecallRequested;
        _view.CopyResultRequested += OnCopyResultRequested;
    }

    public void Show()
    {
        HideSuggestions();
        _view.ShowAndActivate();
    }

    /// <summary>
    ///     Evaluates the view's expression. An empty expression is ignored.
    /// </summary>
    public void Evaluate()
    {
        HideSuggestions();

        string expression = _view.Expression;

        if (string.IsNullOrWhiteSpace(expression))
        {
            return;
        }

        Remember(expression.Trim());
        _evaluations++;

        // A command, not a name: "clear = 5" still gives a name a value
        if (expression.Trim().Equals(CalculatorFunctionHelp.ClearCommand, StringComparison.OrdinalIgnoreCase))
        {
            ClearHistory();

            return;
        }

        if (_translator is not null && CalculatorTranslation.Of(expression) is CalculatorTranslationModel asked)
        {
            _ = TranslateAsync(expression.Trim(), asked, _translator);

            return;
        }

        try
        {
            CalculationResult calculated = _calculator.Calculate(expression, _names, groupThousands: true);
            string result = calculated.File is { } file ? Save(file, calculated.Text) : calculated.Text;

            // A time in another place has no value, so the last answer stays
            if (calculated.Value is CalculatorValue value)
            {
                _names[ExpressionCalculator.LastAnswerName] = value;

                if (calculated.AssignedName is string name)
                {
                    _names[name] = value;
                }
            }

            AddToHistory(new CalculatorHistoryEntryModel(Shortened(expression.Trim()), result));
            ShowCalculated(result);
        }
        catch (ExpressionException ex)
        {
            // Select the character at fault, so it can be fixed right away; past the end, put the caret there
            int start = Math.Min(ex.Position, expression.Length);
            int length = ex.Position < expression.Length ? 1 : 0;

            _result = null;
            _showCurrent = () => _view.ShowError(ex.Message, start, length);

            // Drawn again so errors don't pile up below the history
            if (_historyShown)
            {
                ShowHistory();
            }

            _showCurrent();
        }
    }

    private void ShowCalculated(string result)
    {
        _result = result;
        _showCurrent = () => _view.ShowResult(result);

        if (_historyShown)
        {
            ShowHistory();
        }
        else
        {
            _showCurrent();
        }
    }

    // Online, so the window doesn't wait: Translating… until the answer, which goes to the history, and shows, and is
    // what Ctrl+C copies, unless another line was entered meanwhile. A failure is said where a result goes
    private async Task TranslateAsync(string line, CalculatorTranslationModel asked, ITextTranslator translator)
    {
        int evaluation = _evaluations;

        _result = null;
        _showCurrent = () => _view.ShowResult(TranslatingText);

        if (!_historyShown)
        {
            _showCurrent();
        }

        try
        {
            TranslatedTextModel translated = await translator.TranslateAsync(asked.Text, asked.Target);

            AddToHistory(new CalculatorHistoryEntryModel(Shortened(line), translated.Text));

            if (evaluation == _evaluations)
            {
                ShowCalculated(translated.Text);
            }
            else if (_historyShown)
            {
                ShowHistory();
            }
        }
        catch (TranslationException ex) when (evaluation == _evaluations)
        {
            _showCurrent = () => _view.ShowError(ex.Message, line.Length, 0);

            if (_historyShown)
            {
                ShowHistory();
            }

            _showCurrent();
        }
        catch (TranslationException)
        {
            // Another line was entered since, and shows its own
        }
    }

    private void OnCopyResultRequested(object? sender, HandledEventArgs e)
    {
        if (_result is { } result)
        {
            _view.CopyResult(result);
            e.Handled = true;
        }
    }

    /// <summary>
    ///     Shows the history if it is hidden. Otherwise hides it and shows the current result or error again.
    /// </summary>
    public void ToggleHistory()
    {
        _historyShown = !_historyShown;

        if (_historyShown)
        {
            ShowHistory();
        }
        else
        {
            _view.HideHistory();
            _showCurrent();
        }
    }

    /// <summary>
    ///     Saves a file a line gave where the user chooses, as base64topdf()'s PDF.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="description">What the line gave, as the calculator writes it: A PDF of 34.5 KB.</param>
    /// <returns>What the line shows: that and where it was saved, or that it wasn't, and why.</returns>
    private string Save(CalculatedFileModel file, string description)
    {
        string? path = _view.AskSavePath($"document{file.Extension}", file.Kind, file.Extension);

        if (path is null)
        {
            return $"{description}, not saved";
        }

        try
        {
            AtomicFile.Write(path, temporary => File.WriteAllBytes(temporary, file.Content));

            return $"{description}, saved to {path}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"{description}, not saved: {ex.Message}";
        }
    }

    // A line as long as base64topdf()'s, pasted, would fill the history
    private static string Shortened(string operation) =>
        operation.Length <= MaxOperationLength ? operation : $"{operation[..(MaxOperationLength - 1)]}…";

    private void AddToHistory(CalculatorHistoryEntryModel entry)
    {
        if (_history.Count == MaxHistory)
        {
            _history.RemoveAt(0);
        }

        _history.Add(entry);

        // Not a result as long as a pasted line's, such as base64()'s of one: only this run's, as for Up
        _recallStore?.SaveHistory([.. _history.Where(kept => kept.Result.Length <= CalculatorSuggester.MaxLength)]);
    }

    // The lines for Up stay: they're what was typed, not the results
    private void ClearHistory()
    {
        _history.Clear();
        _recallStore?.SaveHistory([]);
        _result = null;
        _showCurrent = () => _view.ShowResult(ClearedText);

        if (_historyShown)
        {
            ShowHistory();
        }
        else
        {
            _showCurrent();
        }
    }

    private void ShowHistory()
    {
        _view.ShowHistory(_history, NoHistoryText);
    }

    private void OnEvaluateRequested(object? sender, EventArgs e)
    {
        Evaluate();
    }

    private void OnToggleHistoryRequested(object? sender, EventArgs e)
    {
        ToggleHistory();
    }

    /// <summary>A line entered, unless it's the one entered last, so Up doesn't show it twice.</summary>
    private void Remember(string expression)
    {
        if (_entered.Count == 0 || _entered[^1] != expression)
        {
            _entered.Add(expression);

            if (_entered.Count > MaxRecalled)
            {
                _entered.RemoveAt(0);
            }

            // Not a pasted line, such as base64topdf()'s, which would make the file megabytes long: only this run's
            _recallStore?.Save([.. _entered.Where(line => line.Length <= CalculatorSuggester.MaxLength)]);
        }

        _recalled = -1;
    }

    /// <summary>
    ///     Up brings back the line entered before the one shown, the newest first; Down the one after it, and past the
    ///     newest, what was being typed.
    /// </summary>
    private void OnRecallRequested(object? sender, int direction)
    {
        if (_entered.Count == 0)
        {
            return;
        }

        if (direction < 0)
        {
            if (_recalled == 0)
            {
                return;
            }

            if (_recalled < 0)
            {
                _draft = _view.Expression;
            }

            _recalled = _recalled < 0 ? _entered.Count - 1 : _recalled - 1;
            Show(_entered[_recalled]);
        }
        else if (_recalled >= 0)
        {
            _recalled++;

            if (_recalled < _entered.Count)
            {
                Show(_entered[_recalled]);
            }
            else
            {
                _recalled = -1;
                Show(_draft);
            }
        }
    }

    private void Show(string expression)
    {
        int recalled = _recalled;

        _isRecalling = true;
        _view.SetExpression(expression, expression.Length);
        _isRecalling = false;
        _recalled = recalled;
    }

    private void HideSuggestions()
    {
        _suggestions = null;
        _view.HideSuggestions();
    }

    private void OnExpressionChanged(object? sender, EventArgs e)
    {
        // A line brought back is whole, so nothing is offered for it; a line typed starts from where it is
        if (_isRecalling)
        {
            HideSuggestions();

            return;
        }

        _recalled = -1;

        // The text to translate is words, not names: nothing to offer in it
        if (_translator is not null && CalculatorTranslation.IsTranslation(_view.Expression))
        {
            HideSuggestions();

            return;
        }

        _suggestions = CalculatorSuggester.Suggest(_view.Expression, _view.Caret, _utcNow(), _names);

        if (_suggestions is null)
        {
            _view.HideSuggestions();
        }
        else
        {
            _view.ShowSuggestions([.. _suggestions.Items.Select(item => item.Text)]);
        }
    }

    /// <summary>Writes the choice over what was typed of it; what follows it is offered next.</summary>
    private void OnSuggestionChosen(object? sender, int index)
    {
        if (_suggestions is not { } suggestions || index < 0 || index >= suggestions.Items.Count)
        {
            return;
        }

        string expression = _view.Expression;
        string insert = suggestions.Items[index].Insert;
        int end = Math.Min(suggestions.Start + suggestions.Length, expression.Length);

        _view.SetExpression(
            expression[..suggestions.Start] + insert + expression[end..],
            suggestions.Start + insert.Length);
    }
}
