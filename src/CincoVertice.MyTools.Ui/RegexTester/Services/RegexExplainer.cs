using System.Text;
using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.RegexTester.Models;

namespace CincoVertice.MyTools.Ui.RegexTester.Services;

/// <summary>
///     Tells a pattern and its replacement in words, a line per part, with what's inside a group under it. It says what
///     the parts mean with the options ticked: ^ is the start of each line only with that one.
///     A pattern that has a mistake, or finds nothing, is told why (<see cref="RegexMistakeExplainer"/>,
///     <see cref="RegexMismatchExplainer"/>).
/// </summary>
public static class RegexExplainer
{
    /// <summary>A longer part is cut: it's there to be recognized, and the lines under it tell all of it.</summary>
    public const int MaxPartLength = 40;

    /// <param name="isUnmatched">Whether it finds nothing in its text, to tell why first.</param>
    public static IReadOnlyList<RegexExplanationModel> Explain(RegexInputModel input, bool isUnmatched = false)
    {
        if (input.Pattern.Length == 0)
        {
            return [Heading("Write a pattern to read it in words.")];
        }

        Regex regex;
        IReadOnlyList<IReadOnlyList<RegexExplanationNode>> alternatives;
        RegexCompatibilityModel? compatibility = VsCodeRegexChecker.Check(input);
        IReadOnlyList<RegexExplanationModel> mismatch = [];

        try
        {
            RegexOptions options = RegexRunner.OptionsOf(input);

            regex = new Regex(input.Pattern, options);
            
            var parser = new RegexPatternParser(input.Pattern, regex);

            alternatives = parser.Parse(options);

            if (isUnmatched && input.Text.Length > 0)
            {
                mismatch = RegexMismatchExplainer.Explain(input, alternatives, parser.Tokens);
            }
        }
        catch (RegexParseException ex)
        {
            return RegexMistakeExplainer.Explain(input.Pattern, ex);
        }
        catch (FormatException ex)
        {
            return [Heading(ex.Message)];
        }

        List<RegexExplanationModel> lines =
        [
            .. mismatch,
            .. compatibility?.Lines ?? [],
            Heading(alternatives.Count > 1 ? "The pattern finds one of these:" : "The pattern finds, in order:"),
        ];

        AddLines(lines, RegexPatternParser.LinesOf(alternatives, 0), string.Empty, 0, input.Pattern);

        if (input.Replacement.Length > 0)
        {
            lines.Add(Heading("Each match is replaced with, in order:"));
            AddReplacement(lines, input.Replacement, regex);
        }

        return lines;
    }

    private static RegexExplanationModel Heading(string text) => new(0, string.Empty, text, IsHeading: true);

    private static void AddLines(
        List<RegexExplanationModel> lines,
        IReadOnlyList<RegexExplanationNode> parts,
        string above,
        int level,
        string pattern)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            RegexExplanationNode part = parts[i];
            string number = $"{above}{i + 1}";

            lines.Add(new RegexExplanationModel(
                level,
                Shown(pattern[part.Start..part.End]),
                part.Meaning,
                part.Start,
                part.End - part.Start) { Number = number });
            AddLines(lines, part.Children, number + ".", level + 1, pattern);
        }
    }

    // Spaces at its ends would look like none
    internal static string Shown(string part)
    {
        string oneLine = part.Replace("\r\n", "↵").Replace('\n', '↵').Replace('\r', '↵').Replace('\t', '→');

        int leading = oneLine.Length - oneLine.TrimStart(' ').Length;
        string trimmed = oneLine.Trim(' ');
        int trailing = oneLine.Length - leading - trimmed.Length;

        oneLine = new string('␣', leading) + trimmed + new string('␣', trailing);

        return oneLine.Length > MaxPartLength ? oneLine[..MaxPartLength] + "…" : oneLine;
    }

    // As .NET reads it: a $ that names nothing it knows is only text
    private static void AddReplacement(List<RegexExplanationModel> lines, string replacement, Regex regex)
    {
        var text = new StringBuilder();
        int textStart = 0;
        int step = 0;
        int at = 0;

        void Add(int start, int end, string meaning) => lines.Add(
            new RegexExplanationModel(0, Shown(replacement[start..end]), meaning, start, end - start, IsReplacement: true)
            {
                Number = $"{++step}",
            });

        void AddText()
        {
            if (text.Length > 0)
            {
                Add(textStart, at, RegexWords.OfText(text.ToString()));
                text.Clear();
            }
        }

        while (at < replacement.Length)
        {
            if (ReadReference(replacement, at, regex) is (int length, string meaning))
            {
                AddText();
                Add(at, at + length, meaning);
                at += length;
                textStart = at;
            }
            else
            {
                text.Append(replacement[at]);

                // $$ writes one $
                at += replacement[at] == '$' && at + 1 < replacement.Length && replacement[at + 1] == '$' ? 2 : 1;
            }
        }

        AddText();
    }

    internal static (int Length, string Meaning)? ReadReference(string replacement, int at, Regex regex)
    {
        if (replacement[at] != '$' || at + 1 == replacement.Length)
        {
            return null;
        }

        string? sign = replacement[at + 1] switch
        {
            '&' => "the whole match",
            '`' => "all the text before the match",
            '\'' => "all the text after the match",
            '_' => "the whole text",
            '+' => "what the last group matched",
            _ => null,
        };

        if (sign is not null)
        {
            return (2, sign);
        }

        bool isBraced = replacement[at + 1] == '{';
        int start = at + (isBraced ? 2 : 1);
        int end = start;

        if (isBraced)
        {
            end = replacement.IndexOf('}', start);
        }
        else
        {
            while (end < replacement.Length && char.IsAsciiDigit(replacement[end]))
            {
                end++;
            }
        }

        if (end <= start)
        {
            return null;
        }

        string name = replacement[start..end];

        // $01 is group 1 too
        int number = int.TryParse(name, out int parsed) && name.All(char.IsAsciiDigit)
            ? parsed
            : regex.GroupNumberFromName(name);

        if (!regex.GetGroupNumbers().Contains(number))
        {
            return null;
        }

        string meaning = number == 0
            ? "the whole match"
            : $"what group {(char.IsAsciiDigit(name[0]) ? number.ToString() : $"\"{name}\"")} matched";

        return (end - at + (isBraced ? 1 : 0), meaning);
    }
}
