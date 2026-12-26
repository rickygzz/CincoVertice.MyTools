using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.RegexTester.Models;
using CincoVertice.MyTools.Ui.RegexTester.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.RegexTester;

public class RegexMistakeExplainerTests
{
    [Theory]
    [InlineData("a(b(c)", "(b(c)", "its ( is never closed")]
    [InlineData(@"(\([(]", @"(\([(]", "its ( is never closed")]
    [InlineData("ab)", ")", "never opened")]
    [InlineData("a[bc", "[bc", "its [ is never closed")]
    [InlineData("[]", "[]", "its [ is never closed")]
    [InlineData("*.txt", "*", @"nothing before it to repeat: write .* for any characters, or \*")]
    [InlineData("a**", "*", "right after another")]
    [InlineData("a++", "+", "(?>a+)")]
    [InlineData("a{5,2}", "{5,2}", "smaller number goes first")]
    [InlineData(@"C:\", @"\", @"write \\ for the character")]
    [InlineData("x[z-a]", "z-a", "backwards")]
    [InlineData(@"[a-\d]", @"\d", @"write \- for the -")]
    [InlineData(@"a\q", @"\q", @"write q for the character, or \\q")]
    [InlineData(@"\u12", @"\u", "4, as")]
    [InlineData(@"\p{Foo}", @"\p{Foo}", "isn't a kind of character")]
    [InlineData(@"(a)\2", @"\2", "refers to a group")]
    [InlineData(@"\k<no>", @"\k<no>", "refers to a group")]
    [InlineData(@"\k", @"\k", "needs a group's name")]
    [InlineData("(?P<n>a)", "(?P", "without the P")]
    [InlineData("(?<1a>b)", "(?<1", "the group's name")]
    [InlineData("(?z)", "(?z", "isn't a kind of group")]
    [InlineData("a(?#b", "(?#b", "comment is never closed")]
    public void Explain_ShowsThePartWithTheMistake_AndWhatToWrite(string pattern, string part, string meaning)
    {
        // Act
        IReadOnlyList<RegexExplanationModel> lines = RegexExplainer.Explain(new RegexInputModel(pattern, "", "x"));

        // Assert
        Assert.Equal(2, lines.Count);
        Assert.True(lines[0].IsHeading);
        Assert.Equal(part, lines[1].Part);
        Assert.Equal(part, pattern.Substring(lines[1].Start, lines[1].Length));
        Assert.Contains(meaning, lines[1].Meaning);
    }

    [Fact]
    public void Explain_AnyPatternRefused_ShowsAPartOfIt()
    {
        // Arrange: a fixed seed, so a failure comes again
        string[] pieces = ["(", ")", "[", "]", "^", "-", "\\", "*", "+", "{2,1}", "{", "a", "z", "(?", "<n>", "\\p", "\\k", "\\u1", "\\c", "#", "|", "\\2", "(?(", "P<"];
        var random = new Random(7);
        int refused = 0;

        for (int i = 0; i < 5000; i++)
        {
            string pattern = string.Concat(Enumerable.Range(0, random.Next(1, 8)).Select(_ => pieces[random.Next(pieces.Length)]));

            try
            {
                _ = new Regex(pattern);
            }
            catch (RegexParseException ex)
            {
                // Act
                RegexExplanationModel line = RegexMistakeExplainer.Explain(pattern, ex)[1];

                // Assert
                refused++;
                Assert.True(line.Length > 0 && line.Start + line.Length <= pattern.Length, $"{pattern}: {line}");
            }
        }

        Assert.True(refused > 1000);
    }
}
