using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>
///     The numbers of a note's lists that show otherwise than written: inside another numbered list, as letters, then
///     roman numerals, as the preview shows them (<see cref="MarkdownListNumbers" />). The text keeps Markdown's
///     numbers; the editor only draws these over them.
/// </summary>
public static class NoteListNumbers
{
    private const int TabWidth = 4;

    /// <param name="text">The note.</param>
    /// <param name="spans">Its styles (<see cref="NoteMarkdown.Find" />): list marks say what are items.</param>
    public static IReadOnlyList<NoteListNumberModel> Find(string text, IReadOnlyList<NoteSpanModel> spans)
    {
        List<NoteListNumberModel> numbers = [];
        List<(int Width, bool IsNumbered)> open = [];
        int next = 0;

        for (int start = 0; start <= text.Length;)
        {
            int end = text.IndexOf('\n', start);
            end = end < 0 ? text.Length : end;

            while (next < spans.Count && (spans[next].Kind != NoteSpanKind.ListMarker || spans[next].Start < start))
            {
                next++;
            }

            int width = WidthOf(text, start, end);

            if (next < spans.Count && spans[next].Start <= end)
            {
                NoteSpanModel mark = spans[next];

                // Items as far in or further are done: this one is next to them, or out of them
                while (open.Count > 0 && open[^1].Width >= width)
                {
                    open.RemoveAt(open.Count - 1);
                }

                int digits = DigitsAt(text, mark.Start, mark.Start + mark.Length);
                bool isNumbered = digits > 0;

                if (isNumbered)
                {
                    string number = text.Substring(mark.Start, digits);
                    string shown = MarkdownListNumbers.Of(number, open.Count(item => item.IsNumbered));

                    if (!string.Equals(shown, number, StringComparison.Ordinal))
                    {
                        numbers.Add(new NoteListNumberModel(mark.Start, digits + 1, shown + text[mark.Start + digits]));
                    }
                }

                open.Add((width, isNumbered));
            }
            else if (width == 0 && start < end && !string.IsNullOrWhiteSpace(text[start..end]))
            {
                // A line not indented that isn't an item ends the lists
                open.Clear();
            }

            start = end + 1;
        }

        return numbers;
    }

    // The digits a number mark starts with, before its . or ); 0 for a bullet
    private static int DigitsAt(string text, int start, int end)
    {
        int at = start;

        while (at < end && char.IsAsciiDigit(text[at]))
        {
            at++;
        }

        return at > start && at < end && text[at] is '.' or ')' ? at - start : 0;
    }

    private static int WidthOf(string text, int start, int end)
    {
        int width = 0;

        for (int at = start; at < end; at++)
        {
            if (text[at] == ' ')
            {
                width++;
            }
            else if (text[at] == '\t')
            {
                width += TabWidth - (width % TabWidth);
            }
            else
            {
                break;
            }
        }

        return width;
    }
}
