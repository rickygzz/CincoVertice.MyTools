namespace CincoVertice.MyTools.Ui.RegexTester.Services;

/// <summary>
///     A part of a pattern as <see cref="RegexPatternParser"/> reads it: what it matches in words, and the parts inside
///     it, each told on its own line unless there's only a simple one, told on the same line (<see cref="Inline"/>).
/// </summary>
internal sealed class RegexExplanationNode
{
    public required int Start { get; init; }

    public required int End { get; set; }

    /// <summary>What it matches, once: "a digit".</summary>
    public required string Lead { get; set; }

    /// <summary>What it matches several times, after how many: "digits"; null to say how many times instead.</summary>
    public string? Plural { get; init; }

    /// <summary>The characters it stands for, when it's only text.</summary>
    public string? Literal { get; init; }

    /// <summary>Whether the text is matched in either case.</summary>
    public bool IgnoresCase { get; init; }

    /// <summary>What's inside, when it fits on the same line.</summary>
    public string? Inline { get; init; }

    /// <summary>What's said after how many times, before what's inside.</summary>
    public string Tail { get; init; } = string.Empty;

    /// <summary>How many times, as said after <see cref="Lead"/>.</summary>
    public string Times { get; set; } = string.Empty;

    /// <summary>The longest text it can match; null with no limit.</summary>
    public long? MaxLength { get; set; }

    public bool IsCapture { get; init; }

    public bool IsQuantified { get; set; }

    /// <summary>Whether it's one thing that can be told inside another's line.</summary>
    public bool IsSimple { get; init; }

    public IReadOnlyList<RegexExplanationNode> Children { get; init; } = [];

    public string Meaning =>
        Lead + Times + Tail + (Inline is not null ? ": " + Inline : Children.Count > 0 ? ":" : string.Empty);
}
