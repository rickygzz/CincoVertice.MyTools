using System.Globalization;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class NaturalNameComparerTests
{
    private static readonly NaturalNameComparer Comparer = new(CultureInfo.InvariantCulture);

    [Fact]
    public void Numbers_CompareByValue_LettersIgnoringCase()
    {
        string[] names = ["photo 10.jpg", "Photo 2.jpg", "photo 1.jpg", "album", "photo 02.jpg", "Album"];

        Assert.Equal(
            ["Album", "album", "photo 1.jpg", "Photo 2.jpg", "photo 02.jpg", "photo 10.jpg"],
            names.Order(Comparer));
    }

    [Fact]
    public void LongNumbers_DontOverflow()
    {
        Assert.True(Comparer.Compare("day 99999999999999999999999", "day 100000000000000000000000") < 0);
    }

    [Theory]
    [InlineData("a", "a", 0)]
    [InlineData("a", "b", -1)]
    [InlineData("a2", "a", 1)]
    [InlineData(null, "a", -1)]
    [InlineData(null, null, 0)]
    public void Compare_GivesTheSign(string? x, string? y, int expected)
    {
        Assert.Equal(expected, Math.Sign(Comparer.Compare(x, y)));
    }
}
