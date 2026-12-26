using CincoVertice.MyTools.Ui.RegexTester.Models;
using CincoVertice.MyTools.Ui.RegexTester.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.RegexTester;

/// <summary>What VS Code refuses here was seen refused by JavaScript in Unicode mode, or by VS Code's ripgrep.</summary>
public sealed class VsCodeRegexCheckerTests
{
    private static RegexCompatibilityModel Check(string pattern, string replacement = "", bool dotAll = false) =>
        VsCodeRegexChecker.Check(
            new RegexInputModel(pattern, "", replacement, Multiline: true, DotAll: dotAll, ChecksVsCode: true))!;

    // The parts that are problems
    private static string[] PartsOf(RegexCompatibilityModel result) =>
        [.. result.Lines.Where(line => !line.IsHeading).Select(line => line.Part)];

    [Theory]
    [InlineData(@"(?<=name:\s{0,20})Create Policy.*$")]
    [InlineData(@"(?<=a{0,255})b")]
    [InlineData(@"(?<=(?=a+)a)b")]
    [InlineData(@"(?<=(a)\1)b")]
    [InlineData(@"(?<=(?<n>a)\1)b")]
    [InlineData(@"(?<day>\d{1,2})/\k<day>")]
    [InlineData(@"(?i:a)(?s-m:.)[\w\-\]][-a][a-]\/\{\.\p{Lu}\x41\u0041\cA\0\t\bx\B")]
    [InlineData(@"(a)(b)\2")]
    public void WhatWorks_IsSaidToWork(string pattern)
    {
        RegexCompatibilityModel result = Check(pattern);

        Assert.Empty(PartsOf(result));
        Assert.Equal((false, true), (result.IsRefused, result.IsSame));
        Assert.StartsWith("Works in VS Code", Assert.Single(result.Lines).Meaning);
    }

    [Theory]
    [InlineData(@"(?<=\s*name:\s*)Create", @"(?<=\s*name:\s*)")]
    [InlineData(@"(?<!a{256})b", @"(?<!a{256})")]
    [InlineData(@"(?<=(a+)\1)b", @"(?<=(a+)\1)")]
    [InlineData(@"(?>a+)b", "(?>")]
    [InlineData(@"(?i)a", "(?i)")]
    [InlineData(@"(?x:a b)", "(?x:")]
    [InlineData(@"(?#why)a", "(?#why)")]
    [InlineData(@"(?'n'a)\k'n'", "(?'n'", @"\k'n'")]
    [InlineData(@"(?<n>a)|(?<n>b)", "(?<n>")]
    [InlineData(@"(?<1>a)", "(?<1>")]
    [InlineData(@"(?<o>a)(?<-o>b)", "(?<-o>")]
    [InlineData(@"(a)?(?(1)b|c)", "(?(")]
    [InlineData(@"\Aa\-\""\Z", @"\A", @"\-", @"\""", @"\Z")]
    [InlineData(@"[\#\a]\101\p{IsGreek}", @"\#", @"\a", @"\101", @"\p{IsGreek}")]
    [InlineData("a{x}]", "{", "}", "]")]
    [InlineData("[]a]", "]")]
    [InlineData("[a-z-[aeiou]]", "-[")]
    [InlineData(@"[\w-a]", "-")]
    [InlineData(@"\b*(?=a)?a", @"\b", "(?=a)")]
    public void WhatsRefused_IsToldPartByPart(string pattern, params string[] parts)
    {
        RegexCompatibilityModel result = Check(pattern);

        Assert.Equal(parts, PartsOf(result));
        Assert.True(result.IsRefused);
        Assert.Equal("VS Code can't use this pattern:", result.Lines[0].Meaning);
    }

    [Fact]
    public void NamedGroups_AreNumberedInOrderThere_SoANumberMayBeAnotherGroup()
    {
        // Arrange and act: here the unnamed group is 1 and n is 2; there, n is 1
        RegexCompatibilityModel result = Check(@"(?<n>a)(b)\1", "$1 ${n} $0 $$1");

        // Assert
        Assert.Equal((false, false), (result.IsRefused, result.IsSame));
        Assert.Equal([@"\1", "$1", "${n}"], PartsOf(result));
        Assert.StartsWith(@"another group there, where this one is \2", result.Lines[1].Meaning);
        Assert.StartsWith("another group there, where this one is $2", result.Lines[2].Meaning);
        Assert.Equal("only text there: write $1", result.Lines[3].Meaning);
        Assert.Equal((true, 3, 4), (result.Lines[3].IsReplacement, result.Lines[3].Start, result.Lines[3].Length));
    }

    [Theory]
    [InlineData(@"C:\new\dir", @"\n")]
    [InlineData("$_$`$&", "$_", "$`")]
    [InlineData("$1$2")]
    public void Replacement_WhatVsCodeWritesAnotherWay_IsTold(string replacement, params string[] parts) =>
        Assert.Equal(parts, PartsOf(Check("(a)", replacement)));

    [Fact]
    public void OptionsVsCodeHasNot_AreToldOnce()
    {
        // Act: ^ and $ at each line isn't ticked, and . matches new lines too is
        RegexCompatibilityModel edges = VsCodeRegexChecker.Check(
            new RegexInputModel("^a$|^b$", "", ChecksVsCode: true))!;

        // Assert
        Assert.Equal(["^"], PartsOf(edges));
        Assert.Equal(["."], PartsOf(Check("a.b.", dotAll: true)));
    }

    [Theory]
    [InlineData("a", false)]
    [InlineData("", true)]
    [InlineData("(a", true)]
    public void NothingIsSaid_WhenNotAsked_OrWithoutAPatternThatRuns(string pattern, bool checks) =>
        Assert.Null(VsCodeRegexChecker.Check(new RegexInputModel(pattern, "", ChecksVsCode: checks)));
}
