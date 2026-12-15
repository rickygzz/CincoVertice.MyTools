using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>
///     Tab and Shift+Tab in a list: an item goes a level in, under the item before it, or a level out, beside the item
///     it was under, with its own items; numbers start again or go on as the items around it now say. The file keeps
///     Markdown's numbers at every level: the preview shows letters and roman numerals for the levels in.
/// </summary>
public static class NoteListLevels
{
    private const int TabWidth = 4;

    /// <summary>
    ///     Tab: with the caret in an item's mark (or just after it), that item and its own items a level in; with lines
    ///     selected, each item among them. Null when Tab types a tab.
    /// </summary>
    public static NoteTextChangeModel? Indent(string text, int selectionStart, int selectionLength) =>
        Shift(text, selectionStart, selectionLength, isIndent: true);

    /// <summary>
    ///     Shift+Tab: the caret's item and its own items a level out; with lines selected, each item among them. Null
    ///     when nothing can go out.
    /// </summary>
    public static NoteTextChangeModel? Outdent(string text, int selectionStart, int selectionLength) =>
        Shift(text, selectionStart, selectionLength, isIndent: false);

    private static NoteTextChangeModel? Shift(string text, int selectionStart, int selectionLength, bool isIndent)
    {
        int start = Math.Clamp(selectionStart, 0, text.Length);
        int end = Math.Clamp(start + Math.Max(0, selectionLength), start, text.Length);
        string[] old = text.Split('\n');
        int[] starts = StartsOf(old);
        int first = LineAt(starts, start);
        int last = LineAt(starts, end);

        // A selection ending at the start of a line doesn't take that line
        if (last > first && end == starts[last])
        {
            last--;
        }

        var lines = new List<string>(old);

        if (first == last)
        {
            // Tab only where the item starts: further on, it's a tab in the text
            if (ItemOf(lines[first]) is not ListItem item
                || (isIndent && (end > start || start - starts[first] > item.MarkLength)))
            {
                return null;
            }

            ShiftItem(lines, first, isIndent, withItsItems: true);
        }
        else
        {
            for (int i = first; i <= last; i++)
            {
                ShiftItem(lines, i, isIndent, withItsItems: false);
            }
        }

        return ChangeOf(old, starts, lines, start, end);
    }

    private static void ShiftItem(List<string> lines, int index, bool isIndent, bool withItsItems)
    {
        if (ItemOf(lines[index]) is not ListItem item)
        {
            return;
        }

        int end = withItsItems ? LastOfItsItems(lines, index, item.Width) : index;

        if (isIndent)
        {
            Indent(lines, index, end, item);
        }
        else
        {
            Outdent(lines, index, end, item);
        }
    }

    private static void Indent(List<string> lines, int index, int end, ListItem item)
    {
        // Under the item before it at its level; the first item of a list has none to go under
        int above = Above(lines, index, line => line.Width == item.Width, line => line.Width < item.Width);

        if (above < 0 || ItemOf(lines[above]) is not ListItem parent)
        {
            return;
        }

        int width = parent.ContentWidth;
        int before = Above(lines, index, line => line.Width == width, line => line.Width <= item.Width);
        string mark = before >= above && ItemOf(lines[before]) is ListItem sibling ? sibling.NextMark : item.FirstMark;

        Move(lines, index, end, item, width, mark);

        if (parent.Number is long number)
        {
            Renumber(lines, end + 1, item.Width, number + 1);
        }
    }

    private static void Outdent(List<string> lines, int index, int end, ListItem item)
    {
        if (item.Width == 0)
        {
            return;
        }

        int above = Above(lines, index, line => line.Width < item.Width, _ => false);
        ListItem? parent = above >= 0 ? ItemOf(lines[above]) : null;
        int width = parent?.Width ?? 0;
        string mark = parent?.NextMark ?? item.Mark;

        // The items that came after it at its level are its own now, numbered from 1; those after its parent go on
        // from it
        int next = Renumber(lines, end + 1, item.Width, 1);

        Move(lines, index, end, item, width, mark);

        if (ItemOf(lines[index])?.Number is long number)
        {
            Renumber(lines, next, width, number + 1);
        }
    }

    // The item at the index, given this width and mark, and its own items moved as far
    private static void Move(List<string> lines, int index, int end, ListItem item, int width, string mark)
    {
        int shift = width - item.Width;

        lines[index] = new string(' ', width) + mark + lines[index][(item.Indent.Length + item.Mark.Length)..];

        for (int i = index + 1; i <= end; i++)
        {
            if (lines[i].Trim().Length > 0)
            {
                lines[i] = new string(' ', Math.Max(0, WidthOf(lines[i]) + shift)) + lines[i].TrimStart(' ', '\t');
            }
        }
    }

    // Numbers the items at this width from the line given, on to the end of their list; where it ended
    private static int Renumber(List<string> lines, int from, int width, long number)
    {
        int i = from;

        for (; i < lines.Count; i++)
        {
            if (lines[i].Trim().Length == 0 || WidthOf(lines[i]) > width)
            {
                continue;
            }

            if (ItemOf(lines[i]) is not ListItem item || item.Width < width)
            {
                break;
            }

            if (item.Number is not null)
            {
                lines[i] = item.Indent + number + item.Delimiter + item.Space
                    + lines[i][(item.Indent.Length + item.Mark.Length)..];
                number++;
            }
        }

        return i;
    }

    // The nearest item above the line that's wanted, or -1 once one stops the search (or the list ends)
    private static int Above(List<string> lines, int index, Func<ListItem, bool> isWanted, Func<ListItem, bool> stops)
    {
        for (int i = index - 1; i >= 0; i--)
        {
            if (lines[i].Trim().Length == 0)
            {
                continue;
            }

            if (ItemOf(lines[i]) is not ListItem item)
            {
                // A paragraph indented belongs to an item; one that isn't ends the list
                if (WidthOf(lines[i]) > 0)
                {
                    continue;
                }

                return -1;
            }

            if (isWanted(item))
            {
                return i;
            }

            if (stops(item))
            {
                return -1;
            }
        }

        return -1;
    }

    // The last line further in than the item, below it: its own items and paragraphs
    private static int LastOfItsItems(List<string> lines, int index, int width)
    {
        int last = index;

        for (int i = index + 1; i < lines.Count; i++)
        {
            if (lines[i].Trim().Length == 0)
            {
                continue;
            }

            if (WidthOf(lines[i]) <= width)
            {
                break;
            }

            last = i;
        }

        return last;
    }

    private static NoteTextChangeModel? ChangeOf(string[] old, int[] starts, List<string> lines, int start, int end)
    {
        int changedFirst = -1;
        int changedLast = -1;

        for (int i = 0; i < old.Length; i++)
        {
            if (!string.Equals(old[i], lines[i], StringComparison.Ordinal))
            {
                changedFirst = changedFirst < 0 ? i : changedFirst;
                changedLast = i;
            }
        }

        if (changedFirst < 0)
        {
            return null;
        }

        int changeStart = starts[changedFirst];
        int changeEnd = starts[changedLast] + old[changedLast].Length;
        string changed = string.Join('\n', lines.Skip(changedFirst).Take(changedLast - changedFirst + 1));
        bool isCaret = end == start;
        int caret = Mapped(old, starts, lines, start, keepsLineStart: !isCaret);
        int selectionEnd = isCaret ? caret : Mapped(old, starts, lines, end, keepsLineStart: true);

        return new NoteTextChangeModel(changeStart, changeEnd - changeStart, changed, caret, selectionEnd - caret);
    }

    // Where a place of the old text is in the new one: as far into the line's text, after its new mark
    private static int Mapped(string[] old, int[] starts, List<string> lines, int position, bool keepsLineStart)
    {
        int line = LineAt(starts, position);
        int column = position - starts[line];
        int newStart = 0;

        for (int i = 0; i < line; i++)
        {
            newStart += lines[i].Length + 1;
        }

        if (string.Equals(old[line], lines[line], StringComparison.Ordinal) || (keepsLineStart && column == 0))
        {
            return newStart + Math.Min(column, lines[line].Length);
        }

        int oldMark = MarkLengthOf(old[line]);
        int newMark = MarkLengthOf(lines[line]);

        return newStart + (column >= oldMark ? newMark + column - oldMark : newMark);
    }

    private static int MarkLengthOf(string line) =>
        ItemOf(line)?.MarkLength ?? line.Length - line.TrimStart(' ', '\t').Length;

    private static int[] StartsOf(string[] lines)
    {
        var starts = new int[lines.Length];

        for (int i = 1; i < lines.Length; i++)
        {
            starts[i] = starts[i - 1] + lines[i - 1].Length + 1;
        }

        return starts;
    }

    private static int LineAt(int[] starts, int position)
    {
        int index = Array.BinarySearch(starts, position);

        return index >= 0 ? index : ~index - 1;
    }

    private static int WidthOf(string line)
    {
        int width = 0;

        foreach (char c in line)
        {
            if (c == ' ')
            {
                width++;
            }
            else if (c == '\t')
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

    private static ListItem? ItemOf(string line)
    {
        Match match = NoteLists.Item.Match(line);

        if (!match.Success)
        {
            return null;
        }

        string indent = match.Groups["indent"].Value;
        string space = match.Groups["space"].Value;
        int width = WidthOf(indent);
        string marker;
        long? number = null;
        string delimiter = string.Empty;

        if (match.Groups["bullet"].Success)
        {
            marker = match.Groups["bullet"].Value;
        }
        else
        {
            number = long.Parse(match.Groups["number"].Value);
            delimiter = match.Groups["delimiter"].Value;
            marker = match.Groups["number"].Value + delimiter;
        }

        int contentWidth = width + marker.Length;

        foreach (char c in space)
        {
            contentWidth += c == '\t' ? TabWidth - (contentWidth % TabWidth) : 1;
        }

        return new ListItem(indent, width, marker + space, marker, space, number, delimiter, contentWidth);
    }

    /// <param name="Mark">Its bullet or number and the space after it.</param>
    /// <param name="ContentWidth">How far in its text starts, in columns: where its own items go.</param>
    private sealed record ListItem(
        string Indent,
        int Width,
        string Mark,
        string Marker,
        string Space,
        long? Number,
        string Delimiter,
        int ContentWidth)
    {
        public int MarkLength => Indent.Length + Mark.Length;

        // The mark of the item after it
        public string NextMark => Number is long number ? (number + 1) + Delimiter + Space : Mark;

        // Its mark as the first item of a list
        public string FirstMark => Number is not null ? "1" + Delimiter + Space : Mark;
    }
}
