using CincoVertice.MyTools.Ui.RegexTester.Models;
using CincoVertice.MyTools.Ui.RegexTester.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.RegexTester;

public class RegexMismatchExplainerTests
{
    // What's said under the first heading
    private static IReadOnlyList<string> WhyOf(RegexInputModel input)
    {
        Assert.Empty(RegexRunner.Run(input).Matches);

        IReadOnlyList<RegexExplanationModel> lines = RegexExplainer.Explain(input, isUnmatched: true);

        Assert.Equal("Why it finds nothing in the text:", lines[0].Meaning);

        return
        [
            .. lines.Skip(1)
                .TakeWhile(line => !line.IsHeading)
                .Select(line => line.Part.Length > 0 ? $"{line.Part} = {line.Meaning}" : line.Meaning),
        ];
    }

    [Theory]
    [InlineData(@"\d+ kg", "a\n12 lb", @"\d+␣ = is found, first on line 2: ""12 """, @"kg = this rest of step 2 isn't right after it: the text goes on with ""lb""")]
    [InlineData(@"\d{4}", "123", @"\d{4} = step 1 isn't anywhere in the text")]
    [InlineData("a=(b(c)d)e", "a=bcx", @"a=(b(c) = is found, first on line 1: ""a=bc""", @"d = step 2.3 isn't right after it: the text goes on with ""x""")]
    [InlineData(@"name:\d", "name:\n7", @"name: = is found, first on line 1: ""name:""", @"\d = step 2 isn't right after it: the line ends there. On its own it's on line 2")]
    [InlineData(@"ab\.c", "ab", @"ab = is found, first on line 1: ""ab""", @"\.c = this rest of step 1 isn't right after it: the text ends there")]
    [InlineData(@"(a)-\1", "a-b", @"(a)- = is found, first on line 1: ""a-""", @"\1 = step 3 isn't right after it: the text goes on with ""b""")]
    [InlineData("cat|dog", "cow", @"c = is found, first on line 1: ""c""", @"at = this rest of step 1 isn't right after it: the text goes on with ""ow""", @"dog = step 2 isn't anywhere in the text")]
    public void Explain_TellsHowFarItGets_AndThePartNotFound(string pattern, string text, params string[] expected)
    {
        Assert.Equal(expected, WhyOf(new RegexInputModel(pattern, text)));
    }

    [Theory]
    [InlineData("create", "Create", "It matches with \"Ignore case\" ticked.")]
    [InlineData("^b", "a\nb", "It matches with \"^ and $ at each line\" ticked.")]
    [InlineData("a.b", "a\nb", "It matches with \". matches new lines too\" ticked.")]
    [InlineData("^B", "a\nb", "It matches with \"Ignore case\" and \"^ and $ at each line\" ticked.")]
    [InlineData("ab ", "ab", "It matches without the spaces at the pattern's start or end.")]
    [InlineData(@"a\r\nb", "a\nb", @"It matches with \n instead of \r\n: lines end with \n alone here. \r?\n works with both.")]
    [InlineData("f(x)", "f(x)", @"The text has it exactly as written, but some of its signs mean something else in a pattern. To find it as text, write f\(x\)")]
    public void Explain_TellsOnlyASmallChangeThatMakesItMatch(string pattern, string text, string expected)
    {
        Assert.Equal(expected, Assert.Single(WhyOf(new RegexInputModel(pattern, text))));
    }

    [Fact]
    public void Explain_ManyChoices_TellsTheFirstOnes()
    {
        IReadOnlyList<string> why = WhyOf(new RegexInputModel("1|2|3|4|5|6|7", "a"));

        Assert.Equal(6, why.Count);
        Assert.Equal("The other 2 choices aren't found either.", why[^1]);
    }

    [Fact]
    public void Explain_APatternThatTakesTooLong_SaysSo()
    {
        // The runner stops this one, so it's asked for here
        IReadOnlyList<RegexExplanationModel> lines =
            RegexExplainer.Explain(new RegexInputModel("(a+)+b", new string('a', 40)), isUnmatched: true);

        Assert.Contains(lines, line => line.Meaning.StartsWith("It takes too long"));
    }

    [Fact]
    public void Explain_AnyPatternThatFindsNothing_ShowsAPartFound_AndTheRestAfterIt()
    {
        // Arrange: a fixed seed, so a failure comes again
        string[] pieces = ["a", "b", " ", @"\d", @"\w+", "(a", "(?:b", "(?<n>", "(?=", "(?!", ")", ")?", "|", "^", "$", "[ab]", "x", @"\1", ".*", @"\.", "(?i)", "B"];
        var random = new Random(11);
        int told = 0;

        for (int i = 0; i < 3000; i++)
        {
            string pattern = string.Concat(Enumerable.Range(0, random.Next(2, 9)).Select(_ => pieces[random.Next(pieces.Length)]));
            var input = new RegexInputModel(pattern, "ab a1\nba b");
            RegexResultModel result = RegexRunner.Run(input);

            if (result.Error is not null || result.Matches.Count > 0)
            {
                continue;
            }

            // Act
            IReadOnlyList<RegexExplanationModel> lines =
                [.. RegexExplainer.Explain(input, isUnmatched: true).Skip(1).TakeWhile(line => !line.IsHeading)];

            // Assert
            told++;
            Assert.NotEmpty(lines);
            Assert.DoesNotContain(lines, line => line.Meaning.StartsWith("Each part is found"));
            Assert.All(lines, line => Assert.True(line.Part.Length == 0 || line.Length > 0, $"{pattern}: {line}"));
        }

        Assert.True(told > 300, $"{told}");
    }
}
