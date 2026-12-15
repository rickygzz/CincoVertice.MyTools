using System.Globalization;
using System.Text;
using CincoVertice.MyTools.Ui.Help.Models;

namespace CincoVertice.MyTools.Ui.Help.Services;

/// <summary>
///     Finds the emoji in a text, each with what makes it one picture (a skin tone, joined people, a variation): the
///     ones Windows' emoji font shows in color. Flags are left out: that font has none, and shows their letters.
/// </summary>
public static class EmojiText
{
    private const char VariationEmoji = '\uFE0F';
    private const char VariationText = '\uFE0E';
    private const char Joiner = '\u200D';
    private const char Keycap = '\u20E3';

    // Characters below the supplementary planes that are shown as emoji without asking (Unicode's Emoji_Presentation)
    private static readonly (int First, int Last)[] _presentedBelow =
    [
        (0x231A, 0x231B), (0x23E9, 0x23EC), (0x23F0, 0x23F0), (0x23F3, 0x23F3), (0x25FD, 0x25FE), (0x2614, 0x2615),
        (0x2648, 0x2653), (0x267F, 0x267F), (0x2693, 0x2693), (0x26A1, 0x26A1), (0x26AA, 0x26AB), (0x26BD, 0x26BE),
        (0x26C4, 0x26C5), (0x26CE, 0x26CE), (0x26D4, 0x26D4), (0x26EA, 0x26EA), (0x26F2, 0x26F3), (0x26F5, 0x26F5),
        (0x26FA, 0x26FA), (0x26FD, 0x26FD), (0x2705, 0x2705), (0x270A, 0x270B), (0x2728, 0x2728), (0x274C, 0x274C),
        (0x274E, 0x274E), (0x2753, 0x2755), (0x2757, 0x2757), (0x2795, 0x2797), (0x27B0, 0x27B0), (0x27BF, 0x27BF),
        (0x2B1B, 0x2B1C), (0x2B50, 0x2B50), (0x2B55, 0x2B55),
    ];

    // The emoji blocks of the supplementary planes
    private static readonly (int First, int Last)[] _presentedAbove =
    [
        (0x1F004, 0x1F004), (0x1F0CF, 0x1F0CF), (0x1F18E, 0x1F18E), (0x1F191, 0x1F19A), (0x1F201, 0x1F251),
        (0x1F300, 0x1F64F), (0x1F680, 0x1F6FF), (0x1F7E0, 0x1F7FF), (0x1F90C, 0x1F9FF), (0x1FA70, 0x1FAFF),
    ];

    private static readonly (int First, int Last) _regionalIndicators = (0x1F1E6, 0x1F1FF);

    /// <returns>The emoji of the text, in order.</returns>
    public static IReadOnlyList<EmojiRangeModel> Find(string text)
    {
        if (!MayHaveEmoji(text))
        {
            return [];
        }

        var found = new List<EmojiRangeModel>();
        TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text);

        while (elements.MoveNext())
        {
            string element = elements.GetTextElement();

            if (IsEmoji(element))
            {
                found.Add(new EmojiRangeModel(elements.ElementIndex, element.Length));
            }
        }

        return found;
    }

    /// <summary>Whether one text element (a user-perceived character) is an emoji shown in color.</summary>
    public static bool IsEmoji(string element)
    {
        if (element.Length == 0 || element.Contains(VariationText, StringComparison.Ordinal)
            || !Rune.TryGetRuneAt(element, 0, out Rune first) || IsIn(first.Value, _regionalIndicators))
        {
            return false;
        }

        // Asked to be an emoji (a heart, a sun, a keycap), or people and things joined into one
        if (element.Contains(VariationEmoji, StringComparison.Ordinal)
            || element.Contains(Keycap, StringComparison.Ordinal)
            || (element.Contains(Joiner, StringComparison.Ordinal) && first.Value > 0x2000))
        {
            return true;
        }

        return _presentedBelow.Any(range => IsIn(first.Value, range))
            || _presentedAbove.Any(range => IsIn(first.Value, range));
    }

    // Every emoji has a character at or above U+231A or a variation selector, both far past plain text
    private static bool MayHaveEmoji(string text)
    {
        foreach (char c in text)
        {
            if (c >= '\u231A')
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsIn(int value, (int First, int Last) range) => value >= range.First && value <= range.Last;
}
