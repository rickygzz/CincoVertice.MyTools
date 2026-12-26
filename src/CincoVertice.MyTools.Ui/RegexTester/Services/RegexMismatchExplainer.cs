using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.RegexTester.Models;

namespace CincoVertice.MyTools.Ui.RegexTester.Services;

/// <summary>
///     Tells why a pattern finds nothing in a text: a small change that would make it match (an option, a space at its
///     end, signs meant as text) or, with none, how far it gets. For that it runs the pattern cut after each of its parts, since
///     what matches whole matches cut too: the first cut that finds nothing has the part to look at.
/// </summary>
internal sealed class RegexMismatchExplainer
{
    /// <summary>The alternatives told at most.</summary>
    public const int MaxAlternatives = 5;

    private const int MaxQuoted = 25;

    // For all of it: it's run while the user types
    private static readonly TimeSpan _limit = TimeSpan.FromMilliseconds(500);

    private readonly RegexInputModel _input;
    private readonly RegexToken[] _tokens;
    private readonly Stopwatch _elapsed = Stopwatch.StartNew();
    private readonly List<RegexExplanationModel> _lines = [];

    private RegexMismatchExplainer(RegexInputModel input, RegexToken[] tokens)
    {
        _input = input;
        _tokens = tokens;
    }

    /// <param name="input">A pattern .NET can run, which finds nothing in its text.</param>
    public static IReadOnlyList<RegexExplanationModel> Explain(
        RegexInputModel input,
        IReadOnlyList<IReadOnlyList<RegexExplanationNode>> alternatives,
        IEnumerable<RegexToken> tokens)
    {
        var explainer = new RegexMismatchExplainer(input, [.. tokens]);

        explainer.Add("Why it finds nothing in the text:", isHeading: true);

        try
        {
            explainer.AddSmallChanges();

            // With one that makes it match, where it stops without it says nothing more
            if (explainer._lines.Count == 1)
            {
                explainer.AddPlaces(alternatives);
            }
        }
        catch (RegexMatchTimeoutException)
        {
            explainer.Add("It takes too long on this text to tell more: try it on a shorter one.");
        }

        if (explainer._lines.Count == 1)
        {
            explainer.Add("Each part is found, but not all of them together in one place.");
        }

        return explainer._lines;
    }

    private void Add(string text, bool isHeading = false) =>
        _lines.Add(new RegexExplanationModel(0, string.Empty, text, IsHeading: isHeading));

    private void Add(int start, int end, string meaning) =>
        _lines.Add(new RegexExplanationModel(
            0,
            RegexExplainer.Shown(_input.Pattern[start..end]),
            meaning,
            start,
            end - start));

    /// <returns>Null when it finds nothing, or can't be run on its own, as a \1 without its group.</returns>
    private Match? Find(RegexInputModel input)
    {
        TimeSpan left = _limit - _elapsed.Elapsed;

        if (left <= TimeSpan.Zero)
        {
            throw new RegexMatchTimeoutException();
        }

        try
        {
            Match match = new Regex(input.Pattern, RegexRunner.OptionsOf(input), left).Match(input.Text);

            return match.Success ? match : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private Match? Find(string pattern) => Find(_input with { Pattern = pattern });

    private void AddSmallChanges()
    {
        AddOptions();

        string pattern = _input.Pattern;
        string trimmed = pattern.Trim(' ');

        if (trimmed.Length > 0 && trimmed.Length < pattern.Length && Find(trimmed) is not null)
        {
            Add("It matches without the spaces at the pattern's start or end.");
        }

        if (pattern.Contains(@"\r\n") && Find(pattern.Replace(@"\r\n", @"\n")) is not null)
        {
            Add(@"It matches with \n instead of \r\n: lines end with \n alone here. \r?\n works with both.");
        }

        if (_input.Text.Contains(pattern, StringComparison.Ordinal))
        {
            Add($"The text has it exactly as written, but some of its signs mean something else in a pattern. "
                + $"To find it as text, write {Regex.Escape(pattern)}");
        }
    }

    // The fewest options that make it match
    private void AddOptions()
    {
        (string Name, bool IsOn, Func<RegexInputModel, RegexInputModel> TurnOn)[] options =
        [
            .. new (string Name, bool IsOn, Func<RegexInputModel, RegexInputModel> TurnOn)[]
            {
                ("Ignore case", _input.IgnoreCase, input => input with { IgnoreCase = true }),
                ("^ and $ at each line", _input.Multiline, input => input with { Multiline = true }),
                (". matches new lines too", _input.DotAll, input => input with { DotAll = true }),
            }.Where(option => !option.IsOn),
        ];

        // Each bit is an option
        foreach (IGrouping<int, int> choices in Enumerable
            .Range(1, (1 << options.Length) - 1)
            .GroupBy(choice => int.PopCount(choice))
            .OrderBy(choices => choices.Key))
        {
            bool isFound = false;

            foreach (int choice in choices)
            {
                var chosen = options.Where((_, i) => (choice & (1 << i)) != 0).ToList();

                if (Find(chosen.Aggregate(_input, (input, option) => option.TurnOn(input))) is not null)
                {
                    Add($"It matches with {string.Join(" and ", chosen.Select(option => $"\"{option.Name}\""))} ticked.");
                    isFound = true;
                }
            }

            if (isFound)
            {
                return;
            }
        }
    }

    private void AddPlaces(IReadOnlyList<IReadOnlyList<RegexExplanationNode>> alternatives)
    {
        // (?i) in an alternative goes on in those after it
        string options = string.Empty;

        for (int i = 0; i < alternatives.Count; i++)
        {
            IReadOnlyList<RegexExplanationNode> parts = alternatives[i];

            if (i == MaxAlternatives)
            {
                Add($"The other {alternatives.Count - i} choices aren't found either.");

                return;
            }

            if (parts.Count > 0)
            {
                string above = alternatives.Count == 1 ? string.Empty : $"{i + 1}.";

                // One of a single part is a step itself
                AddPlace(parts, parts[0].Start, parts[0].Start, options, string.Empty, above, parts.Count == 1 && above.Length > 0);
            }

            options += string.Concat(parts
                .Where(part => _tokens.Any(token => token.Kind == RegexTokenKind.Options && token.Start == part.Start))
                .Select(part => _input.Pattern[part.Start..part.End]));
        }
    }

    /// <param name="origin">Where the alternative starts in the pattern.</param>
    /// <param name="found">Up to where it's known to match.</param>
    /// <param name="closing">What closes the groups the parts are in.</param>
    private void AddPlace(
        IReadOnlyList<RegexExplanationNode> parts,
        int origin,
        int found,
        string options,
        string closing,
        string above,
        bool isStep = false)
    {
        string pattern = _input.Pattern;

        Match? FindUpTo(int end) => Find(options + pattern[origin..end] + closing);

        for (int i = 0; i < parts.Count; i++)
        {
            RegexExplanationNode part = parts[i];

            if (FindUpTo(part.End) is not null)
            {
                found = part.End;
                continue;
            }

            string step = isStep ? above.TrimEnd('.') : $"{above}{i + 1}";

            if (CanOpen(part))
            {
                AddPlace(part.Children, origin, found, options, ")" + closing, step + ".");

                return;
            }

            int from = part.Literal is not null && !part.IsQuantified ? LastFoundIn(part, FindUpTo) : part.Start;

            if (from > part.Start)
            {
                found = from;
            }

            Match? before = found > origin ? FindUpTo(found) : null;
            string what = from > part.Start ? $"this rest of step {step}" : $"step {step}";

            if (before is null)
            {
                Add(from, part.End, $"{what} isn't anywhere in the text");

                return;
            }

            int end = before.Index + before.Length;

            Add(origin, found, $"is found, first on line {LineOf(before.Index)}"
                + (before.Length > 0 ? $": \"{Quoted(before.Value)}\"" : string.Empty));
            Add(from, part.End, $"{what} isn't right after it: {WhatFollows(end)}{Elsewhere(from, part.End)}");

            return;
        }
    }

    // A group matched once, whose parts come one after the other
    private bool CanOpen(RegexExplanationNode part)
    {
        string pattern = _input.Pattern;

        if (part.Children.Count == 0
            || part.IsQuantified
            || pattern[part.Start] != '('
            || new[] { "(?!", "(?<!", "(?(" }.Any(start => string.CompareOrdinal(pattern, part.Start, start, 0, start.Length) == 0))
        {
            return false;
        }

        return !part.Children.Zip(part.Children.Skip(1)).Any(pair => pattern[pair.First.End..pair.Second.Start].Contains('|'));
    }

    // How much of a text is found: half of what's left each time
    private int LastFoundIn(RegexExplanationNode part, Func<int, Match?> findUpTo)
    {
        int[] ends =
        [
            part.Start,
            .. Enumerable.Range(part.Start + 1, part.End - part.Start - 1).Where(end =>
                !char.IsLowSurrogate(_input.Pattern[end])
                && !_tokens.Any(token => token.Kind == RegexTokenKind.Escape && token.Start < end && end < token.End)),
        ];
        int low = 0;
        int high = ends.Length;

        while (high - low > 1)
        {
            int middle = (low + high) / 2;

            if (findUpTo(ends[middle]) is not null)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return ends[low];
    }

    private string WhatFollows(int at)
    {
        if (at >= _input.Text.Length)
        {
            return "the text ends there";
        }

        string rest = _input.Text[at..].Split('\n', 2)[0].TrimEnd('\r');

        return rest.Length == 0 ? "the line ends there" : $"the text goes on with \"{Quoted(rest)}\"";
    }

    private string Elsewhere(int start, int end) =>
        Find(_input.Pattern[start..end]) is { Length: > 0 } match
            ? $". On its own it's on line {LineOf(match.Index)}"
            : string.Empty;

    private string LineOf(int at) => (_input.Text.AsSpan(0, at).Count('\n') + 1).ToString(CultureInfo.CurrentCulture);

    private static string Quoted(string text)
    {
        string oneLine = text.Replace("\r\n", "↵").Replace('\n', '↵').Replace('\t', '→');

        return oneLine.Length > MaxQuoted ? oneLine[..MaxQuoted] + "…" : oneLine;
    }
}
