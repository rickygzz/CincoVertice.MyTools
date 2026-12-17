using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>A fenced code block put in a note, around the selection or with the caret inside it.</summary>
public static class NoteCodeBlocks
{
    private const string Fence = "```";

    /// <summary>
    ///     The toolbar's languages: plain text, then those notes and the preview color
    ///     (<see cref="Help.Services.Highlighting.CodeBlockHighlighters" />, which a test checks).
    /// </summary>
    public static IReadOnlyList<NoteCodeLanguageModel> Languages { get; } =
    [
        new("Plain text", string.Empty),
        new("Bash", "bash"),
        new("C#", "cs"),
        new("JavaScript", "js"),
        new("JSON", "json"),
        new("PowerShell", "powershell"),
        new("TypeScript", "ts"),
    ];

    /// <summary>
    ///     The selection in a block of a language, on lines of its own, the code kept selected; with nothing selected,
    ///     an empty block with the caret on its empty line.
    /// </summary>
    /// <param name="language">The name written after ```; empty for none.</param>
    public static NoteTextChangeModel Insert(string text, int selectionStart, int selectionLength, string language)
    {
        int start = Math.Clamp(selectionStart, 0, text.Length);
        int end = Math.Clamp(selectionStart + selectionLength, start, text.Length);
        string code = text[start..end];

        // Its own lines: a break before, unless at a line's start, and after, unless one follows
        string before = start > 0 && text[start - 1] != '\n' ? "\n" : string.Empty;
        string after = end < text.Length && text[end] != '\n' ? "\n" : string.Empty;

        // A selection of whole lines ends with its break, which then closes the code
        string ending = code.EndsWith('\n') ? string.Empty : "\n";
        string opening = before + Fence + language + "\n";
        string block = opening + code + ending + Fence + after;
        int caret = start + opening.Length;

        return new NoteTextChangeModel(start, end - start, block, caret, code.TrimEnd('\n').Length);
    }
}
