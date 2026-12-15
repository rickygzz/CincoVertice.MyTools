using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>
///     Enter in a list item starts the next one (the next number, an unticked task); Enter on an empty item ends the
///     list, taking its mark away.
/// </summary>
public static class NoteLists
{
    /// <summary>A list item's start: its indent, bullet or number, the space after it, and a task's box.</summary>
    internal static readonly Regex Item = new(
        @"^(?<indent>[ \t]*)(?:(?<bullet>[-*+])|(?<number>\d{1,9})(?<delimiter>[.)]))(?<space>[ \t]+)(?<task>\[[ xX]\][ \t]+)?",
        RegexOptions.None,
        TimeSpan.FromMilliseconds(100));

    /// <returns>What Enter does at the caret; null for a plain new line.</returns>
    public static NoteTextChangeModel? Enter(string text, int caret)
    {
        caret = Math.Clamp(caret, 0, text.Length);
        int lineStart = caret == 0 ? 0 : text.LastIndexOf('\n', caret - 1) + 1;
        int lineEnd = text.IndexOf('\n', caret);
        lineEnd = lineEnd < 0 ? text.Length : lineEnd;
        Match item = Item.Match(text[lineStart..lineEnd]);

        // Before its mark, or in it, Enter is a new line above
        if (!item.Success || caret < lineStart + item.Length)
        {
            return null;
        }

        if (text[(lineStart + item.Length)..lineEnd].Trim().Length == 0)
        {
            return new NoteTextChangeModel(lineStart, lineEnd - lineStart, string.Empty, lineStart);
        }

        string mark = item.Groups["bullet"].Success
            ? item.Groups["bullet"].Value
            : (long.Parse(item.Groups["number"].Value) + 1) + item.Groups["delimiter"].Value;
        string next = "\n" + item.Groups["indent"].Value + mark + item.Groups["space"].Value
            + (item.Groups["task"].Success ? "[ ] " : string.Empty);

        return new NoteTextChangeModel(caret, 0, next, caret + next.Length);
    }
}
