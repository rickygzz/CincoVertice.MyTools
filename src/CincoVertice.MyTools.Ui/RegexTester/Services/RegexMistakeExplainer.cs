using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.RegexTester.Models;

namespace CincoVertice.MyTools.Ui.RegexTester.Services;

/// <summary>
///     Tells the mistake that keeps .NET from reading a pattern: the part that has it, and what to write instead. .NET
///     says what's wrong and where it stopped reading, which for a ( or [ never closed is the end, not where it opened.
/// </summary>
public static class RegexMistakeExplainer
{
    public static IReadOnlyList<RegexExplanationModel> Explain(string pattern, RegexParseException mistake)
    {
        (int start, int end, string meaning) = Find(pattern, mistake);

        return
        [
            new(0, string.Empty, "The pattern can't be used yet, because of this:", IsHeading: true),
            new(0, RegexExplainer.Shown(pattern[start..end]), meaning, start, end - start),
        ];
    }

    private static (int Start, int End, string Meaning) Find(string pattern, RegexParseException mistake)
    {
        int at = Math.Clamp(mistake.Offset, 0, pattern.Length);

        // The character read last, and the \ or ( that starts what was being read
        int last = Math.Max(at - 1, 0);
        int escape = LastIndexOf('\\');
        int group = LastIndexOf('(');
        string sign = pattern[last..at];

        return mistake.Error switch
        {
            RegexParseError.InsufficientClosingParentheses => (
                OpenAt(pattern, '(') ?? last,
                pattern.Length,
                "its ( is never closed: add a ) where the group ends, or write \\( for the character"),
            RegexParseError.InsufficientOpeningParentheses => (
                last,
                at,
                "closes a group that was never opened: take it out, or write \\) for the character"),
            RegexParseError.UnterminatedBracket => (
                OpenAt(pattern, '[') ?? last,
                pattern.Length,
                "its [ is never closed: add a ] where the set ends, or write \\[ for the character"),
            RegexParseError.UnterminatedComment => (group, pattern.Length, "the comment is never closed: add a )"),
            RegexParseError.NestedQuantifiersNotParenthesized => (
                last,
                at,
                sign == "+"
                    ? "a count right after another: keep one. .NET has no ++ or *+; (?>a+) is its way to write a++"
                    : $"a count right after another: keep one, or write \\{sign} for the character"),
            RegexParseError.QuantifierAfterNothing => (
                last,
                at,
                $"has nothing before it to repeat: write .{sign} for any characters, or \\{sign} for the character"),
            RegexParseError.ReversedQuantifierRange => (
                LastIndexOf('{'),
                at,
                "the smaller number goes first, as {2,5}"),
            RegexParseError.QuantifierOrCaptureGroupOutOfRange => (last, at, "the number is too large"),
            RegexParseError.UnescapedEndingBackslash => (
                last,
                at,
                "a \\ at the end has nothing after it: take it out, or write \\\\ for the character"),
            RegexParseError.ReversedCharacterRange => (
                Math.Max(LastIndexOf('-', at - 2) - 1, 0),
                at,
                "the range is backwards: its first character goes before its last, as a-z; for a - write \\-"),
            RegexParseError.ShorthandClassInCharacterRange => (
                escape,
                at,
                "is a set of characters, so it can't be the end of a range: write \\- for the - before it"),
            RegexParseError.ExclusionGroupNotLast => (last, at, "nothing can go after a set taken out with -[ ]"),
            RegexParseError.UnrecognizedEscape => (
                escape,
                at,
                $"means nothing: write {sign} for the character, or \\\\{sign} for a \\ before it"),
            RegexParseError.InsufficientOrInvalidHexDigits => (
                escape,
                Math.Max(at, Math.Min(escape + 2, pattern.Length)),
                "needs hexadecimal digits after it: \\x takes 2, as \\x41, and \\u takes 4, as \\u0041"),
            RegexParseError.UnrecognizedControlCharacter or RegexParseError.MissingControlCharacter => (
                escape,
                at,
                "\\c needs a letter after it, as \\cC for Ctrl+C"),
            RegexParseError.InvalidUnicodePropertyEscape
                or RegexParseError.MalformedUnicodePropertyEscape
                or RegexParseError.UnrecognizedUnicodeProperty => (
                escape,
                at,
                "isn't a kind of character .NET knows: as \\p{L} for letters, or \\p{Lu} for capital ones"),
            RegexParseError.MalformedNamedReference => (
                escape,
                Math.Min(escape + 2, pattern.Length),
                "needs a group's name after it, as \\k<name>"),
            RegexParseError.UndefinedNamedReference or RegexParseError.UndefinedNumberedReference => (
                Math.Max(escape, group),
                at,
                "refers to a group the pattern doesn't have"),
            RegexParseError.CaptureGroupNameInvalid or RegexParseError.CaptureGroupOfZero => (
                group,
                at,
                "the group's name must be letters, digits or _, not starting with a digit, or a number from 1"),
            RegexParseError.InvalidGroupingConstruct => (
                group,
                at,
                pattern[group..].StartsWith("(?P", StringComparison.Ordinal)
                    ? ".NET writes a named group without the P: (?<name>…), and \\k<name> to refer to it"
                    : "isn't a kind of group: (?:…), (?<name>…), (?=…), (?!…), (?<=…) and (?<!…) are; "
                        + "for the characters write \\(\\?"),
            _ => (last, at, WithoutPlace(mistake)),
        };

        int LastIndexOf(char character, int? from = null) =>
            pattern.Length == 0 ? 0 : Math.Max(pattern.LastIndexOf(character, Math.Max(from ?? last, 0)), 0);
    }

    // .NET's words, after "Invalid pattern '...' at offset 3. "
    private static string WithoutPlace(RegexParseException mistake)
    {
        string place = $"{mistake.Offset}. ";
        int at = mistake.Message.LastIndexOf(place, StringComparison.Ordinal);

        return at < 0 ? mistake.Message : mistake.Message[(at + place.Length)..];
    }

    /// <summary>Where the last ( or [ that nothing closes is; a ( inside [ ] or after a \ is only text.</summary>
    private static int? OpenAt(string pattern, char sign)
    {
        var groups = new Stack<int>();
        var sets = new Stack<int>();

        for (int i = 0; i < pattern.Length; i++)
        {
            switch (pattern[i])
            {
                case '\\':
                    i++;
                    break;
                case '[' when sets.Count == 0 || pattern[i - 1] == '-':
                    sets.Push(i);

                    // A ] first in the set is only text
                    i += i + 1 < pattern.Length && pattern[i + 1] == '^' ? 1 : 0;
                    i += i + 1 < pattern.Length && pattern[i + 1] == ']' ? 1 : 0;
                    break;
                case ']' when sets.Count > 0:
                    sets.Pop();
                    break;
                case '(' when sets.Count == 0:
                    groups.Push(i);
                    break;
                case ')' when sets.Count == 0 && groups.Count > 0:
                    groups.Pop();
                    break;
            }
        }

        Stack<int> open = sign == '(' ? groups : sets;

        return open.Count > 0 ? open.Peek() : null;
    }
}
