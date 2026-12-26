using CincoVertice.MyTools.Ui.RegexTester.Interfaces;
using CincoVertice.MyTools.Ui.RegexTester.Models;
using CincoVertice.MyTools.Ui.RegexTester.Services;
using CincoVertice.MyTools.Ui.RegexTester.Views;

namespace CincoVertice.MyTools.Ui.RegexTester.Presenters;

/// <summary>
///     Runs the pattern on the text at each pause in typing (<see cref="RegexRunner"/>) and shows what it gives: the
///     matches colored in the text, every other one in another color, and each group in its own over them; a row per
///     match and per group; and the text replaced, what each match became in its match's color. The pattern and
///     the replacement are told in words too (<see cref="RegexExplainer"/>). What was written and the
///     window's size are kept for the next window.
/// </summary>
public sealed class RegexTesterPresenter
{
    // A value longer than this is cut in the list, where it's one line
    public const int MaxShownLength = 200;

    private readonly IRegexTesterView _view;
    private readonly IRegexTesterSettingsStore _settings;

    // The replacement and the text replaced, as run last
    private string _replacement = string.Empty;
    private string? _replaced;

    public RegexTesterPresenter(IRegexTesterView view, IRegexTesterSettingsStore settings)
    {
        _view = view;
        _settings = settings;

        _view.InputChanged += (_, _) => OnInputChanged();
        _view.RowChosen += (_, row) => OnRowChosen(row);
        _view.PieceChosen += (_, request) => OnPieceChosen(request);
        _view.ExampleChosen += (_, example) => OnExampleChosen(example);
        _view.ExplanationChosen += (_, line) => OnExplanationChosen(line);
        _view.CopyResultRequested += (_, _) => OnCopyResultRequested();
        _view.CopyInputRequested += (_, isReplacement) => OnCopyInputRequested(isReplacement);
        _view.WindowChanged += (_, window) => _settings.SaveWindow(window);
    }

    public void Start()
    {
        if (_settings.LoadWindow() is RegexWindowModel window)
        {
            _view.ShowWindow(window);
        }

        _view.ShowInput(_settings.Load() ?? new RegexInputModel(string.Empty, string.Empty));
        Update(save: false);
    }

    /// <summary>Each match, then its groups, as the list shows them.</summary>
    public static IReadOnlyList<RegexRowModel> RowsOf(RegexResultModel result) =>
    [
        .. result.Matches.SelectMany(match => (IEnumerable<RegexRowModel>)
        [
            new RegexRowModel(
                $"Match {match.Number}",
                Shown(match.Value),
                Place(match.Index, match.Length),
                match.Index,
                match.Length,
                IsGroup: false),
            .. match.Groups.Select(group => group.Success
                ? new RegexRowModel(
                    NameOf(group),
                    Shown(group.Value),
                    Place(group.Index, group.Length),
                    group.Index,
                    group.Length,
                    IsGroup: true)
                : new RegexRowModel(NameOf(group), "(took no part)", string.Empty, -1, 0, IsGroup: true)),
        ]),
    ];

    /// <summary>The matches, every other one as the other kind, each followed by its groups, which go over it.</summary>
    public static IReadOnlyList<RegexHighlightModel> HighlightsOf(RegexResultModel result) =>
    [
        .. result.Matches.SelectMany(match => (IEnumerable<RegexHighlightModel>)
        [
            new RegexHighlightModel(
                match.Index,
                match.Length,
                KindOf(match.Number)),
            .. match.Groups
                .Where(group => group.Success && group.Length > 0)
                .Select(group => new RegexHighlightModel(
                    group.Index,
                    group.Length,
                    RegexHighlightKind.Group,
                    group.Number)),
        ]),
    ];

    /// <summary>What each match became, in its match's color; nothing for one that became no text.</summary>
    public static IReadOnlyList<RegexHighlightModel> ReplacedHighlightsOf(RegexResultModel result) =>
    [
        .. result.Replacements
            .Where(part => part.Length > 0)
            .Select(part => new RegexHighlightModel(part.Start, part.Length, KindOf(part.Number))),
    ];

    public static string StatusOf(RegexInputModel input, RegexResultModel result)
    {
        if (result.Error is string error)
        {
            return result.IsMistake ? $"{error} See In words (Ctrl+3)" : error;
        }

        if (input.Pattern.Length == 0)
        {
            return "Write a pattern to see what it matches.";
        }

        int count = result.Matches.Count;
        string matches = count switch
        {
            0 => input.Text.Length > 0 ? "No match: In words (Ctrl+3) says why" : "No match",
            1 => "1 match",
            _ => $"{count} matches",
        };

        return result.HasMore ? $"{matches} shown; there are more" : matches;
    }

    /// <summary>What to say of VS Code after the matches; nothing when it isn't checked.</summary>
    public static string StatusOf(RegexCompatibilityModel? vsCode) => vsCode switch
    {
        null => string.Empty,
        { IsRefused: true } => ". VS Code can't use it: see In words (Ctrl+3)",
        { IsSame: false } => ". VS Code does it differently: see In words (Ctrl+3)",
        _ => ". Works in VS Code",
    };

    private static RegexHighlightKind KindOf(int number) =>
        number % 2 == 1 ? RegexHighlightKind.Match : RegexHighlightKind.OtherMatch;

    private static string NameOf(RegexGroupModel group) =>
        group.Name is string name ? $"  {name}" : $"  Group {group.Number}";

    // Where a part is, as .NET counts: from 0
    private static string Place(int index, int length) => $"at {index}, {length} long";

    // On one line: new lines and tabs as signs, and cut when long
    private static string Shown(string value)
    {
        if (value.Length == 0)
        {
            return "(empty)";
        }

        string oneLine = value.Replace("\r\n", "↵").Replace('\n', '↵').Replace('\r', '↵').Replace('\t', '→');

        return oneLine.Length > MaxShownLength ? oneLine[..MaxShownLength] + "…" : oneLine;
    }

    private void Update(bool save)
    {
        RegexInputModel input = _view.Input;
        RegexResultModel result = RegexRunner.Run(input);
        RegexCompatibilityModel? vsCode = VsCodeRegexChecker.Check(input);

        _view.ShowHighlights(HighlightsOf(result));
        _view.ShowRows(RowsOf(result));
        _view.ShowStatus(
            StatusOf(input, result) + StatusOf(vsCode),
            isProblem: result.Error is not null || vsCode is { IsRefused: true });
        _view.ShowReplaced(result.Replaced, ReplacedHighlightsOf(result));
        _view.ShowExplanation(RegexExplainer.Explain(
            input,
            isUnmatched: result.Error is null && result.Matches.Count == 0));
        _replacement = input.Replacement;
        _replaced = result.Replaced;

        if (save)
        {
            _settings.Save(input);
        }
    }

    // A replacement being written shows what it gives, and one emptied the matches again; anything else leaves the tab
    private void OnInputChanged()
    {
        string before = _replacement;

        Update(save: true);

        if (_replacement != before)
        {
            _view.ShowResultTab(_replacement.Length > 0);
        }
    }

    private void OnExplanationChosen(RegexExplanationModel line)
    {
        if (line.Part.Length > 0)
        {
            _view.SelectPart(line.IsReplacement, line.Start, line.Length);
        }
    }

    // With Windows' line breaks, which the text box doesn't keep
    private void OnCopyResultRequested()
    {
        if (!string.IsNullOrEmpty(_replaced))
        {
            _view.WriteClipboard(_replaced.ReplaceLineEndings(Environment.NewLine));
            _view.ShowStatus("Result copied.", isProblem: false);
        }
    }

    private void OnCopyInputRequested(bool isReplacement)
    {
        string text = isReplacement ? _view.Input.Replacement : _view.Input.Pattern;

        if (text.Length > 0)
        {
            _view.WriteClipboard(text);
            _view.ShowStatus(isReplacement ? "Replacement copied." : "Pattern copied.", isProblem: false);
        }
    }

    // The pattern written is run as any change is, once the view tells of it
    private void OnPieceChosen(RegexPieceRequestModel request) =>
        _view.ShowPattern(RegexPatternBuilder.Insert(request), request.Piece.IsPerLine);

    /// <summary>
    ///     What an example writes: its pattern, options and replacement, on the user's own text, or on the example's when
    ///     there's none.
    /// </summary>
    public static RegexInputModel WithExample(RegexInputModel input, RegexExampleModel example) => new(
        example.Pattern,
        input.Text.Length == 0 ? example.Sample : input.Text,
        example.Replacement,
        example.IgnoreCase,
        example.Multiline,
        example.DotAll,
        input.ChecksVsCode);

    private void OnExampleChosen(RegexExampleModel example)
    {
        _view.ShowInput(WithExample(_view.Input, example));
        Update(save: true);
    }

    private void OnRowChosen(RegexRowModel row)
    {
        if (row.Start >= 0)
        {
            _view.SelectText(row.Start, row.Length);
        }
    }
}
