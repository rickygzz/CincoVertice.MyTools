namespace CincoVertice.MyTools.Ui.RegexTester.Models;

/// <summary>A line of the pattern, or of the replacement, told in words.</summary>
/// <param name="Level">How deep it is inside other parts; 0 for a heading and what's right under it.</param>
/// <param name="Part">The part, on one line and cut when long; empty for a heading.</param>
/// <param name="Meaning">What it matches, or writes.</param>
/// <param name="IsReplacement">Whether <paramref name="Start"/> is in the replacement, not the pattern.</param>
public sealed record RegexExplanationModel(
    int Level,
    string Part,
    string Meaning,
    int Start = 0,
    int Length = 0,
    bool IsReplacement = false,
    bool IsHeading = false)
{
    /// <summary>Its step under its heading: 3, or 3.1 for the first part inside the third; empty for a heading.</summary>
    public string Number { get; init; } = string.Empty;
}
