using System.Globalization;

namespace CincoVertice.MyTools.Ui.RegexTester.Services;

/// <summary>The words <see cref="RegexExplainer"/> tells characters and how many times with.</summary>
internal static class RegexWords
{
    /// <summary>A character inside a list: quoted, or named when it can't be seen.</summary>
    public static string Of(char character) => NameOf(character) ?? $"\"{character}\"";

    /// <summary>A text on its own line, as: the letter "h", a space, the text "abc".</summary>
    public static string OfText(string text)
    {
        if (text.Length != 1)
        {
            return text.All(character => character == ' ') ? $"{text.Length} spaces" : $"the text \"{text}\"";
        }

        char only = text[0];

        return NameOf(only)
            ?? (char.IsLetter(only) ? "the letter " : char.IsDigit(only) ? "the digit " : "the character ") + Of(only);
    }

    /// <summary>The characters that have a name, since they can't be seen or would be hard to read in quotes.</summary>
    public static string? NameOf(char character) => character switch
    {
        ' ' => "a space",
        '\t' => "a tab",
        '\n' => "a line break",
        '\r' => "a carriage return",
        '\f' => "a form feed",
        '\v' => "a vertical tab",
        '\u00A0' => "a no-break space",
        '"' => "a quotation mark",
        _ when char.IsControl(character) || char.IsSurrogate(character) || char.IsWhiteSpace(character) =>
            $"the character U+{(int)character:X4}",
        _ => null,
    };

    /// <summary>A, B or C.</summary>
    public static string Or(IReadOnlyList<string> items) =>
        items.Count < 2 ? string.Concat(items) : string.Join(", ", items.SkipLast(1)) + " or " + items[^1];

    /// <summary>What \d, \w, \s and their opposites match: once, and several times. Null for any other letter.</summary>
    public static (string One, string Many)? OfClass(char letter) => letter switch
    {
        'd' => ("a digit", "digits"),
        'D' => ("any character but a digit", "characters that aren't digits"),
        'w' => ("a letter, digit or _", "letters, digits or _"),
        'W' => ("any character but a letter, digit or _", "characters that aren't letters, digits or _"),
        's' => ("a space, tab or line break", "spaces, tabs or line breaks"),
        'S' => ("any character but a space, tab or line break", "characters that aren't spaces, tabs or line breaks"),
        _ => null,
    };

    /// <summary>What \p{name} matches, or \P{name} when not <paramref name="isIn"/>.</summary>
    public static (string One, string Many) OfCategory(string name, bool isIn)
    {
        (string one, string many) = name switch
        {
            "L" => ("a letter", "letters"),
            "Lu" => ("a capital letter", "capital letters"),
            "Ll" => ("a small letter", "small letters"),
            "M" => ("an accent mark", "accent marks"),
            "N" => ("a number character", "number characters"),
            "Nd" => ("a digit", "digits"),
            "P" => ("a punctuation mark", "punctuation marks"),
            "S" => ("a symbol", "symbols"),
            "Sc" => ("a currency symbol", "currency symbols"),
            "Z" => ("a separator, as a space", "separators, as spaces"),
            "Zs" => ("a space", "spaces"),
            _ when name.StartsWith("Is", StringComparison.Ordinal) =>
                ($"a character of the Unicode block {name[2..]}", $"characters of the Unicode block {name[2..]}"),
            _ => ($"a character of the Unicode category {name}", $"characters of the Unicode category {name}"),
        };

        return isIn ? (one, many) : ($"any character but {one}", $"characters that aren't {many}");
    }

    /// <param name="max">Null for no limit.</param>
    /// <returns>How many, before a plural: "one or more"; null when it's at most one, which has none.</returns>
    public static string? HowMany(int min, int? max) => (min, max) switch
    {
        (_, <= 1) => null,
        (0, null) => "zero or more",
        (1, null) => "one or more",
        (_, null) => $"{Number(min)} or more",
        _ when min == max => $"exactly {Number(min)}",
        _ => Range(min, max.Value),
    };

    /// <returns>How many times, after what's repeated, with the comma before it.</returns>
    public static string Times(int min, int? max) => (min, max) switch
    {
        (0, 1) => ", optional",
        (1, 1) => ", once",
        _ => $", {HowMany(min, max) ?? $"exactly {Number(min)}"} times",
    };

    private static string Range(int min, int max) =>
        $"{Number(min)} {(max == min + 1 ? "or" : "to")} {Number(max)}";

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);
}
