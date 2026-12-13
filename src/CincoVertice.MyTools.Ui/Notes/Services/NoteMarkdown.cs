using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>
///     Finds how a note's markdown shows while it's typed: headings, bold, italic, crossed out, marked, code, links,
///     lists, quotes, and the marks themselves faint. Line by line, as written, so a text being typed, half markdown,
///     shows what it has.
///     It never throws.
/// </summary>
public static class NoteMarkdown
{
    private static readonly TimeSpan _timeout = TimeSpan.FromMilliseconds(200);

    private static readonly Regex _heading = new(@"^ {0,3}(#{1,6})(?:[ \t]+|$)", RegexOptions.None, _timeout);
    private static readonly Regex _fence = new(@"^ {0,3}(```|~~~)", RegexOptions.None, _timeout);
    private static readonly Regex _rule = new(@"^ {0,3}([-*_])(?:[ \t]*\1){2,}[ \t]*$", RegexOptions.None, _timeout);
    private static readonly Regex _quote = new(@"^ {0,3}>[ \t]?", RegexOptions.None, _timeout);
    private static readonly Regex _list = new(
        @"^[ \t]*(?:[-*+]|\d{1,9}[.)])[ \t]+(?:\[[ xX]\][ \t]+)?",
        RegexOptions.None,
        _timeout);

    // In order of what wins where two could start: code first, since nothing inside it counts
    private static readonly Regex _inline = new(
        @"(?<code>(?<ticks>`+)[^`].*?\k<ticks>)"
        + @"|(?<bold>(?<b>\*\*|__)(?=\S)(?<boldText>.+?)(?<=\S)\k<b>)"
        + @"|(?<italic>\*(?=[^\s*])(?<italicText>.+?)(?<=[^\s*])\*)"
        + @"|(?<underscored>(?<![\p{L}\p{N}_])_(?=[^\s_])(?<underscoredText>.+?)(?<=[^\s_])_(?![\p{L}\p{N}_]))"
        + @"|(?<strike>(?<!~)(?<s>~~?)(?=[^\s~])(?<strikeText>.+?)(?<=[^\s~])\k<s>(?!~))"
        + @"|(?<marked>(?<!=)==(?=[^\s=])(?<markedText>.+?)(?<=[^\s=])==(?!=))"
        + @"|(?<link>!?\[(?<linkText>[^\]\n]*)\]\((?<linkTarget>[^)\s]*)\))"
        + @"|(?<url>(?:https?://|www\.)[^\s<>()\[\]]+[^\s<>()\[\].,;:!?'""])",
        RegexOptions.None,
        _timeout);

    public static IReadOnlyList<NoteSpanModel> Find(string text)
    {
        var spans = new List<NoteSpanModel>();
        bool isInFence = false;
        string? fence = null;
        int start = 0;

        try
        {
            while (start <= text.Length)
            {
                int end = text.IndexOf('\n', start);

                if (end < 0)
                {
                    end = text.Length;
                }

                string line = text[start..end];
                Match fenceMatch = _fence.Match(line);

                if (isInFence || fenceMatch.Success)
                {
                    Add(spans, start, line.Length, NoteSpanKind.Code);

                    // The block ends at a line with the same mark it started with
                    if (!isInFence)
                    {
                        isInFence = true;
                        fence = fenceMatch.Groups[1].Value;
                    }
                    else if (fenceMatch.Success && fenceMatch.Groups[1].Value == fence)
                    {
                        isInFence = false;
                    }
                }
                else
                {
                    FindInLine(spans, line, start);
                }

                start = end + 1;
            }
        }
        catch (RegexMatchTimeoutException)
        {
            // What was found so far: the rest shows plain
        }

        return spans;
    }

    private static void FindInLine(List<NoteSpanModel> spans, string line, int offset)
    {
        if (_heading.Match(line) is { Success: true } heading)
        {
            int level = heading.Groups[1].Length;

            Add(spans, offset, heading.Length, NoteSpanKind.Markup);
            Add(spans, offset + heading.Length, line.Length - heading.Length, level switch
            {
                1 => NoteSpanKind.Heading1,
                2 => NoteSpanKind.Heading2,
                _ => NoteSpanKind.Heading3,
            });

            return;
        }

        // Before lists: "- - -" and "***" are rules, not a list or bold
        if (_rule.IsMatch(line))
        {
            Add(spans, offset, line.Length, NoteSpanKind.Markup);

            return;
        }

        if (_quote.Match(line) is { Success: true } quote)
        {
            Add(spans, offset, quote.Length, NoteSpanKind.Markup);
            Add(spans, offset + quote.Length, line.Length - quote.Length, NoteSpanKind.Quote);

            return;
        }

        int rest = 0;

        if (_list.Match(line) is { Success: true } list)
        {
            // The indent stays plain, so a list inside another lines up
            int indent = line.Length - line.TrimStart(' ', '\t').Length;

            Add(spans, offset + indent, list.Length - indent, NoteSpanKind.ListMarker);
            rest = list.Length;
        }

        FindInline(spans, line, rest, offset);
    }

    private static void FindInline(List<NoteSpanModel> spans, string line, int from, int offset)
    {
        for (Match match = _inline.Match(line, from); match.Success; match = match.NextMatch())
        {
            int at = offset + match.Index;

            if (match.Groups["code"].Success)
            {
                Add(spans, at, match.Length, NoteSpanKind.Code);
            }
            else if (match.Groups["bold"].Success)
            {
                Marked(spans, at, match.Length, 2, NoteSpanKind.Bold);
            }
            else if (match.Groups["italic"].Success || match.Groups["underscored"].Success)
            {
                Marked(spans, at, match.Length, 1, NoteSpanKind.Italic);
            }
            else if (match.Groups["strike"].Success)
            {
                Marked(spans, at, match.Length, match.Groups["s"].Length, NoteSpanKind.Strikethrough);
            }
            else if (match.Groups["marked"].Success)
            {
                Marked(spans, at, match.Length, 2, NoteSpanKind.Highlight);
            }
            else if (match.Groups["link"].Success)
            {
                // An image is a link with a ! before it: the ! is a mark too
                int open = match.Value[0] == '!' ? 2 : 1;
                int text = match.Groups["linkText"].Length;

                Add(spans, at, open, NoteSpanKind.Markup);
                Add(spans, at + open, text, NoteSpanKind.Link);
                Add(spans, at + open + text, match.Length - open - text, NoteSpanKind.Markup);
            }
            else
            {
                Add(spans, at, match.Length, NoteSpanKind.Link);
            }
        }
    }

    // The marks faint at both ends, what they hold shown as the kind says
    private static void Marked(List<NoteSpanModel> spans, int start, int length, int mark, NoteSpanKind kind)
    {
        Add(spans, start, mark, NoteSpanKind.Markup);
        Add(spans, start + mark, length - (2 * mark), kind);
        Add(spans, start + length - mark, mark, NoteSpanKind.Markup);
    }

    private static void Add(List<NoteSpanModel> spans, int start, int length, NoteSpanKind kind)
    {
        if (length > 0)
        {
            spans.Add(new NoteSpanModel(start, length, kind));
        }
    }
}
