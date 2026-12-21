using System.Globalization;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     Names as Windows Explorer orders them: numbers by their value, so "file 2" comes before "file 10", and letters
///     ignoring case.
/// </summary>
public sealed class NaturalNameComparer : IComparer<string>
{
    private readonly CompareInfo _compare;

    public NaturalNameComparer(CultureInfo? culture = null)
    {
        _compare = (culture ?? CultureInfo.CurrentCulture).CompareInfo;
    }

    public static NaturalNameComparer Instance { get; } = new();

    public int Compare(string? x, string? y)
    {
        if (x is null || y is null)
        {
            return x is null ? (y is null ? 0 : -1) : 1;
        }

        int i = 0;
        int j = 0;

        while (i < x.Length && j < y.Length)
        {
            bool isDigitX = char.IsAsciiDigit(x[i]);
            bool isDigitY = char.IsAsciiDigit(y[j]);
            int endX = RunEnd(x, i, isDigitX);
            int endY = RunEnd(y, j, isDigitY);
            int result;

            if (isDigitX && isDigitY)
            {
                result = CompareNumbers(x.AsSpan(i, endX - i), y.AsSpan(j, endY - j));
            }
            else
            {
                result = _compare.Compare(
                    x, i, endX - i, y, j, endY - j, CompareOptions.IgnoreCase | CompareOptions.IgnoreKanaType);
            }

            if (result != 0)
            {
                return result;
            }

            i = endX;
            j = endY;
        }

        int byLength = (x.Length - i).CompareTo(y.Length - j);

        // Equal but for case, or zeros before a number: always the same order
        return byLength != 0 ? byLength : string.CompareOrdinal(x, y);
    }

    private static int RunEnd(string text, int start, bool isDigits)
    {
        int end = start;

        while (end < text.Length && char.IsAsciiDigit(text[end]) == isDigits)
        {
            end++;
        }

        return end;
    }

    // By value without parsing, so any length works: fewer digits after the zeros before it is smaller
    private static int CompareNumbers(ReadOnlySpan<char> x, ReadOnlySpan<char> y)
    {
        ReadOnlySpan<char> a = x.TrimStart('0');
        ReadOnlySpan<char> b = y.TrimStart('0');

        if (a.Length != b.Length)
        {
            return a.Length.CompareTo(b.Length);
        }

        int byDigits = a.SequenceCompareTo(b);

        return byDigits != 0 ? Math.Sign(byDigits) : x.Length.CompareTo(y.Length);
    }
}
