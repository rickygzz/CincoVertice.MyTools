using System.Drawing;
using System.Globalization;
using System.Net;
using System.Text;
using CincoVertice.Common.Utils.Highlighting;
using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Help.Services.Highlighting;

namespace CincoVertice.MyTools.Ui.Help.Services;

/// <summary>
///     A Markdown page as one HTML file, as the preview shows it (<c>MarkdownRtfWriter</c>): headings, lists and tasks,
///     code in its language's colors, tables, quotes, and the pictures read (<see cref="MarkdownDocumentModel.Images" />)
///     inside it, so the file needs nothing beside it. Light colors, for reading and printing.
/// </summary>
public static class MarkdownHtmlWriter
{
    private const string Style = """
        body { margin: 0; background: #ffffff; color: #202020; font: 15px/1.5 "Segoe UI", system-ui, sans-serif; }
        main { max-width: 52em; margin: 0 auto; padding: 2em 1.5em; }
        h1, h2, h3, h4, h5, h6 { line-height: 1.25; margin: 1.4em 0 0.5em; }
        h1:first-child, h2:first-child, h3:first-child { margin-top: 0; }
        p { margin: 0 0 0.8em; }
        a { color: #005fb8; }
        code, pre { font-family: Consolas, "Cascadia Mono", monospace; font-size: 0.92em; }
        code { background: #f3f3f3; padding: 0.1em 0.3em; border-radius: 3px; }
        pre { background: #f3f3f3; border: 1px solid #d0d0d0; border-radius: 4px; padding: 0.7em 0.9em; overflow-x: auto; }
        pre code { background: none; padding: 0; }
        .item { margin: 0 0 0.3em; padding-left: 1.4em; text-indent: -1.4em; }
        .marker { display: inline-block; min-width: 1.4em; text-indent: 0; }
        .item input { margin: 0 0.4em 0 0; vertical-align: middle; }
        blockquote { margin: 0 0 0.8em; padding: 0 0 0 1em; border-left: 3px solid #d0d0d0; color: #606060; }
        table { border-collapse: collapse; margin: 0 0 1em; }
        th, td { border: 1px solid #d0d0d0; padding: 0.3em 0.6em; vertical-align: top; }
        th { background: #eaeef2; }
        hr { border: none; border-top: 1px solid #d0d0d0; margin: 1.2em 0; }
        mark { background: #ccf0c4; color: inherit; }
        img { max-width: 100%; }
        .caption { color: #606060; font-style: italic; margin: 0 0 0.3em; }
        @media print { main { max-width: none; padding: 0; } pre { white-space: pre-wrap; } }
        """;

    private static readonly Dictionary<string, byte[]> _noImages = [];

    // Code's colors, one class per kind (ClassOf), as every editor colors code
    private static readonly string _codeStyle = string.Join("\n", Enum.GetValues<CodeSpanKind>().Select(CodeStyleOf));

    /// <param name="document">The page, with its pictures.</param>
    /// <param name="title">The page's title, which a browser shows on its tab.</param>
    public static string Write(MarkdownDocumentModel document, string title)
    {
        var html = new StringBuilder();
        IReadOnlyDictionary<string, byte[]> images = document.Images ?? _noImages;

        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html>");
        html.AppendLine("<head>");
        html.AppendLine("<meta charset=\"utf-8\">");
        html.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        html.Append("<title>").Append(Escape(title)).AppendLine("</title>");
        html.Append("<style>\n").Append(Style).Append('\n').Append(_codeStyle).AppendLine("\n</style>");
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        html.AppendLine("<main>");

        bool isQuoting = false;

        foreach (MarkdownBlockModel block in document.Blocks)
        {
            // A quote is the blocks in a row that are in it
            if (block.IsQuoted != isQuoting)
            {
                html.AppendLine(block.IsQuoted ? "<blockquote>" : "</blockquote>");
                isQuoting = block.IsQuoted;
            }

            WriteBlock(html, block, images);
        }

        if (isQuoting)
        {
            html.AppendLine("</blockquote>");
        }

        html.AppendLine("</main>");
        html.AppendLine("</body>");
        html.AppendLine("</html>");

        return html.ToString();
    }

    private static void WriteBlock(
        StringBuilder html,
        MarkdownBlockModel block,
        IReadOnlyDictionary<string, byte[]> images)
    {
        switch (block.Kind)
        {
            case MarkdownBlockKind.Heading:
                int level = Math.Clamp(block.Level, 1, 6);
                html.Append(CultureInfo.InvariantCulture, $"<h{level}");

                if (block.Anchor is not null)
                {
                    html.Append(" id=\"").Append(Escape(block.Anchor)).Append('"');
                }

                html.Append('>');
                WriteInlines(html, block.Inlines, images);
                html.AppendLine(CultureInfo.InvariantCulture, $"</h{level}>");
                break;

            case MarkdownBlockKind.ListItem:
                html.Append("<div class=\"item\"").Append(IndentOf(block.Level + 1)).Append('>');
                WriteMarker(html, block.Marker ?? "•");
                WriteInlines(html, block.Inlines, images);
                html.AppendLine("</div>");
                break;

            case MarkdownBlockKind.CodeBlock:
                WriteCode(html, block);
                break;

            case MarkdownBlockKind.Table:
                WriteTable(html, block, images);
                break;

            case MarkdownBlockKind.Rule:
                html.AppendLine("<hr>");
                break;

            default:
                html.Append("<p").Append(IndentOf(block.Level)).Append('>');
                WriteInlines(html, block.Inlines, images);
                html.AppendLine("</p>");
                break;
        }
    }

    // A task's box as a box that shows ticked or not; any other marker as written
    private static void WriteMarker(StringBuilder html, string marker)
    {
        switch (marker)
        {
            case "☐":
                html.Append("<input type=\"checkbox\" disabled>");
                break;

            case "☑":
                html.Append("<input type=\"checkbox\" disabled checked>");
                break;

            default:
                html.Append("<span class=\"marker\">").Append(Escape(marker)).Append("</span>");
                break;
        }
    }

    private static void WriteCode(StringBuilder html, MarkdownBlockModel block)
    {
        if (block.Language.Equals("mermaid", StringComparison.OrdinalIgnoreCase))
        {
            html.Append("<p class=\"caption\"").Append(IndentOf(block.Level))
                .AppendLine(">A diagram, written as text (Mermaid):</p>");
        }

        string code = block.PlainText;
        string language = block.Language.Length == 0 ? string.Empty : $" class=\"language-{Escape(block.Language)}\"";
        int at = 0;

        html.Append("<pre").Append(IndentOf(block.Level)).Append("><code").Append(language).Append('>');

        foreach (CodeSpan span in CodeBlockHighlighters.For(block.Language)?.Find(code) ?? [])
        {
            html.Append(Escape(code[at..span.Start]));
            html.Append("<span class=\"").Append(ClassOf(span.Kind)).Append("\">");
            html.Append(Escape(code.Substring(span.Start, span.Length))).Append("</span>");
            at = span.Start + span.Length;
        }

        html.Append(Escape(code[at..])).AppendLine("</code></pre>");
    }

    private static string CodeStyleOf(CodeSpanKind kind)
    {
        Color color = CodeColors.Of(kind, isDark: false);

        return FormattableString.Invariant($".{ClassOf(kind)} {{ color: #{color.R:x2}{color.G:x2}{color.B:x2}; }}");
    }

    private static string ClassOf(CodeSpanKind kind) => kind switch
    {
        CodeSpanKind.Comment => "comment",
        CodeSpanKind.Keyword => "keyword",
        CodeSpanKind.Text => "string",
        CodeSpanKind.Number => "number",
        CodeSpanKind.Function => "function",
        CodeSpanKind.Key => "key",
        _ => "plain",
    };

    // The first row is the header, as Markdown writes it
    private static void WriteTable(
        StringBuilder html,
        MarkdownBlockModel block,
        IReadOnlyDictionary<string, byte[]> images)
    {
        IReadOnlyList<IReadOnlyList<IReadOnlyList<MarkdownInlineModel>>> rows = block.Rows ?? [];

        html.Append("<table").Append(IndentOf(block.Level)).AppendLine(">");

        for (int row = 0; row < rows.Count; row++)
        {
            string cell = row == 0 ? "th" : "td";

            html.Append("<tr>");

            for (int column = 0; column < rows[row].Count; column++)
            {
                MarkdownAlignment alignment = block.Alignments is { } alignments && column < alignments.Count
                    ? alignments[column]
                    : MarkdownAlignment.Left;

                html.Append('<').Append(cell);

                if (alignment != MarkdownAlignment.Left)
                {
                    html.Append(" style=\"text-align: ")
                        .Append(alignment == MarkdownAlignment.Center ? "center" : "right")
                        .Append('"');
                }

                html.Append('>');
                WriteInlines(html, rows[row][column], images);
                html.Append("</").Append(cell).Append('>');
            }

            html.AppendLine("</tr>");
        }

        html.AppendLine("</table>");
    }

    private static void WriteInlines(
        StringBuilder html,
        IReadOnlyList<MarkdownInlineModel> inlines,
        IReadOnlyDictionary<string, byte[]> images)
    {
        foreach (MarkdownInlineModel inline in inlines)
        {
            if (inline.Image is string image)
            {
                string source = images.TryGetValue(image, out byte[]? bytes) ? DataLinkOf(bytes, image) : image;

                html.Append("<img src=\"").Append(Escape(SafeLink(source))).Append("\" alt=\"")
                    .Append(Escape(inline.Text)).Append("\">");

                continue;
            }

            string text = Escape(inline.Text).Replace("\n", "<br>\n", StringComparison.Ordinal);
            MarkdownInlineStyle style = inline.Style;

            if (style.HasFlag(MarkdownInlineStyle.Code))
            {
                text = $"<code>{text}</code>";
            }

            if (style.HasFlag(MarkdownInlineStyle.Italic))
            {
                text = $"<em>{text}</em>";
            }

            if (style.HasFlag(MarkdownInlineStyle.Bold))
            {
                text = $"<strong>{text}</strong>";
            }

            if (style.HasFlag(MarkdownInlineStyle.Strikethrough))
            {
                text = $"<del>{text}</del>";
            }

            if (style.HasFlag(MarkdownInlineStyle.Highlight))
            {
                text = $"<mark>{text}</mark>";
            }

            if (inline.Link is string link)
            {
                text = $"<a href=\"{Escape(SafeLink(link))}\">{text}</a>";
            }

            html.Append(text);
        }
    }

    // How far in a block is, as the preview puts it: a list's depth, or under a list item
    private static string IndentOf(int level) =>
        level <= 0 ? string.Empty : FormattableString.Invariant($" style=\"margin-left: {level * 1.5}em\"");

    // A picture's bytes as a link of their own, so the file shows it anywhere
    private static string DataLinkOf(byte[] bytes, string link) =>
        $"data:{TypeOf(bytes, link)};base64,{Convert.ToBase64String(bytes)}";

    private static string TypeOf(byte[] bytes, string link)
    {
        ReadOnlySpan<byte> start = bytes.AsSpan(0, Math.Min(bytes.Length, 12));

        if (start.StartsWith((byte[])[0x89, (byte)'P', (byte)'N', (byte)'G']))
        {
            return "image/png";
        }

        if (start.StartsWith((byte[])[0xFF, 0xD8]))
        {
            return "image/jpeg";
        }

        if (start.StartsWith("GIF8"u8))
        {
            return "image/gif";
        }

        if (start.StartsWith("BM"u8))
        {
            return "image/bmp";
        }

        if (start.Length == 12 && start.StartsWith("RIFF"u8) && start[8..].SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        return Path.GetExtension(link).ToUpperInvariant() == ".SVG" ? "image/svg+xml" : "application/octet-stream";
    }

    // A link that runs script when opened goes nowhere: a note's text could be anyone's
    private static string SafeLink(string link)
    {
        string scheme = link.TrimStart().Split(':', 2)[0].ToUpperInvariant();

        return link.Contains(':', StringComparison.Ordinal) && scheme is "JAVASCRIPT" or "VBSCRIPT" ? "#" : link;
    }

    private static string Escape(string text) => WebUtility.HtmlEncode(text);
}
