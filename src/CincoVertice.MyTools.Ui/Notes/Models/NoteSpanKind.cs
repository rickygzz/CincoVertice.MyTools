namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>How a part of a note's markdown shows while it's typed.</summary>
public enum NoteSpanKind
{
    /// <summary>A heading's text, # at its start.</summary>
    Heading1,

    /// <summary>A heading's text, ## at its start.</summary>
    Heading2,

    /// <summary>A heading's text, ### or more at its start.</summary>
    Heading3,

    Bold,
    Italic,

    /// <summary>Code in backticks, or a line of a block between ``` lines, the ``` lines too.</summary>
    Code,

    /// <summary>In a code block of a language it knows (```json, ```cs, ...): what isn't colored, as punctuation.</summary>
    CodePlain,

    /// <summary>In a code block of a language it knows: a comment.</summary>
    CodeComment,

    /// <summary>In a code block: a keyword, or a command's option.</summary>
    CodeKeyword,

    /// <summary>In a code block: a string.</summary>
    CodeString,

    /// <summary>In a code block: a number.</summary>
    CodeNumber,

    /// <summary>In a code block: a function called, a command, a cmdlet.</summary>
    CodeFunction,

    /// <summary>In a code block: a JSON name, a shell's or PowerShell's variable.</summary>
    CodeKey,

    /// <summary>~~Crossed out~~, or ~with one~, as GitHub's.</summary>
    Strikethrough,

    /// <summary>==Marked==, as with a highlighter.</summary>
    Highlight,

    /// <summary>A link's text, or an address written out.</summary>
    Link,

    /// <summary>A list's - or 1. at a line's start, with a task's [ ] or [x].</summary>
    ListMarker,

    /// <summary>A quote's text, &gt; at its line's start.</summary>
    Quote,

    /// <summary>The marks of markdown itself, # ** * [ ]( ) &gt;, and a rule line: shown faint.</summary>
    Markup,
}
