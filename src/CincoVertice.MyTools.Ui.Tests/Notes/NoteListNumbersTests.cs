using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

/// <summary>Which list numbers the notes' editor shows as letters or roman numerals, as the preview does.</summary>
public sealed class NoteListNumbersTests
{
    private static IReadOnlyList<(string Written, string Shown)> Shown(string text) =>
        [.. NoteListNumbers.Find(text, NoteMarkdown.Find(text))
            .Select(number => (text.Substring(number.Start, number.Length), number.Shown))];

    [Fact]
    public void NumbersInsideNumberedLists_ShowAsLetters_ThenRomanNumerals()
    {
        // Act
        IReadOnlyList<NoteListNumberModel> numbers = NoteListNumbers.Find(
            "1. Plan\n   1. Flights\n   2. Hotel\n      3. Pay\n2. Pack",
            NoteMarkdown.Find("1. Plan\n   1. Flights\n   2. Hotel\n      3. Pay\n2. Pack"));

        // Assert
        Assert.Equal(
            [new NoteListNumberModel(11, 2, "a."), new NoteListNumberModel(25, 2, "b."),
                new NoteListNumberModel(40, 2, "iii.")],
            numbers);
    }

    [Theory]
    [InlineData("1. a\n2. b")]
    [InlineData("- a\n  1. b")]
    [InlineData("Text\n   1. b")]
    [InlineData("1. a\nParagraph\n   1. b")]
    [InlineData("1. a\n```\n   1. code\n```")]
    public void NumbersOfAnOuterList_ShowAsWritten(string text)
    {
        // Act and Assert
        Assert.Empty(Shown(text));
    }

    [Fact]
    public void ABulletBetween_CountsNoLevel_AndTheDelimiterStays()
    {
        // Act and Assert
        Assert.Equal([("2)", "b)"), ("1.", "a.")], Shown("1) a\n   2) b\n- c\n  - d\n    1. e\n1. f\n   - g\n     1. h"));
    }
}
