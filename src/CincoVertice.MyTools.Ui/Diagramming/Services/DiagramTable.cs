using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     The tables of a diagram (<see cref="DiagramShapeKind.Table"/>): their columns and rows, sized from their text
///     or as dragged, and scaled into the shape's box; the cells drawn (<see cref="Drawn"/>), which every renderer
///     draws, so files and pictures need nothing of their own; and tables read from pasted text.
/// </summary>
public static partial class DiagramTable
{
    public const int MinColumnWidth = 24;
    public const int MaxRows = 500;
    public const int MaxColumns = 50;

    // A new column's width, and the room around a cell's text
    private const int DefaultColumnWidth = 80;
    private const int CellPaddingX = 8;
    private const int CellPaddingY = 5;

    // The ids of the cells drawn: below zero, so they never meet a shape's; fewer cells than this in any table
    private const int IdsPerTable = 100_000;

    // How much of the line's color the header's fill takes, when the shape has no title fill of its own
    private const float HeaderShade = 0.12f;

    /// <summary>What a new table holds: a header and two empty rows.</summary>
    public static DiagramTableModel Default { get; } = new(
    [
        ["Column 1", "Column 2", "Column 3"],
        ["", "", ""],
        ["", "", ""],
    ]);

    /// <summary>
    ///     The same table with every row as long as the longest, at least one cell, \n lines, and sizes only when
    ///     there's one for each column or row.
    /// </summary>
    public static DiagramTableModel Normalized(DiagramTableModel table)
    {
        int columns = Math.Clamp(table.Rows.Count == 0 ? 1 : table.Rows.Max(row => row.Count), 1, MaxColumns);
        List<IReadOnlyList<string>> rows =
        [
            .. table.Rows.Take(MaxRows).Select(row => (IReadOnlyList<string>)
            [
                .. Enumerable.Range(0, columns)
                    .Select(column => column < row.Count ? (row[column] ?? string.Empty).ReplaceLineEndings("\n") : string.Empty),
            ]),
        ];

        if (rows.Count == 0)
        {
            rows.Add([.. Enumerable.Repeat(string.Empty, columns)]);
        }

        return table with
        {
            Rows = rows,
            ColumnWidths = table.ColumnWidths?.Count == columns
                ? [.. table.ColumnWidths.Select(width => Math.Max(width, MinColumnWidth))]
                : null,
            RowHeights = table.RowHeights?.Count == rows.Count ? [.. table.RowHeights.Select(height => Math.Max(height, 0))] : null,
        };
    }

    /// <summary>Each column's width before the shape is scaled: as dragged, or its widest line's.</summary>
    public static IReadOnlyList<float> ColumnWidthsOf(DiagramTableModel table, int fontSize)
    {
        if (table.ColumnWidths is { } stored && stored.Count == table.ColumnCount)
        {
            return [.. stored.Select(width => (float)Math.Max(width, MinColumnWidth))];
        }

        return
        [
            .. Enumerable.Range(0, table.ColumnCount).Select(column => Math.Max(
                MinColumnWidth,
                table.Rows.Max(row => WidestLine(row[column], fontSize)) + (2 * CellPaddingX))),
        ];
    }

    /// <summary>
    ///     Each row's height before the shape is scaled: as high as its text, wrapped in its columns, needs, or as
    ///     dragged when that's higher.
    /// </summary>
    public static IReadOnlyList<float> RowHeightsOf(DiagramTableModel table, IReadOnlyList<float> widths, int fontSize)
    {
        float lineHeight = DiagramTextLayout.LineHeightOf(fontSize);

        return
        [
            .. table.Rows.Select((row, index) =>
            {
                int lines = row
                    .Select((cell, column) => cell.Length == 0
                        ? 1
                        : DiagramTextLayout.Wrap(cell, Math.Max(1, widths[column] - (2 * CellPaddingX)), fontSize).Count)
                    .Max();
                float natural = (lines * lineHeight) + (2 * CellPaddingY);

                return table.RowHeights is { } stored && index < stored.Count ? Math.Max(natural, stored[index]) : natural;
            }),
        ];
    }

    /// <summary>How large a table is drawn at its own size, before its shape is scaled.</summary>
    public static Size NaturalSize(DiagramTableModel table, DiagramStyleModel style)
    {
        table = Normalized(table);
        IReadOnlyList<float> widths = ColumnWidthsOf(table, style.FontSize);

        return new Size(
            (int)Math.Ceiling(widths.Sum()),
            (int)Math.Ceiling(RowHeightsOf(table, widths, style.FontSize).Sum()));
    }

    /// <summary>
    ///     The bounds a table's shape gets when its table changes: as large as the new table at the scale the shape
    ///     had, from the same top left corner.
    /// </summary>
    public static Rectangle Rescaled(DiagramShapeModel shape, DiagramTableModel table)
    {
        (float scaleX, float scaleY) = ScaleOf(shape);
        Size size = NaturalSize(table, shape.Style);

        return new Rectangle(
            shape.Bounds.Location,
            new Size(
                Math.Max(MinColumnWidth, (int)Math.Round(size.Width * scaleX)),
                Math.Max(1, (int)Math.Round(size.Height * scaleY))));
    }

    /// <summary>
    ///     Where a table's columns and rows start and end in its shape, left to right and top to bottom: one more
    ///     than there are columns and rows.
    /// </summary>
    public static (IReadOnlyList<float> Xs, IReadOnlyList<float> Ys) GridOf(DiagramShapeModel shape)
    {
        DiagramTableModel table = TableOf(shape);
        IReadOnlyList<float> widths = ColumnWidthsOf(table, shape.Style.FontSize);
        IReadOnlyList<float> heights = RowHeightsOf(table, widths, shape.Style.FontSize);

        return (
            Edges(shape.Bounds.Left, shape.Bounds.Width, widths),
            Edges(shape.Bounds.Top, shape.Bounds.Height, heights));
    }

    public static Rectangle CellBounds(DiagramShapeModel shape, int row, int column)
    {
        (IReadOnlyList<float> xs, IReadOnlyList<float> ys) = GridOf(shape);

        return Rectangle.FromLTRB(
            (int)Math.Round(xs[column]),
            (int)Math.Round(ys[row]),
            (int)Math.Round(xs[column + 1]),
            (int)Math.Round(ys[row + 1]));
    }

    /// <returns>The cell at a point of the diagram; null outside the table.</returns>
    public static (int Row, int Column)? CellAt(DiagramShapeModel shape, PointF point)
    {
        (IReadOnlyList<float> xs, IReadOnlyList<float> ys) = GridOf(shape);
        int column = IndexIn(xs, point.X);
        int row = IndexIn(ys, point.Y);

        return column < 0 || row < 0 ? null : (row, column);
    }

    /// <returns>
    ///     The border inside the table near a point, columns first; null when there's none. Its outer edges are the
    ///     shape's own, which scale it.
    /// </returns>
    public static DiagramTableBorderModel? BorderAt(DiagramShapeModel shape, PointF point, float distance)
    {
        (IReadOnlyList<float> xs, IReadOnlyList<float> ys) = GridOf(shape);

        if (point.Y >= ys[0] && point.Y <= ys[^1])
        {
            for (int i = 1; i < xs.Count - 1; i++)
            {
                if (Math.Abs(point.X - xs[i]) <= distance)
                {
                    return new DiagramTableBorderModel(IsColumn: true, i - 1);
                }
            }
        }

        if (point.X >= xs[0] && point.X <= xs[^1])
        {
            for (int i = 1; i < ys.Count - 1; i++)
            {
                if (Math.Abs(point.Y - ys[i]) <= distance)
                {
                    return new DiagramTableBorderModel(IsColumn: false, i - 1);
                }
            }
        }

        return null;
    }

    /// <summary>
    ///     A table's shape with a border dragged, by pixels of the diagram. A border between columns takes from the
    ///     column on its other side, so the table keeps its width, and its height follows the text wrapped again;
    ///     one between rows makes the row above it, and the table, higher or lower, but never lower than its text.
    /// </summary>
    public static DiagramShapeModel Resized(DiagramShapeModel shape, DiagramTableBorderModel border, float delta)
    {
        DiagramTableModel table = TableOf(shape);
        (float scaleX, float scaleY) = ScaleOf(shape);
        int fontSize = shape.Style.FontSize;
        List<float> widths = [.. ColumnWidthsOf(table, fontSize)];
        int i = border.Index;

        if (border.IsColumn)
        {
            float change = Math.Clamp(delta / scaleX, MinColumnWidth - widths[i], widths[i + 1] - MinColumnWidth);

            widths[i] += change;
            widths[i + 1] -= change;
            table = table with { ColumnWidths = [.. widths.Select(width => (int)Math.Round(width))] };
        }
        else
        {
            List<float> heights = [.. RowHeightsOf(table, widths, fontSize)];
            float natural = RowHeightsOf(table with { RowHeights = null }, widths, fontSize)[i];

            heights[i] = Math.Max(natural, heights[i] + (delta / scaleY));
            table = table with { RowHeights = [.. heights.Select(height => (int)Math.Round(height))] };
        }

        Size size = NaturalSize(table, shape.Style);

        return shape with
        {
            Table = table,
            Bounds = new Rectangle(
                shape.Bounds.Location,
                new Size(shape.Bounds.Width, Math.Max(1, (int)Math.Round(size.Height * scaleY)))),
        };
    }

    /// <summary>
    ///     The diagram as drawn: each table its box, with the same id, so the connectors attached to it are still
    ///     drawn, filled and outlined as the shape is, then a box for each cell, with its text; the header's bold
    ///     on its own fill. In a box smaller than the table, the text is drawn smaller to fit.
    /// </summary>
    public static DiagramModel Drawn(DiagramModel diagram)
    {
        if (!diagram.Shapes.Any(shape => shape.Kind == DiagramShapeKind.Table))
        {
            return diagram;
        }

        return diagram with
        {
            Shapes =
            [
                .. diagram.Shapes.SelectMany(shape => shape.Kind == DiagramShapeKind.Table ? ShapesOf(shape) : [shape]),
            ],
        };
    }

    /// <summary>The header's fill: the shape's title fill, none when that's none, else its fill a little darker.</summary>
    public static Color HeaderFill(DiagramStyleModel style)
    {
        if (!style.TitleFill.IsEmpty)
        {
            return style.TitleFill.A == 0 ? Color.Empty : style.TitleFill;
        }

        Color fill = style.Fill.IsEmpty || style.Fill.A == 0 ? Color.White : style.Fill;

        return Color.FromArgb(
            fill.A,
            Mix(fill.R, style.Line.R),
            Mix(fill.G, style.Line.G),
            Mix(fill.B, style.Line.B));
    }

    /// <summary>A table's text, a line per row, for Find and the layers panel.</summary>
    public static string TextOf(DiagramTableModel table) =>
        string.Join("\n", table.Rows.Select(row => string.Join("  ", row.Where(cell => cell.Length > 0))));

    /// <summary>
    ///     A table from text copied out of a spreadsheet (cells between tabs, rows on lines, a cell with a line
    ///     break in quotes, as Excel and Google Sheets copy them) or a Markdown table; null when the text is
    ///     neither, or larger than a table can be.
    /// </summary>
    public static DiagramTableModel? FromText(string text)
    {
        text = text.ReplaceLineEndings("\n").Trim('\n');

        if (text.Length == 0)
        {
            return null;
        }

        List<List<string>>? rows = FromMarkdown(text) ?? FromTabs(text);

        if (rows is null || rows.Count > MaxRows || rows.Max(row => row.Count) > MaxColumns)
        {
            return null;
        }

        return Normalized(new DiagramTableModel([.. rows.Select(row => (IReadOnlyList<string>)row)]));
    }

    public static DiagramTableModel WithCell(DiagramTableModel table, int row, int column, string text) =>
        table with
        {
            Rows =
            [
                .. table.Rows.Select((cells, r) => r != row
                    ? cells
                    : (IReadOnlyList<string>)[.. cells.Select((cell, c) => c == column ? text : cell)]),
            ],
        };

    /// <summary>An empty row before the one at the index; at the end for the row count.</summary>
    public static DiagramTableModel InsertRow(DiagramTableModel table, int index)
    {
        List<IReadOnlyList<string>> rows = [.. table.Rows];
        rows.Insert(index, [.. Enumerable.Repeat(string.Empty, table.ColumnCount)]);

        return table with { Rows = rows, RowHeights = Inserted(table.RowHeights, index, 0) };
    }

    /// <summary>An empty column before the one at the index; at the end for the column count.</summary>
    public static DiagramTableModel InsertColumn(DiagramTableModel table, int index)
    {
        if (table.ColumnCount >= MaxColumns)
        {
            return table;
        }

        return table with
        {
            Rows =
            [
                .. table.Rows.Select(row =>
                {
                    List<string> cells = [.. row];
                    cells.Insert(index, string.Empty);

                    return (IReadOnlyList<string>)cells;
                }),
            ],
            ColumnWidths = Inserted(table.ColumnWidths, index, DefaultColumnWidth),
        };
    }

    /// <summary>Without the row at the index; the last row stays.</summary>
    public static DiagramTableModel DeleteRow(DiagramTableModel table, int index)
    {
        if (table.RowCount <= 1)
        {
            return table;
        }

        List<IReadOnlyList<string>> rows = [.. table.Rows];
        rows.RemoveAt(index);

        return table with { Rows = rows, RowHeights = Removed(table.RowHeights, index) };
    }

    /// <summary>Without the column at the index; the last column stays.</summary>
    public static DiagramTableModel DeleteColumn(DiagramTableModel table, int index)
    {
        if (table.ColumnCount <= 1)
        {
            return table;
        }

        return table with
        {
            Rows =
            [
                .. table.Rows.Select(row =>
                {
                    List<string> cells = [.. row];
                    cells.RemoveAt(index);

                    return (IReadOnlyList<string>)cells;
                }),
            ],
            ColumnWidths = Removed(table.ColumnWidths, index),
        };
    }

    private static DiagramTableModel TableOf(DiagramShapeModel shape) => Normalized(shape.Table ?? Default);

    // How much larger the shape is than its table at its own size
    private static (float X, float Y) ScaleOf(DiagramShapeModel shape)
    {
        Size natural = NaturalSize(TableOf(shape), shape.Style);

        return (
            natural.Width > 0 ? shape.Bounds.Width / (float)natural.Width : 1,
            natural.Height > 0 ? shape.Bounds.Height / (float)natural.Height : 1);
    }

    private static IEnumerable<DiagramShapeModel> ShapesOf(DiagramShapeModel shape)
    {
        DiagramTableModel table = TableOf(shape);
        (float scaleX, float scaleY) = ScaleOf(shape);
        (IReadOnlyList<float> xs, IReadOnlyList<float> ys) = GridOf(shape);
        DiagramStyleModel style = shape.Style;

        // Smaller to fit a smaller box; a larger one has larger cells, not larger text
        int fontSize = Math.Max(4, (int)Math.Floor(style.FontSize * Math.Min(1, Math.Min(scaleX, scaleY))));
        Color header = HeaderFill(style);

        yield return shape with
        {
            Kind = DiagramShapeKind.Rectangle,
            Text = string.Empty,
            TextSpans = null,
            Table = null,
            CornerRadius = 0,
            BottomCornerRadius = null,
        };

        for (int row = 0; row < table.RowCount; row++)
        {
            bool isHeader = table.HasHeader && row == 0;

            for (int column = 0; column < table.ColumnCount; column++)
            {
                string text = table.Rows[row][column];

                yield return new DiagramShapeModel(
                    -((shape.Id * IdsPerTable) + (row * table.ColumnCount) + column + 1),
                    DiagramShapeKind.Rectangle,
                    Rectangle.FromLTRB(
                        (int)Math.Round(xs[column]),
                        (int)Math.Round(ys[row]),
                        (int)Math.Round(xs[column + 1]),
                        (int)Math.Round(ys[row + 1])),
                    text,
                    style with { Fill = isHeader ? header : Color.Empty, FontSize = fontSize },
                    CornerRadius: 0,
                    TextSpans: isHeader && text.Length > 0 ? [new DiagramTextSpanModel(0, text.Length, DiagramTextFormat.Bold)] : null);
            }
        }
    }

    private static List<float> Edges(int start, int length, IReadOnlyList<float> sizes)
    {
        float total = sizes.Sum();
        float scale = total > 0 ? length / total : 1;
        List<float> edges = [start];
        float at = start;

        foreach (float size in sizes)
        {
            at += size * scale;
            edges.Add(at);
        }

        // The last edge exactly at the box's, whatever the rounding
        edges[^1] = start + length;

        return edges;
    }

    private static int IndexIn(IReadOnlyList<float> edges, float value)
    {
        if (value < edges[0] || value > edges[^1])
        {
            return -1;
        }

        for (int i = 0; i < edges.Count - 1; i++)
        {
            if (value <= edges[i + 1])
            {
                return i;
            }
        }

        return edges.Count - 2;
    }

    private static float WidestLine(string cell, int fontSize) =>
        cell.Split('\n').Max(line => DiagramTextLayout.WidthOf(line, fontSize));

    private static int Mix(int from, int to) => (int)Math.Round(from + ((to - from) * HeaderShade));

    private static IReadOnlyList<int>? Inserted(IReadOnlyList<int>? sizes, int index, int size)
    {
        if (sizes is null)
        {
            return null;
        }

        List<int> changed = [.. sizes];
        changed.Insert(Math.Clamp(index, 0, changed.Count), size);

        return changed;
    }

    private static IReadOnlyList<int>? Removed(IReadOnlyList<int>? sizes, int index)
    {
        if (sizes is null || index >= sizes.Count)
        {
            return sizes;
        }

        List<int> changed = [.. sizes];
        changed.RemoveAt(index);

        return changed;
    }

    // | a | b |, then | --- | :--: |, then rows: the first row the header; <br> a new line, \| a bar
    private static List<List<string>>? FromMarkdown(string text)
    {
        string[] lines = [.. text.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)];

        if (lines.Length < 2 || !lines.All(line => line.StartsWith('|')) || !MarkdownRuleRegex().IsMatch(lines[1]))
        {
            return null;
        }

        return [.. lines.Where((_, index) => index != 1).Select(MarkdownCells)];
    }

    private static List<string> MarkdownCells(string line)
    {
        List<string> cells = [];
        var cell = new StringBuilder();

        // Past the bar that starts the line
        for (int i = 1; i < line.Length; i++)
        {
            if (line[i] == '\\' && i + 1 < line.Length && line[i + 1] == '|')
            {
                cell.Append('|');
                i++;
            }
            else if (line[i] == '|')
            {
                cells.Add(MarkdownText(cell.ToString()));
                cell.Clear();
            }
            else
            {
                cell.Append(line[i]);
            }
        }

        // A line without the bar at its end has its last cell still open
        if (cell.ToString().Trim().Length > 0)
        {
            cells.Add(MarkdownText(cell.ToString()));
        }

        return cells;
    }

    private static string MarkdownText(string cell) => BreakRegex().Replace(cell.Trim(), "\n");

    // As a spreadsheet copies: tabs between cells, a line per row, "" for a quote inside a quoted cell
    private static List<List<string>>? FromTabs(string text)
    {
        if (!text.Contains('\t'))
        {
            return null;
        }

        List<List<string>> rows = [];
        List<string> row = [];
        var cell = new StringBuilder();
        int i = 0;

        while (i <= text.Length)
        {
            if (i < text.Length && cell.Length == 0 && text[i] == '"' && QuotedEnd(text, i) is int end)
            {
                cell.Append(text[(i + 1)..end].Replace("\"\"", "\"", StringComparison.Ordinal));
                i = end + 1;

                continue;
            }

            if (i == text.Length || text[i] == '\n')
            {
                row.Add(cell.ToString());
                rows.Add(row);
                row = [];
                cell.Clear();
            }
            else if (text[i] == '\t')
            {
                row.Add(cell.ToString());
                cell.Clear();
            }
            else
            {
                cell.Append(text[i]);
            }

            i++;
        }

        return rows;
    }

    // Where a cell's quotes close, if they're its whole text: a quote then a tab, a line or the end
    private static int? QuotedEnd(string text, int start)
    {
        for (int i = start + 1; i < text.Length; i++)
        {
            if (text[i] != '"')
            {
                continue;
            }

            if (i + 1 < text.Length && text[i + 1] == '"')
            {
                i++;

                continue;
            }

            return i + 1 == text.Length || text[i + 1] is '\t' or '\n' ? i : null;
        }

        return null;
    }

    [GeneratedRegex(@"^\|?\s*:?-{3,}:?\s*(\|\s*:?-{3,}:?\s*)*\|?$")]
    private static partial Regex MarkdownRuleRegex();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex BreakRegex();
}
