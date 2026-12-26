namespace CincoVertice.MyTools.Ui.RegexTester.Services;

/// <summary>A piece of a pattern as written, for checking it against another program's rules.</summary>
/// <param name="MaxLength">The longest text what's inside a group can match; null with no limit.</param>
internal readonly record struct RegexToken(RegexTokenKind Kind, int Start, int End, long? MaxLength = 0);
