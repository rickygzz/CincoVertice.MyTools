namespace CincoVertice.MyTools.Ui.RegexTester.Models;

/// <summary>What another program makes of the pattern and its replacement.</summary>
/// <param name="IsRefused">Whether it can't run the pattern at all.</param>
/// <param name="IsSame">Whether it does the same as here.</param>
/// <param name="Lines">A heading that says it, then a line per part that's a problem.</param>
public sealed record RegexCompatibilityModel(
    bool IsRefused,
    bool IsSame,
    IReadOnlyList<RegexExplanationModel> Lines);
