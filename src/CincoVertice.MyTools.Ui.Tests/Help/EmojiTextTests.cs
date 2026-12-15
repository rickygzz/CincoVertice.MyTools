using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Help.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Help;

/// <summary>Emoji found in a text, each as one picture; invisible joiners and selectors written as escapes.</summary>
public class EmojiTextTests
{
    private const string Joiner = "\u200D";
    private const string AsEmoji = "\uFE0F";
    private const string AsText = "\uFE0E";

    [Fact]
    public void PlainText_HasNone()
    {
        // Act
        IReadOnlyList<EmojiRangeModel> found = EmojiText.Find("Weekend trip: café, naïve, 10 € — “quoted” → arrows");

        // Assert
        Assert.Empty(found);
    }

    [Fact]
    public void Emoji_AreFound_WhereTheyAre_InCharactersOfTheText()
    {
        // Arrange
        const string text = "Pack 🎒 and 😀😀 then ✅";

        // Act
        IReadOnlyList<EmojiRangeModel> found = EmojiText.Find(text);

        // Assert
        Assert.Equal(
            [new(5, 2), new(12, 2), new(14, 2), new(22, 1)],
            found);
        Assert.Equal(["🎒", "😀", "😀", "✅"], found.Select(emoji => text.Substring(emoji.Start, emoji.Length)));
    }

    [Fact]
    public void ASkinTone_AndJoinedPeople_AreOnePicture()
    {
        // Arrange
        const string thumb = "👍🏽";
        string family = "👨" + Joiner + "👩" + Joiner + "👧";
        string text = $"a {thumb} b {family} c";

        // Act
        IReadOnlyList<EmojiRangeModel> found = EmojiText.Find(text);

        // Assert
        Assert.Equal([thumb, family], found.Select(emoji => text.Substring(emoji.Start, emoji.Length)));
    }

    [Theory]
    [InlineData("☀")]
    [InlineData("❤")]
    [InlineData("©")]
    [InlineData("1")]
    public void ASymbolShownAsText_IsNone(string symbol)
    {
        // Act
        IReadOnlyList<EmojiRangeModel> found = EmojiText.Find($"x {symbol} y");

        // Assert
        Assert.Empty(found);
    }

    [Theory]
    [InlineData("☀")]
    [InlineData("❤")]
    [InlineData("1\u20E3")]
    public void ASymbolAskedToBeAnEmoji_IsOne(string symbol)
    {
        // Arrange
        string text = $"x {symbol}{AsEmoji} y";

        // Act
        EmojiRangeModel found = Assert.Single(EmojiText.Find(text));

        // Assert
        Assert.Equal(symbol + AsEmoji, text.Substring(found.Start, found.Length));
    }

    [Fact]
    public void AnEmojiAskedToBeText_IsNone()
    {
        // Act
        IReadOnlyList<EmojiRangeModel> found = EmojiText.Find("x ⌚" + AsText + " y");

        // Assert
        Assert.Empty(found);
    }

    [Fact]
    public void Flags_AreLeftOut_WindowsShowsTheirLetters()
    {
        // Act
        IReadOnlyList<EmojiRangeModel> found = EmojiText.Find("Trip to 🇲🇽 and 🇪🇸 🌮");

        // Assert
        EmojiRangeModel taco = Assert.Single(found);
        Assert.Equal(22, taco.Start);
    }
}
