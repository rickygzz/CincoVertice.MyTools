using CincoVertice.MyTools.Ui.RegexTester.Models;
using CincoVertice.MyTools.Ui.RegexTester.Services;
using Xunit;
using Regex = System.Text.RegularExpressions.Regex;

namespace CincoVertice.MyTools.Ui.Tests.RegexTester;

public class RegexExplainerTests
{
    // Each line as the window shows it, without the headings
    private static IEnumerable<string> LinesOf(RegexInputModel input) => RegexExplainer.Explain(input)
        .Where(line => !line.IsHeading)
        .Select(line => $"{new string(' ', line.Level * 2)}{line.Part} = {line.Meaning}");

    [Fact]
    public void Explain_TellsThePattern_ThenTheReplacement()
    {
        // Act
        IReadOnlyList<RegexExplanationModel> lines =
            RegexExplainer.Explain(new RegexInputModel(@"(\d{1,2}):(\d{2})", "", "$1h$2"));

        // Assert
        Assert.Equal(
            [
                new(0, "", "The pattern finds, in order:", IsHeading: true),
                new(0, @"(\d{1,2})", "group 1, kept as $1: 1 or 2 digits", 0, 9) { Number = "1" },
                new(0, ":", "the character \":\"", 9, 1) { Number = "2" },
                new(0, @"(\d{2})", "group 2, kept as $2: exactly 2 digits", 10, 7) { Number = "3" },
                new(0, "", "Each match is replaced with, in order:", IsHeading: true),
                new(0, "$1", "what group 1 matched", 0, 2, IsReplacement: true) { Number = "1" },
                new(0, "h", "the letter \"h\"", 2, 1, IsReplacement: true) { Number = "2" },
                new(0, "$2", "what group 2 matched", 3, 2, IsReplacement: true) { Number = "3" },
            ],
            lines);
    }

    [Theory]
    [InlineData("abc+", "ab = the text \"ab\"", "c+ = the letter \"c\", one or more times")]
    [InlineData(@"(?<n>a)\1", @"(?<n>a) = group ""n"", kept as ${n}: the letter ""a""", @"\1 = the same text as group 1 matched")]
    [InlineData(@"a\.b", @"a\.b = the text ""a.b""")]
    [InlineData(@"\w+?", @"\w+? = one or more letters, digits or _, as few as possible")]
    [InlineData(@"\d?\s*", @"\d? = a digit, optional", @"\s* = zero or more spaces, tabs or line breaks")]
    [InlineData("[a-z.]{3,}", "[a-z.]{3,} = 3 or more characters, each a to z or \".\"")]
    [InlineData("[^\\s\"]", "[^\\s\"] = any character but a space, a tab, a line break or a quotation mark")]
    [InlineData(@"[\w.]+", @"[\w.]+ = one or more characters, each a letter, a digit, ""_"" or "".""")]
    [InlineData("[a-z-[aeiou]]", "[a-z-[aeiou]] = a to z, except \"a\", \"e\", \"i\", \"o\" or \"u\"")]
    [InlineData("[]a-]", "[]a-] = \"]\", \"a\" or \"-\"")]
    [InlineData("a{,2}", "a{,2} = the text \"a{,2}\"")]
    [InlineData("(?<year>[0-9]{4})", "(?<year>[0-9]{4}) = group \"year\", kept as ${year}: exactly 4 characters, each 0 to 9")]
    [InlineData("(ERROR|WARNING)", "(ERROR|WARNING) = group 1, kept as $1: \"ERROR\" or \"WARNING\"")]
    [InlineData(@"\d+(?= kg)", @"\d+ = one or more digits", "(?= kg) = only if what comes next is: the text \" kg\"")]
    [InlineData(@" \d  ", "␣ = a space", @"\d = a digit", "␣␣ = 2 spaces")]
    [InlineData("(?:ab)+", "(?:ab)+ = this part, one or more times: the text \"ab\"")]
    [InlineData("(a)+", "(a)+ = group 1, kept as $1, one or more times (the last one is kept): the letter \"a\"")]
    [InlineData(@"(\w)\1", @"(\w) = group 1, kept as $1: a letter, digit or _", @"\1 = the same text as group 1 matched")]
    [InlineData("(?i)ab(?-i)c", "(?i) = from here on, letters match in either case", "ab = the text \"ab\", in either case", "(?-i) = from here on, letters match only in their own case", "c = the letter \"c\"")]
    [InlineData("(?x) a b # note", "(?x) = from here on, spaces and # comments in the pattern are skipped", "a = the letter \"a\"", "b = the letter \"b\"")]
    [InlineData("a(?#note)*", "a(?#note)* = the letter \"a\", zero or more times")]
    [InlineData(@"\t\x41\u0042\103", @"\t = a tab", @"\x41\u0042\103 = the text ""ABC""")]
    [InlineData(@"\p{Lu}\P{L}+", @"\p{Lu} = a capital letter", @"\P{L}+ = one or more characters that aren't letters")]
    [InlineData("(a)?(?(1)b|c)", "(a)? = group 1, kept as $1, optional: the letter \"a\"", "(?(1)b|c) = if group 1 matched, the first of these; if not, the second:", "  b = the letter \"b\"", "  c = the letter \"c\"")]
    public void Explain_TellsEachPart(string pattern, params string[] expected)
    {
        Assert.Equal(expected, LinesOf(new RegexInputModel(pattern, "")));
    }

    [Fact]
    public void Explain_PutsWhatsInsideAGroupUnderIt_AndEachAlternativeOnItsLine()
    {
        Assert.Equal(
            [
                @"(a\d|b|) = group 1, kept as $1, one of these:",
                @"  a\d = these, in order:",
                "    a = the letter \"a\"",
                @"    \d = a digit",
                "  b = the letter \"b\"",
                "   = nothing",
            ],
            LinesOf(new RegexInputModel(@"(a\d|b|)", "")));
        Assert.Equal(
            "The pattern finds one of these:",
            RegexExplainer.Explain(new RegexInputModel("a|b", ""))[0].Meaning);
    }

    [Fact]
    public void Explain_NumbersEachStep_ThoseInsideAnotherAfterItsNumber_AndTheReplacementFromOne()
    {
        // Act
        IEnumerable<string> numbers = RegexExplainer
            .Explain(new RegexInputModel(@"a(\d(b\s)|c)\d", "", "$1-"))
            .Select(line => line.Number);

        // Assert
        Assert.Equal(["", "1", "2", "2.1", "2.1.1", "2.1.2", "2.1.2.1", "2.1.2.2", "2.2", "3", "", "1", "2"], numbers);
    }

    [Fact]
    public void Explain_FollowsTheOptions()
    {
        Assert.Equal(
            ["^ = the start of the text", ". = any character but a line break", "a = the letter \"a\""],
            LinesOf(new RegexInputModel("^.a", "")));
        Assert.Equal(
            ["^ = the start of a line", ". = any character, even a line break", "a = the letter \"a\", in either case"],
            LinesOf(new RegexInputModel("^.a", "", "", IgnoreCase: true, Multiline: true, DotAll: true)));
    }

    [Theory]
    [InlineData("[", "The pattern isn't complete or has a mistake: see below, in the status bar.")]
    [InlineData("", "Write a pattern to read it in words.")]
    public void Explain_WithNothingToTell_SaysWhy(string pattern, string expected)
    {
        Assert.Equal(expected, Assert.Single(RegexExplainer.Explain(new RegexInputModel(pattern, "", "x"))).Meaning);
    }

    [Fact]
    public void Explain_GroupsInsideOneAnotherTooDeep_SaysSo()
    {
        string pattern = new string('(', 5000) + "a" + new string(')', 5000);

        Assert.Contains("too many groups", Assert.Single(RegexExplainer.Explain(new RegexInputModel(pattern, ""))).Meaning);
    }

    [Theory]
    [InlineData("${n}-$0$$", "${n} = what group \"n\" matched", "- = the character \"-\"", "$0 = the whole match", "$$ = the character \"$\"")]
    [InlineData("$9 ${no} $", "$9 ${no} $ = the text \"$9 ${no} $\"")]
    [InlineData("$&$`$'$_$+", "$& = the whole match", "$` = all the text before the match", "$' = all the text after the match", "$_ = the whole text", "$+ = what the last group matched")]
    public void Explain_TellsTheReplacement_AndATextWhereDollarNamesNoGroup(string replacement, params string[] expected)
    {
        Assert.Equal(expected, LinesOf(new RegexInputModel("(?<n>a)", "", replacement)).Skip(1));
    }

    [Fact]
    public void Explain_TellsEveryExample()
    {
        Assert.All(
            RegexExamples.All,
            example => Assert.True(LinesOf(new RegexInputModel(example.Pattern, "", example.Replacement)).Any()));
    }

    // Any pattern .NET takes is read to its end: every character in a line but the | between alternatives, each line
    // inside the one it's under, and as many groups kept as .NET counts
    [Fact]
    public void Explain_AnyPatternDotNetTakes_IsToldWhole_WithItsGroups()
    {
        // Arrange: the same patterns at every run
        string[] pieces =
        [
            "a", "b", "7", " ", ".", "^", "$", "|", "|", "(", "(", ")", ")", ")", "(?:", "(?=", "(?!", "(?<=", "(?<!", "(?>",
            "(?<n>", "(?'m'", "(?<5>", "(?i)", "(?-i:", "(?n)", "(?ms:", "(?#c)", "(?(1)", "(?(n)", "(?(a)", "(?(?=b)", "[", "]",
            "[^", "-", "[a-c]", "-[b]]", "[]", "{", "}", "{2}", "{2,}", "{2,3}", "{,3}", ",", "*", "+", "?", "??",
            @"\d", @"\W", @"\s", @"\b", @"\.", @"\\", @"\]", @"\-", @"\[", @"\n", @"\x41", @"\u0042", @"\cA", @"\1", @"\10", @"\12", @"\07",
            @"\p{L}", @"\P{Lu}", @"\k<n>", @"\k'm'", @"\<n>", "é", "#", "'", "<", ">", "=", "!", ":",
        ];
        var random = new Random(1);
        int told = 0;

        for (int i = 0; i < 300_000; i++)
        {
            string pattern = string.Concat(Enumerable.Range(0, random.Next(1, 9)).Select(_ => pieces[random.Next(pieces.Length)]));
            Regex regex;

            try
            {
                regex = new Regex(pattern);
            }
            catch (ArgumentException)
            {
                continue;
            }

            // Act
            List<RegexExplanationModel> lines;

            try
            {
                lines = [.. RegexExplainer.Explain(new RegexInputModel(pattern, "")).Where(line => !line.IsHeading)];
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Pattern: {pattern}", ex);
            }

            // Assert
            told++;
            bool[] isTold = new bool[pattern.Length];
            var above = new Stack<RegexExplanationModel>();

            foreach (RegexExplanationModel line in lines)
            {
                Array.Fill(isTold, true, line.Start, line.Length);

                while (above.Count > line.Level)
                {
                    above.Pop();
                }

                Assert.True(
                    above.Count == 0
                        || (line.Start >= above.Peek().Start
                            && line.Start + line.Length <= above.Peek().Start + above.Peek().Length),
                    $"{pattern}: {line}");
                above.Push(line);
            }

            Assert.True(Enumerable.Range(0, pattern.Length).All(at => isTold[at] || pattern[at] == '|'), pattern);

            int groups = lines
                .Where(line => line.Meaning.StartsWith("group ", StringComparison.Ordinal))
                .Select(line => line.Meaning.Split(", kept")[0])
                .Distinct()
                .Count();
            Assert.True(groups == regex.GetGroupNumbers().Length - 1, $"{pattern}: {groups} groups");
        }

        Assert.True(told > 10_000, $"{told} patterns");
    }
}
