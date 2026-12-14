using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using CincoVertice.Common.Utils.Highlighting;
using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Help.Services.Highlighting;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Help.Models;

namespace CincoVertice.MyTools.Ui.Win.Help.Services;

/// <summary>
///     A Markdown page as RTF, for a RichTextBox to show: headings, lists, code on a gray box, tables with lines, and
///     the images the page read (<see cref="MarkdownDocumentModel.Images"/>) as pictures.
///     A RichTextBox can't tell where a link or heading is in its text, so each starts with <see cref="Mark"/>: the
///     reader finds the marks, takes them out and keeps where they were.
/// </summary>
public static class MarkdownRtfWriter
{
    /// <summary>A character no page has: one of Unicode's for private use.</summary>
    public const char Mark = '';

    // Sizes in half points
    private const int TextSize = 20;
    private const int CodeSize = 18;

    // Lengths in twips, 1440 an inch
    private const int LevelIndent = 360;
    private const int MarkerWidth = 300;

    private static readonly Dictionary<string, byte[]> _noImages = [];

    // In the color tables: 1 text, 2 links, 3 code's background, 4 quiet text, 5 lines, 6 a table header's background,
    // 7 a highlighter's, ==marked==; then code's, as CodeSpanKind orders them: 8 comments, 9 keywords, 10 strings,
    // 11 numbers, 12 functions, 13 keys. A code block is a table cell filled with 3: RichEdit draws all the text of a
    // cell filled darker than about 50 in one color, so the dark one is 60 (measured: 48 lost them, 56 kept them)
    private static readonly string _lightColors =
        @"{\colortbl ;\red32\green32\blue32;\red0\green95\blue184;\red243\green243\blue243;\red96\green96\blue96;"
        + @"\red208\green208\blue208;\red234\green238\blue242;\red204\green240\blue196;"
        + CodeColorTable(isDark: false) + "}";

    private static readonly string _darkColors =
        @"{\colortbl ;\red222\green222\blue222;\red110\green170\blue255;\red60\green60\blue60;\red160\green160\blue160;"
        + @"\red80\green80\blue80;\red45\green52\blue62;\red40\green80\blue45;"
        + CodeColorTable(isDark: true) + "}";

    /// <summary>The page's background, under the RTF's colors.</summary>
    public static Color BackgroundOf(bool isDark) => DarkColorTable.BoxOf(isDark);

    /// <summary>
    ///     Takes the <see cref="Mark" />s out of a box holding a page's RTF, keeping the rest as it is.
    /// </summary>
    /// <returns>
    ///     Where each mark was, in the box's own positions once they're out, in the order of
    ///     <see cref="HelpRtfModel.Marks" />.
    /// </returns>
    public static IReadOnlyList<int> TakeMarks(RichTextBox box)
    {
        List<int> positions = [];
        string mark = Mark.ToString();

        for (int at = box.Find(mark, 0, RichTextBoxFinds.MatchCase | RichTextBoxFinds.NoHighlight);
             at >= 0;
             at = box.Find(mark, at, RichTextBoxFinds.MatchCase | RichTextBoxFinds.NoHighlight))
        {
            box.Select(at, 1);
            box.SelectedText = string.Empty;
            positions.Add(at);
        }

        return positions;
    }

    /// <param name="width">How wide the text can be, in twips: tables and code boxes take all of it.</param>
    /// <param name="isDark">Light text on a dark background, for Windows' dark mode.</param>
    public static HelpRtfModel Write(MarkdownDocumentModel document, int width, bool isDark = false)
    {
        var rtf = new StringBuilder(@"{\rtf1\ansi\ansicpg1252\deff0\uc1");
        rtf.Append(@"{\fonttbl{\f0\fswiss\fcharset0 Segoe UI;}{\f1\fmodern\fcharset0 Consolas;}}");
        rtf.Append(isDark ? _darkColors : _lightColors);
        rtf.Append(CultureInfo.InvariantCulture, $@"\viewkind4\f0\fs{TextSize}\cf1 ");
        var marks = new PageParts([], document.Images ?? _noImages);

        for (int i = 0; i < document.Blocks.Count; i++)
        {
            WriteBlock(rtf, marks, document.Blocks[i], i == 0, Math.Max(width, 2000));
        }

        rtf.Append('}');

        return new HelpRtfModel(rtf.ToString(), marks.Marks);
    }

    private static void WriteBlock(
        StringBuilder rtf,
        PageParts marks,
        MarkdownBlockModel block,
        bool isFirst,
        int width)
    {
        // A quote is further in, its text quieter
        int indent = (block.Level + (block.IsQuoted ? 1 : 0)) * LevelIndent;
        string color = block.IsQuoted ? @"\cf4" : @"\cf1";

        switch (block.Kind)
        {
            case MarkdownBlockKind.Heading:
                WriteHeading(rtf, marks, block, isFirst);
                break;

            case MarkdownBlockKind.ListItem:
                int itemIndent = indent + LevelIndent;
                Append(rtf, $@"\pard\li{itemIndent}\fi-{MarkerWidth}\tx{itemIndent}\sa60{color} ");
                rtf.Append(Escape(block.Marker ?? "•")).Append(@"\tab ");
                WriteInlines(rtf, marks, block.Inlines, TextSize, width - itemIndent);
                rtf.Append(@"\cf1\par").AppendLine();
                break;

            case MarkdownBlockKind.CodeBlock:
                WriteCode(rtf, block, indent, width);
                break;

            case MarkdownBlockKind.Table:
                WriteTable(rtf, marks, block, indent, width);
                break;

            case MarkdownBlockKind.Rule:
                // A row with a line under it, and nothing in it: RichEdit doesn't draw a paragraph's borders
                Append(rtf, $@"\trowd\trgaph0\trleft{indent}\clbrdrb\brdrs\brdrw10\brdrcf5\cellx{width}");
                rtf.Append(@"\pard\intbl\sa0\fs4\cell\row").AppendLine();
                Append(rtf, $@"\pard\sa0\fs{TextSize / 2}\par\fs{TextSize}").AppendLine();
                break;

            default:
                Append(rtf, $@"\pard\li{indent}\sa120{color} ");
                WriteInlines(rtf, marks, block.Inlines, TextSize, width - indent);
                rtf.Append(@"\cf1\par").AppendLine();
                break;
        }
    }

    private static void WriteHeading(
        StringBuilder rtf,
        PageParts marks,
        MarkdownBlockModel block,
        bool isFirst)
    {
        (int size, int before) = block.Level switch
        {
            1 => (36, 240),
            2 => (28, 360),
            3 => (24, 280),
            _ => (21, 240),
        };

        Append(rtf, $@"\pard\keepn\sb{(isFirst ? 0 : before)}\sa120\b\fs{size} ");
        marks.Marks.Add(new HelpRtfMarkModel(null, block.Anchor));
        rtf.Append(Escape(Mark.ToString()));
        WriteInlines(rtf, marks, block.Inlines, size, int.MaxValue);
        Append(rtf, $@"\b0\fs{TextSize}\par").AppendLine();
    }

    // In a box of one cell, its background gray: RichEdit shades a cell, not a paragraph
    private static void WriteCode(StringBuilder rtf, MarkdownBlockModel block, int indent, int width)
    {
        if (block.Language.Equals("mermaid", StringComparison.OrdinalIgnoreCase))
        {
            Append(rtf, $@"\pard\li{indent}\sa40\cf4\i\fs{CodeSize} A diagram, written as text (Mermaid):");
            Append(rtf, $@"\i0\cf1\fs{TextSize}\par").AppendLine();
        }

        Append(rtf, $@"\trowd\trgaph120\trleft{indent}\trpaddl120\trpaddr120\trpaddfl3\trpaddfr3");
        Append(rtf, $@"\clcbpat3{Borders()}\cellx{width}");
        Append(rtf, $@"\pard\intbl\sb80\sa80\f1\fs{CodeSize} ");
        WriteCodeText(rtf, block.PlainText, CodeBlockHighlighters.For(block.Language));
        Append(rtf, $@"\f0\fs{TextSize}\cell\row").AppendLine();
        Spacer(rtf);
    }

    // A code block's text, in its language's colors when it's one known
    private static void WriteCodeText(StringBuilder rtf, string code, ICodeHighlighter? highlighter)
    {
        int at = 0;

        foreach (CodeSpan span in highlighter?.Find(code) ?? [])
        {
            rtf.Append(Escape(code[at..span.Start]));
            Append(rtf, $@"{{\cf{ColorOf(span.Kind)} ");
            rtf.Append(Escape(code.Substring(span.Start, span.Length))).Append('}');
            at = span.Start + span.Length;
        }

        rtf.Append(Escape(code[at..]));
    }

    // Code's colors in the table, in the order of their places there (ColorOf)
    private static string CodeColorTable(bool isDark) => string.Concat(
        Enum.GetValues<CodeSpanKind>()
            .OrderBy(ColorOf)
            .Select(kind => CodeColors.Of(kind, isDark))
            .Select(color => FormattableString.Invariant($@"\red{color.R}\green{color.G}\blue{color.B};")));

    private static int ColorOf(CodeSpanKind kind) => kind switch
    {
        CodeSpanKind.Comment => 8,
        CodeSpanKind.Keyword => 9,
        CodeSpanKind.Text => 10,
        CodeSpanKind.Number => 11,
        CodeSpanKind.Function => 12,
        CodeSpanKind.Key => 13,
        _ => 1,
    };

    private static void WriteTable(
        StringBuilder rtf,
        PageParts marks,
        MarkdownBlockModel block,
        int indent,
        int width)
    {
        IReadOnlyList<IReadOnlyList<IReadOnlyList<MarkdownInlineModel>>> rows = block.Rows ?? [];

        if (rows.Count == 0 || rows[0].Count == 0)
        {
            return;
        }

        int[] rights = ColumnRights(rows, indent, width);

        for (int row = 0; row < rows.Count; row++)
        {
            Append(rtf, $@"\trowd\trgaph80\trleft{indent}");

            foreach (int right in rights)
            {
                Append(rtf, $@"{(row == 0 ? @"\clcbpat6" : string.Empty)}{Borders()}\cellx{right}");
            }

            for (int column = 0; column < rights.Length; column++)
            {
                MarkdownAlignment alignment = column < (block.Alignments?.Count ?? 0)
                    ? block.Alignments![column]
                    : MarkdownAlignment.Left;
                string lineUp = alignment switch
                {
                    MarkdownAlignment.Center => @"\qc",
                    MarkdownAlignment.Right => @"\qr",
                    _ => @"\ql",
                };

                rtf.Append(@"\pard\intbl\sb40\sa40").Append(lineUp).Append(row == 0 ? @"\b " : " ");
                int left = column == 0 ? indent : rights[column - 1];
                WriteInlines(
                    rtf,
                    marks,
                    column < rows[row].Count ? rows[row][column] : [],
                    TextSize,
                    rights[column] - left - 160);
                rtf.Append(row == 0 ? @"\b0\cell" : @"\cell");
            }

            rtf.Append(@"\row").AppendLine();
        }

        Spacer(rtf);
    }

    /// <returns>
    ///     Where each column ends, in twips: the table as wide as it can be, each column as wide as its longest text
    ///     wants, within limits, so a column of short names doesn't take as much as one of sentences.
    /// </returns>
    private static int[] ColumnRights(
        IReadOnlyList<IReadOnlyList<IReadOnlyList<MarkdownInlineModel>>> rows,
        int indent,
        int width)
    {
        int columns = rows[0].Count;
        double[] wants = new double[columns];

        foreach (IReadOnlyList<IReadOnlyList<MarkdownInlineModel>> row in rows)
        {
            for (int column = 0; column < Math.Min(columns, row.Count); column++)
            {
                string text = string.Concat(row[column].Select(piece => piece.Text));
                int length = text.Split('\n').Max(line => line.Length);
                wants[column] = Math.Max(wants[column], Math.Clamp(length, 4, 45));
            }
        }

        double total = wants.Sum();
        int available = width - indent;
        int[] rights = new int[columns];
        double right = indent;

        for (int column = 0; column < columns; column++)
        {
            right += available * wants[column] / total;
            rights[column] = (int)right;
        }

        return rights;
    }

    private static string Borders() =>
        @"\clbrdrt\brdrs\brdrw10\brdrcf5\clbrdrl\brdrs\brdrw10\brdrcf5"
        + @"\clbrdrb\brdrs\brdrw10\brdrcf5\clbrdrr\brdrs\brdrw10\brdrcf5";

    // Some space after a table, which its last row's own spacing doesn't give
    private static void Spacer(StringBuilder rtf) =>
        Append(rtf, $@"\pard\sa0\fs{TextSize / 2}\par\fs{TextSize}").AppendLine();

    private static void WriteInlines(
        StringBuilder rtf,
        PageParts marks,
        IReadOnlyList<MarkdownInlineModel> inlines,
        int size,
        int room)
    {
        for (int i = 0; i < inlines.Count; i++)
        {
            MarkdownInlineModel piece = inlines[i];

            // An image that was read is a picture; one that wasn't, or can't be shown, its description
            if (piece.Image is not null && marks.Images.TryGetValue(piece.Image, out byte[]? file)
                && TryWritePicture(rtf, file, room))
            {
                continue;
            }

            // A link starts with a mark, once for all its pieces, as long as all of them
            if (piece.Link is not null && (i == 0 || inlines[i - 1].Link != piece.Link))
            {
                int length = inlines.Skip(i).TakeWhile(next => next.Link == piece.Link).Sum(next => next.Text.Length);
                marks.Marks.Add(new HelpRtfMarkModel(piece.Link, null, length));
                rtf.Append(Escape(Mark.ToString()));
            }

            var format = new StringBuilder();

            if (piece.Link is not null)
            {
                format.Append(@"\cf2\ul");
            }

            if (piece.Style.HasFlag(MarkdownInlineStyle.Bold))
            {
                format.Append(@"\b");
            }

            if (piece.Style.HasFlag(MarkdownInlineStyle.Italic))
            {
                format.Append(@"\i");
            }

            if (piece.Style.HasFlag(MarkdownInlineStyle.Code))
            {
                Append(format, $@"\f1\fs{size - 2}\highlight3");
            }

            if (piece.Style.HasFlag(MarkdownInlineStyle.Strikethrough))
            {
                format.Append(@"\strike");
            }

            // Code keeps its own background
            if (piece.Style.HasFlag(MarkdownInlineStyle.Highlight) && !piece.Style.HasFlag(MarkdownInlineStyle.Code))
            {
                format.Append(@"\highlight7");
            }

            // The space ends the last control word; without one, it would be text
            rtf.Append('{').Append(format).Append(format.Length > 0 ? " " : string.Empty);
            rtf.Append(Escape(piece.Text)).Append('}');
        }
    }

    /// <summary>
    ///     An image as a PNG picture, at its size in pixels at 100% (RichEdit scales it with the text for its monitor),
    ///     made smaller to fit the room it has.
    /// </summary>
    /// <param name="room">How wide it can be, in twips.</param>
    /// <returns>False when the file isn't an image GDI+ reads.</returns>
    private static bool TryWritePicture(StringBuilder rtf, byte[] file, int room)
    {
        byte[] png;
        int width;
        int height;

        try
        {
            using var stream = new MemoryStream(file);
            using var image = Image.FromStream(stream);
            width = image.Width;
            height = image.Height;

            if (image.RawFormat.Equals(ImageFormat.Png))
            {
                png = file;
            }
            else
            {
                // RichEdit reads PNG and JPEG; a GIF or BMP is written again as PNG, the first frame of a GIF
                using var converted = new MemoryStream();
                image.Save(converted, ImageFormat.Png);
                png = converted.ToArray();
            }
        }
        catch (Exception ex) when (ex is ArgumentException or ExternalException or OutOfMemoryException)
        {
            return false;
        }

        // 15 twips a pixel at 96 pixels an inch
        int goalWidth = width * 15;
        int goalHeight = height * 15;
        int fit = Math.Max(room, 300);

        if (goalWidth > fit)
        {
            goalHeight = (int)((long)goalHeight * fit / goalWidth);
            goalWidth = fit;
        }

        Append(rtf, $@"{{\pict\pngblip\picw{width}\pich{height}\picwgoal{goalWidth}\pichgoal{goalHeight}");
        rtf.AppendLine();

        string hex = Convert.ToHexStringLower(png);

        // In lines, as RTF writers do: a reader may not like one of megabytes
        for (int start = 0; start < hex.Length; start += 128)
        {
            rtf.Append(hex, start, Math.Min(128, hex.Length - start)).AppendLine();
        }

        rtf.Append('}');

        return true;
    }

    /// <summary>Text as RTF: its special characters escaped, the others by their Unicode number.</summary>
    public static string Escape(string text)
    {
        var escaped = new StringBuilder(text.Length);

        foreach (char character in text)
        {
            switch (character)
            {
                case '\\' or '{' or '}':
                    escaped.Append('\\').Append(character);
                    break;

                case '\n':
                    escaped.Append(@"\line ");
                    break;

                case '\t':
                    escaped.Append(@"\tab ");
                    break;

                case < (char)128:
                    escaped.Append(character);
                    break;

                default:
                    // RTF has Unicode numbers as 16-bit signed, with a ? for readers that don't know it
                    escaped.Append(CultureInfo.InvariantCulture, $@"\u{(short)character}?");
                    break;
            }
        }

        return escaped.ToString();
    }

    private static StringBuilder Append(StringBuilder rtf, FormattableString text) =>
        rtf.Append(FormattableString.Invariant(text));

    /// <summary>What a page's writing gathers and needs: the marks so far, and the images read for it.</summary>
    private sealed record PageParts(List<HelpRtfMarkModel> Marks, IReadOnlyDictionary<string, byte[]> Images);
}
