using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.Calculator.Models;

namespace CincoVertice.MyTools.Ui.Calculator.Services;

/// <summary>
///     The calculator's translation lines: a language's short name and a colon, then the text, as "br: ¿Dónde está la
///     estación?". The text's own language is found by the translator.
/// </summary>
public static partial class CalculatorTranslation
{
    /// <summary>
    ///     What a line starts with, the language it translates to, and what the suggestions say of it; null for another
    ///     name of one, which works but isn't offered.
    /// </summary>
    public static IReadOnlyList<(string Prefix, string Target, string? Meaning)> Prefixes { get; } =
    [
        ("br", "pt", "the rest of the line in Portuguese (Brazil)"),
        ("en", "en", "the rest of the line in English (US)"),
        ("sp", "es", "the rest of the line in Spanish"),
        ("pt", "pt", null),
        ("es", "es", null),
    ];

    /// <returns>Whether the line starts as a translation, the text typed or not yet: nothing is offered in it.</returns>
    public static bool IsTranslation(string line) => TargetOf(StartOf().Match(line)) is not null;

    /// <returns>What the line asks for; null for a line that isn't a translation, or has no text yet.</returns>
    public static CalculatorTranslationModel? Of(string line)
    {
        Match start = StartOf().Match(line);
        string text = line[(start.Success ? start.Length : 0)..].Trim();

        return TargetOf(start) is string target && text.Length > 0 ? new CalculatorTranslationModel(target, text) : null;
    }

    private static string? TargetOf(Match start) =>
        start.Success
            ? Prefixes.FirstOrDefault(prefix =>
                prefix.Prefix.Equals(start.Groups["prefix"].Value, StringComparison.OrdinalIgnoreCase)).Target
            : null;

    [GeneratedRegex(@"^\s*(?<prefix>[A-Za-z]{2})\s*:")]
    private static partial Regex StartOf();
}
