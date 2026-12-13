using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>Ticks a task, <c>- [ ]</c> to <c>- [x]</c>, or unticks it.</summary>
public static class NoteTasks
{
    private static readonly Regex _task = new(
        @"^(?<before>[ \t]*(?:[-*+]|\d{1,9}[.)])[ \t]+)\[(?<mark>[ xX])\]",
        RegexOptions.None,
        TimeSpan.FromMilliseconds(100));

    /// <param name="index">A character of the task's line.</param>
    /// <param name="onBox">Only when that character is in its box, <c>[ ]</c>, as for a click; else anywhere on it.</param>
    /// <returns>The change, which leaves the caret where it is; null when it's no task.</returns>
    public static NoteTextChangeModel? Toggle(string text, int index, int caret, bool onBox)
    {
        index = Math.Clamp(index, 0, text.Length);
        int lineStart = index == 0 ? 0 : text.LastIndexOf('\n', index - 1) + 1;
        int lineEnd = text.IndexOf('\n', index);
        Match task = _task.Match(text[lineStart..(lineEnd < 0 ? text.Length : lineEnd)]);

        if (!task.Success)
        {
            return null;
        }

        int box = lineStart + task.Groups["before"].Length;

        if (onBox && (index < box || index > box + 2))
        {
            return null;
        }

        string mark = task.Groups["mark"].Value == " " ? "x" : " ";

        return new NoteTextChangeModel(box + 1, 1, mark, caret);
    }
}
