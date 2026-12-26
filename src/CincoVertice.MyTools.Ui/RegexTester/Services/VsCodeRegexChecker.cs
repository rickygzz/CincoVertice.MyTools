using System.Globalization;
using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.RegexTester.Models;

namespace CincoVertice.MyTools.Ui.RegexTester.Services;

/// <summary>
///     Tells what Visual Studio Code would refuse of a pattern .NET runs, or do another way. Its find in a file is
///     JavaScript's, in Unicode mode, which refuses every \ it doesn't need; its search in all files takes only what
///     JavaScript does, then runs it with ripgrep, whose PCRE2 needs a limit to a look behind. The rules were checked
///     with both programs, as VS Code runs them.
/// </summary>
public static partial class VsCodeRegexChecker
{
    // PCRE2's, in characters
    private const int MaxLookBehind = 255;

    /// <returns>Null when it isn't asked for, or .NET can't run the pattern either.</returns>
    public static RegexCompatibilityModel? Check(RegexInputModel input)
    {
        if (!input.ChecksVsCode || input.Pattern.Length == 0)
        {
            return null;
        }

        Regex regex;
        var parser = default(RegexPatternParser);

        try
        {
            RegexOptions options = RegexRunner.OptionsOf(input);

            regex = new Regex(input.Pattern, options);
            parser = new RegexPatternParser(input.Pattern, regex);
            _ = parser.Parse(options);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            return null;
        }

        RegexToken[] tokens = [.. parser.Tokens];
        IReadOnlyDictionary<int, int> numbers = NumbersOf(input.Pattern, tokens, regex);
        List<RegexExplanationModel> refused = [.. Refused(input.Pattern, tokens)];
        List<RegexExplanationModel> different =
        [
            .. Different(input, tokens, numbers),
            .. InReplacement(input.Replacement, regex, numbers),
        ];

        List<RegexExplanationModel> lines = [];

        AddLines(lines, "VS Code can't use this pattern:", refused);
        AddLines(lines, refused.Count > 0 ? "It would also do this differently:" : "VS Code does this differently:", different);

        if (lines.Count == 0)
        {
            lines.Add(Heading("Works in VS Code, in its search and in a file's find."));
        }

        return new RegexCompatibilityModel(refused.Count > 0, refused.Count + different.Count == 0, lines);
    }

    private static RegexExplanationModel Heading(string text) => new(0, string.Empty, text, IsHeading: true);

    private static void AddLines(
        List<RegexExplanationModel> lines,
        string heading,
        IReadOnlyList<RegexExplanationModel> problems)
    {
        if (problems.Count > 0)
        {
            lines.Add(Heading(heading));
            lines.AddRange(problems.Select((problem, i) =>
                problem with { Number = (i + 1).ToString(CultureInfo.InvariantCulture) }));
        }
    }

    private static RegexExplanationModel Line(string text, int start, int end, string meaning, bool isReplacement = false) =>
        new(0, RegexExplainer.Shown(text[start..end]), meaning, start, end - start, isReplacement);

    private static IEnumerable<RegexExplanationModel> Refused(string pattern, RegexToken[] tokens)
    {
        var names = new HashSet<string>();

        foreach (RegexToken token in tokens)
        {
            string text = pattern[token.Start..token.End];
            string? problem = token.Kind switch
            {
                RegexTokenKind.Text => text is "{" or "}" or "]" ? $"needs a \\ to be text: \\{text}" : null,
                RegexTokenKind.Comment => "it has no comments: take it out",
                RegexTokenKind.Options => OfOptions(text),
                RegexTokenKind.Group => OfGroup(text, token.MaxLength, names),
                RegexTokenKind.Counted => OfCounted(text),
                RegexTokenKind.Reference => OfReference(text),
                RegexTokenKind.Escape => OfEscape(text, isInSet: false),
                RegexTokenKind.SetEscape => OfEscape(text, isInSet: true),
                RegexTokenKind.SetText => $"needs a \\ to be text here: \\{text}",
                RegexTokenKind.SetSubtraction =>
                    "it can't take characters out of a [ ]: list those that stay, or put (?![…]) before it",
                _ => null,
            };

            if (problem is not null)
            {
                // Only the start of a group: what's inside has its own lines
                int end = token.Kind == RegexTokenKind.Group && !text.StartsWith("(?<=") && !text.StartsWith("(?<!")
                    ? token.Start + GroupStart().Match(text).Length
                    : token.End;

                yield return Line(pattern, token.Start, end, problem);
            }
        }
    }

    private static string OfOptions(string text) => text switch
    {
        "(?i)" => "take it out and turn off its Match Case button (Aa), or write (?i:…) around the part",
        "(?m)" => "take it out: ^ and $ always match at each line there",
        "(?s)" => "take it out, and write [\\s\\S] for any character, line breaks too",
        _ => "it takes options only for a part, as (?i:…)",
    };

    private static string? OfGroup(string text, long? maxLength, HashSet<string> names)
    {
        if (text.StartsWith("(?<=") || text.StartsWith("(?<!"))
        {
            return maxLength is null
                ? "its search needs a limit to what comes before: as {0,20} instead of *, or {1,20} instead of +"
                : maxLength > MaxLookBehind
                    ? $"its search looks at most {MaxLookBehind} characters before"
                    : null;
        }

        if (text.StartsWith("(?>"))
        {
            return "it has no (?>…): write (?:…), which can match in more ways";
        }

        if (text.StartsWith("(?("))
        {
            return "it has no conditions: write the two cases with |";
        }

        if (GroupName().Match(text) is { Success: true } name)
        {
            string written = name.Groups["name"].Value;

            return written.Contains('-')
                ? "it can't take back what a group kept"
                : char.IsAsciiDigit(written[0])
                    ? "a group's name can't start with a digit: give it a name, or none"
                    : text[2] == '\''
                        ? $"write the name between < and >: (?<{written}>…)"
                        : names.Add(written) ? null : $"it takes the name {written} only once";
        }

        if (text.StartsWith("(?") && text[2] is not (':' or '=' or '!') && !PartOptions().IsMatch(text))
        {
            return "of the options for a part, it takes only i, m and s, in small letters";
        }

        return null;
    }

    // Places and look arounds take no text, and JavaScript repeats none
    private static string? OfCounted(string text) =>
        text is "^" or "$" or "\\b" or "\\B" || LookAround().IsMatch(text)
            ? "it can't repeat what takes no text: take out the count after it"
            : null;

    private static string? OfReference(string text) =>
        char.IsAsciiDigit(text[1]) || JavaScriptNameReference().IsMatch(text)
            ? null
            : $"write it as {(char.IsAsciiDigit(NameIn(text)[0]) ? $"\\{NameIn(text)}" : $"\\k<{NameIn(text)}>")}";

    // \k<name>, \k'name', \<name> or \'name'
    private static string NameIn(string reference) => reference[(reference[1] == 'k' ? 3 : 2)..^1];

    private static string? OfEscape(string text, bool isInSet)
    {
        char letter = text[1];

        switch (letter)
        {
            case 'A':
                return "it has no \\A: ^ is the closest, the start of any line";

            case 'Z' or 'z':
                return $"it has no \\{letter}: $ is the closest, the end of any line";

            case 'G':
                return "it has no \\G, where the match before ended";

            case 'a':
                return "write it as \\x07";

            case 'e':
                return "write it as \\x1B";

            case 'p' or 'P':
                return CategoryName().IsMatch(text)
                    ? null
                    : "it doesn't know .NET's names of blocks: write the range, as [\\u0370-\\u03FF]";

            case 'c':
                return char.IsAsciiLetter(text[2]) ? null : "after \\c it takes only a letter: write it as \\x and its code";

            case '0' when text.Length == 2:
            case 'd' or 'D' or 'w' or 'W' or 's' or 'S' or 'b' or 't' or 'n' or 'r' or 'f' or 'v' or 'x' or 'u':
            case 'B' when !isInSet:
            case '-' when isInSet:
            case '^' or '$' or '\\' or '.' or '*' or '+' or '?' or '(' or ')' or '[' or ']' or '{' or '}' or '|' or '/':
                return null;

            default:
                return char.IsAsciiDigit(letter)
                    ? "it has no octal codes: write it as \\x and two hex digits"
                    : $"it refuses a \\ that isn't needed: write {(letter == ' ' ? "only the space" : letter)}";
        }
    }

    private static IEnumerable<RegexExplanationModel> Different(
        RegexInputModel input,
        RegexToken[] tokens,
        IReadOnlyDictionary<int, int> numbers)
    {
        string pattern = input.Pattern;
        bool isEdgeTold = input.Multiline;
        bool isDotTold = !input.DotAll;

        foreach (RegexToken token in tokens)
        {
            string text = pattern[token.Start..token.End];

            // Once each: they'd be the same line over and over
            if (token.Kind == RegexTokenKind.Sign && text is "^" or "$" && !isEdgeTold)
            {
                isEdgeTold = true;

                yield return Line(
                    pattern,
                    token.Start,
                    token.End,
                    $"the {(text == "^" ? "start" : "end")} of any line there: tick ^ and $ at each line to see the same here");
            }
            else if (token.Kind == RegexTokenKind.Sign && text == "." && !isDotTold)
            {
                isDotTold = true;

                yield return Line(pattern, token.Start, token.End, "never a line break there: write [\\s\\S] for any character");
            }
            else if (token.Kind == RegexTokenKind.Set && SetOperation().Match(text) is { Success: true } sign)
            {
                yield return Line(
                    pattern,
                    token.Start,
                    token.End,
                    $"its search takes {sign.Value} in [ ] as a sign of its own: write that character once");
            }
            else if (token.Kind == RegexTokenKind.Reference
                && int.TryParse(text.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int number)
                && numbers.TryGetValue(number, out int there)
                && there != number)
            {
                yield return Line(
                    pattern, token.Start, token.End, $"another group there, where this one is \\{there}: {WhyNumbers}");
            }
        }
    }

    private const string WhyNumbers = "it counts named groups in order with the rest, not after them";

    private static IEnumerable<RegexExplanationModel> InReplacement(
        string replacement,
        Regex regex,
        IReadOnlyDictionary<int, int> numbers)
    {
        for (int at = 0; at < replacement.Length; at++)
        {
            // As .NET, $$ is one $; and \ is only text here, but not there
            if (replacement[at] == '\\')
            {
                if (at + 1 < replacement.Length && ReplacementEscape(replacement[at + 1]) is string meaning)
                {
                    yield return Line(
                        replacement, at, at + 2, $"{meaning} there, and only text here: write \\\\ there for a \\", isReplacement: true);
                    at++;
                }

                continue;
            }

            if (replacement[at] != '$' || at + 1 == replacement.Length)
            {
                continue;
            }

            if (replacement[at + 1] == '$')
            {
                at++;
                continue;
            }

            if (RegexExplainer.ReadReference(replacement, at, regex) is not (int length, _))
            {
                continue;
            }

            string text = replacement[at..(at + length)];

            if (OfReplacementReference(text, regex, numbers) is string problem)
            {
                yield return Line(replacement, at, at + length, problem, isReplacement: true);
            }

            at += length - 1;
        }
    }

    private static string? ReplacementEscape(char letter) => letter switch
    {
        'n' => "a line break",
        't' => "a tab",
        '\\' => "one \\",
        'u' or 'U' => "capital letters for the group after it",
        'l' or 'L' => "small letters for the group after it",
        _ => null,
    };

    private static string? OfReplacementReference(string text, Regex regex, IReadOnlyDictionary<int, int> numbers)
    {
        switch (text)
        {
            case "$&" or "$0":
                return null;

            case "$_" or "$+":
                return "only text there";

            case "$`" or "$'":
                return "only text there in a file's find: just its search knows it";
        }

        bool isBraced = text[1] == '{';
        string name = isBraced ? text[2..^1] : text[1..];
        int number = char.IsAsciiDigit(name[0])
            ? int.Parse(name, NumberStyles.None, CultureInfo.InvariantCulture)
            : regex.GroupNumberFromName(name);
        int there = numbers.GetValueOrDefault(number, number);

        return isBraced ? $"only text there: write ${there}"
            : there != number ? $"another group there, where this one is ${there}: {WhyNumbers}"
            : name[0] == '0' ? $"the whole match there: write ${there}"
            : null;
    }

    // Each group's number here, and there: .NET numbers the named ones after the rest, JavaScript all of them in order
    private static Dictionary<int, int> NumbersOf(string pattern, RegexToken[] tokens, Regex regex)
    {
        var numbers = new Dictionary<int, int> { [0] = 0 };
        int unnamed = 0;
        int there = 0;

        foreach (RegexToken token in tokens.Where(token => token.Kind == RegexTokenKind.Group))
        {
            string text = pattern[token.Start..token.End];

            if (!text.StartsWith("(?"))
            {
                numbers.TryAdd(++unnamed, ++there);
            }
            else if (GroupName().Match(text) is { Success: true } name)
            {
                there++;

                if (regex.GroupNumberFromName(name.Groups["name"].Value) is int number and > 0)
                {
                    numbers.TryAdd(number, there);
                }
            }
        }

        return numbers;
    }

    [GeneratedRegex(@"^\(\?(<(?![=!])|')(?<name>[^>']+)[>']")]
    private static partial Regex GroupName();

    [GeneratedRegex(@"^\(\?(?:[<'][^>']*[>']|[A-Za-z+-]*:|.)")]
    private static partial Regex GroupStart();

    // Each letter once, and at least one
    [GeneratedRegex(@"^\(\?(?=[ims-]*[ims])(?!\w*-?\w*(\w)[\w-]*\1[\w-]*:)[ims]*(-[ims]*)?:")]
    private static partial Regex PartOptions();

    [GeneratedRegex(@"^\(\?<?[=!]")]
    private static partial Regex LookAround();

    [GeneratedRegex(@"^\\k<[^\d>][^>]*>$")]
    private static partial Regex JavaScriptNameReference();

    // A category of Unicode: \p{L}, \p{Lu}
    [GeneratedRegex(@"^\\[pP]\{[A-Z][a-z]?\}$")]
    private static partial Regex CategoryName();

    // Of ripgrep's own engine: both, one but not the other, either but not both
    [GeneratedRegex("&&|--|~~")]
    private static partial Regex SetOperation();
}
