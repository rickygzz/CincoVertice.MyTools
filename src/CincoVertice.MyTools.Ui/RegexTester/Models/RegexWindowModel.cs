namespace CincoVertice.MyTools.Ui.RegexTester.Models;

/// <summary>The regex tester's window, as the user left it last.</summary>
/// <param name="Width">Its width when not maximized, in pixels; the height too.</param>
/// <param name="TextPart">The part of the width the text takes, from 0 to 1, the matches and result taking the rest.</param>
public sealed record RegexWindowModel(int Width, int Height, bool IsMaximized, double TextPart);
