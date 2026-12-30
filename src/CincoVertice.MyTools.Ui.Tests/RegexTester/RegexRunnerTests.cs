using CincoVertice.MyTools.Ui.RegexTester.Models;
using CincoVertice.MyTools.Ui.RegexTester.Services;
using Xunit;
using Regex = System.Text.RegularExpressions.Regex;
using RegexOptions = System.Text.RegularExpressions.RegexOptions;

namespace CincoVertice.MyTools.Ui.Tests.RegexTester;

public class RegexRunnerTests
{
    [Fact]
    public void Run_GivesEachMatch_WithItsGroups_NumberedAndNamed()
    {
        // Act
        RegexResultModel result = RegexRunner.Run(
            new RegexInputModel(@"(?<user>\w+)@(\w+)\.com", "ann@example.com, bob@test.com"));

        // Assert
        Assert.Null(result.Error);
        Assert.False(result.HasMore);
        Assert.Equal(2, result.Matches.Count);
        RegexMatchModel first = result.Matches[0];
        Assert.Equal((1, 0, 15, "ann@example.com"), (first.Number, first.Index, first.Length, first.Value));
        Assert.Equal(
            [
                new RegexGroupModel(1, null, 4, 7, "example", true),
                new RegexGroupModel(2, "user", 0, 3, "ann", true),
            ],
            first.Groups);
        Assert.Equal((2, 17, "bob@test.com"), (result.Matches[1].Number, result.Matches[1].Index, result.Matches[1].Value));
    }

    [Fact]
    public void Run_AGroupThatTookNoPart_SaysSo()
    {
        // Act
        RegexResultModel result = RegexRunner.Run(new RegexInputModel("a(b)?c", "ac"));

        // Assert
        Assert.False(Assert.Single(Assert.Single(result.Matches).Groups).Success);
    }

    [Theory]
    [InlineData("ABC", "abc", false, false, false, 0)]
    [InlineData("ABC", "abc", true, false, false, 1)]
    [InlineData("^b$", "a\nb\nc", false, false, false, 0)]
    [InlineData("^b$", "a\nb\nc", false, true, false, 1)]
    [InlineData("a.b", "a\nb", false, false, false, 0)]
    [InlineData("a.b", "a\nb", false, false, true, 1)]
    public void Run_FollowsTheOptions(
        string pattern, string text, bool ignoreCase, bool multiline, bool dotAll, int matches)
    {
        // Act
        RegexResultModel result = RegexRunner.Run(new RegexInputModel(pattern, text, "", ignoreCase, multiline, dotAll));

        // Assert
        Assert.Equal(matches, result.Matches.Count);
    }

    [Fact]
    public void Run_WithAReplacement_GivesTheTextReplaced()
    {
        // Act: as .NET numbers them, the named group comes after the unnamed one, so $1 is the second word
        RegexResultModel result = RegexRunner.Run(
            new RegexInputModel(@"(?<first>\w+) (\w+)", "John Smith", "$1, ${first}"));

        // Assert
        Assert.Equal("Smith, John", result.Replaced);
        Assert.Null(RegexRunner.Run(new RegexInputModel("x", "x")).Replaced);
    }

    [Fact]
    public void Run_APatternThatIsntValid_SaysWhy()
    {
        // Act
        RegexResultModel result = RegexRunner.Run(new RegexInputModel("(a", "a", "x"));

        // Assert
        Assert.Contains("Not enough )'s", result.Error);
        Assert.Empty(result.Matches);
        Assert.Null(result.Replaced);
    }

    [Fact]
    public void Run_APatternThatTakesTooLong_IsStopped()
    {
        // Act: each a can go to either +, and the b that would end it never comes
        RegexResultModel result = RegexRunner.Run(new RegexInputModel("(a+)+b", new string('a', 40) + "c"));

        // Assert
        Assert.Contains("took more than 1 second", result.Error);
    }

    [Fact]
    public void Run_ManyMatches_GivesTheFirst_AndSaysThereAreMore()
    {
        // Act
        RegexResultModel result = RegexRunner.Run(new RegexInputModel("a", new string('a', RegexRunner.MaxMatches + 5)));

        // Assert
        Assert.Equal(RegexRunner.MaxMatches, result.Matches.Count);
        Assert.True(result.HasMore);
    }

    [Fact]
    public void Run_WithoutAPattern_GivesNothing()
    {
        // Act
        RegexResultModel result = RegexRunner.Run(new RegexInputModel("", "abc", "x"));

        // Assert
        Assert.Empty(result.Matches);
        Assert.Null(result.Error);
        Assert.Null(result.Replaced);
    }

    [Theory]
    [InlineData(@"(\w)(\d)", "a1 b2", "$2-$1$$")]
    [InlineData("^", "ab\ncd", "> ")]
    [InlineData("b", "abcb", "[$`|$&|$'|$_]")]
    [InlineData("(?<n>b)|c", "abc", "${n}!")]
    public void Replaced_IsAsRegexReplace_AndSaysWhereEachOneWent(string pattern, string text, string replacement)
    {
        // Act
        RegexResultModel result = RegexRunner.Run(new RegexInputModel(pattern, text, replacement, Multiline: true));

        // Assert
        var regex = new Regex(pattern, RegexOptions.Multiline);
        Assert.Equal(regex.Replace(text, replacement), result.Replaced);
        Assert.Equal(
            regex.Matches(text).Select(match => match.Result(replacement)),
            result.Replacements.Select(part => result.Replaced!.Substring(part.Start, part.Length)));
    }

    [Fact]
    public async Task ManySlowMatches_EachWithinTheLimit_AreStoppedTogether()
    {
        // Arrange: every line tries all the ways to share its a's before it finds its x
        string text = string.Concat(Enumerable.Repeat(new string('a', 20) + "x\n", 500));

        // Act
        Task<RegexResultModel> running = Task.Run(() => RegexRunner.Run(new RegexInputModel("(a+)+b|x", text, "-")), TestContext.Current.CancellationToken);

        // Assert
        Assert.Same(running, await Task.WhenAny(running, Task.Delay(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken)));
        Assert.Contains("more than 1 second", (await running).Error);
    }
}
