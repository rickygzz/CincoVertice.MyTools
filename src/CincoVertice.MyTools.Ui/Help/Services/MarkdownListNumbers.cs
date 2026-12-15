using System.Globalization;
using System.Text;

namespace CincoVertice.MyTools.Ui.Help.Services;

/// <summary>
///     How a numbered list item's number shows, by how many numbered lists it's in: 1, 2, 3 in the outer one, then a,
///     b, c, then i, ii, iii, and over again, as Word numbers levels. The file keeps Markdown's numbers.
/// </summary>
public static class MarkdownListNumbers
{
    private const int LargestRoman = 3999;

    private static readonly (int Value, string Numeral)[] _numerals =
    [
        (1000, "m"), (900, "cm"), (500, "d"), (400, "cd"), (100, "c"), (90, "xc"),
        (50, "l"), (40, "xl"), (10, "x"), (9, "ix"), (5, "v"), (4, "iv"), (1, "i"),
    ];

    /// <param name="number">The number as written, e.g. "3".</param>
    /// <param name="depth">How many numbered lists hold its list, from 0.</param>
    public static string Of(string number, int depth)
    {
        if (depth % 3 == 0 || !long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out long value)
            || value < 1)
        {
            return number;
        }

        return depth % 3 == 1 ? Letters(value) : Roman(value) ?? number;
    }

    // a to z, then aa, ab..., as spreadsheet columns
    private static string Letters(long value)
    {
        var letters = new StringBuilder();

        for (long left = value; left > 0; left = (left - 1) / 26)
        {
            letters.Insert(0, (char)('a' + ((left - 1) % 26)));
        }

        return letters.ToString();
    }

    // Null past what roman numerals write
    private static string? Roman(long value)
    {
        if (value > LargestRoman)
        {
            return null;
        }

        var roman = new StringBuilder();
        long left = value;

        foreach ((int part, string numeral) in _numerals)
        {
            for (; left >= part; left -= part)
            {
                roman.Append(numeral);
            }
        }

        return roman.ToString();
    }
}
