namespace CincoVertice.MyTools.Ui.Help.Models;

/// <summary>How a piece of a Markdown line looks; several can go together, as bold italic.</summary>
[Flags]
public enum MarkdownInlineStyle
{
    None = 0,
    Bold = 1,
    Italic = 2,
    Code = 4,

    /// <summary>~~Crossed out~~, or ~with one~.</summary>
    Strikethrough = 8,

    /// <summary>==Marked==, as with a highlighter.</summary>
    Highlight = 16,
}
