using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Diagramming;

public sealed class DiagramTableTests
{
    private static readonly DiagramStyleModel _style = new(
        Color.White, Color.FromArgb(64, 64, 64), 2, false, Color.Black, 14);

    private static DiagramTableModel Table(params string[][] rows) => new([.. rows.Select(row => (IReadOnlyList<string>)row)]);

    private static DiagramShapeModel ShapeOf(DiagramTableModel table, int id = 7, float scale = 1)
    {
        Size size = DiagramTable.NaturalSize(table, _style);

        return new DiagramShapeModel(
            id,
            DiagramShapeKind.Table,
            new Rectangle(100, 50, (int)(size.Width * scale), (int)(size.Height * scale)),
            string.Empty,
            _style,
            Table: table);
    }

    private static string[][] RowsOf(DiagramTableModel? table) =>
        [.. table!.Rows.Select(row => row.ToArray())];

    [Fact]
    public void FromText_CellsCopiedFromASpreadsheet_AreATable_WithLineBreaksInQuotedCells()
    {
        // Act: as Excel copies, a cell with a line break or a quote in quotes
        DiagramTableModel? table = DiagramTable.FromText(
            "Name\tNotes\r\nAnn\t\"Two\r\nlines\"\r\nBob\t\"Says \"\"hi\"\"\"\r\n");

        // Assert
        Assert.Equal(
            [["Name", "Notes"], ["Ann", "Two\nlines"], ["Bob", "Says \"hi\""]],
            RowsOf(table));
        Assert.True(table!.HasHeader);
    }

    [Fact]
    public void FromText_AMarkdownTable_IsATable_WithoutItsRuleLine()
    {
        // Act
        DiagramTableModel? table = DiagramTable.FromText(
            "| Column | Type |\n| :--- | ---: |\n| id | int |\n| path | a \\| b<br>c |");

        // Assert
        Assert.Equal([["Column", "Type"], ["id", "int"], ["path", "a | b\nc"]], RowsOf(table));
    }

    [Theory]
    [InlineData("Just a sentence")]
    [InlineData("Two lines\nof text")]
    [InlineData("| not | a table |\nno rule line")]
    [InlineData("")]
    public void FromText_OtherText_IsNoTable(string text)
    {
        Assert.Null(DiagramTable.FromText(text));
    }

    [Fact]
    public void FromText_ShortRows_AreFilledOut()
    {
        // Act
        DiagramTableModel? table = DiagramTable.FromText("a\tb\tc\nd");

        // Assert
        Assert.Equal([["a", "b", "c"], ["d", "", ""]], RowsOf(table));
    }

    [Fact]
    public void Drawn_IsTheBoxWithItsId_ThenACellPerTextWithTheHeaderBoldOnItsFill()
    {
        // Arrange
        DiagramShapeModel shape = ShapeOf(Table(["Name", "Type"], ["id", "int"]));
        var diagram = new DiagramModel([shape], []);

        // Act
        DiagramModel drawn = DiagramTable.Drawn(diagram);

        // Assert: the box first, the connectors' end, then the cells, in the box
        Assert.Equal(5, drawn.Shapes.Count);
        Assert.Equal((7, DiagramShapeKind.Rectangle, ""), (drawn.Shapes[0].Id, drawn.Shapes[0].Kind, drawn.Shapes[0].Text));
        Assert.DoesNotContain(drawn.Shapes, s => s.Kind == DiagramShapeKind.Table);
        Assert.Equal(["Name", "Type", "id", "int"], drawn.Shapes.Skip(1).Select(s => s.Text));
        Assert.All(drawn.Shapes.Skip(1), cell => Assert.True(cell.Id < 0 && shape.Bounds.Contains(cell.Bounds)));
        DiagramShapeModel header = drawn.Shapes[1];
        Assert.Equal(DiagramTable.HeaderFill(_style), header.Style.Fill);
        Assert.Equal(DiagramTextFormat.Bold, Assert.Single(header.TextSpans!).Format);
        Assert.True(drawn.Shapes[3].Style.Fill.IsEmpty);
        Assert.Null(drawn.Shapes[3].TextSpans);
    }

    [Fact]
    public void Drawn_WithoutAHeader_HasNoBoldRow()
    {
        // Arrange
        DiagramShapeModel shape = ShapeOf(Table(["Name", "Type"], ["id", "int"]) with { HasHeader = false });

        // Act
        DiagramModel drawn = DiagramTable.Drawn(new DiagramModel([shape], []));

        // Assert
        Assert.All(drawn.Shapes.Skip(1), cell => Assert.Null(cell.TextSpans));
    }

    [Fact]
    public void Drawn_InASmallerBox_HasSmallerText_AndInALargerOne_TheSameText()
    {
        // Arrange
        DiagramTableModel table = Table(["Name", "Type"], ["id", "int"]);

        // Act
        int smaller = DiagramTable.Drawn(new DiagramModel([ShapeOf(table, scale: 0.5f)], [])).Shapes[1].Style.FontSize;
        int larger = DiagramTable.Drawn(new DiagramModel([ShapeOf(table, scale: 2)], [])).Shapes[1].Style.FontSize;

        // Assert: about half, the box's size being whole pixels
        Assert.InRange(smaller, 6, 7);
        Assert.Equal(14, larger);
    }

    [Fact]
    public void Columns_AreAsWideAsTheirWidestLine_AndTheCellsTileTheBox()
    {
        // Arrange
        DiagramShapeModel shape = ShapeOf(Table(["a", "a much longer heading"], ["b", "c"]));

        // Act
        (IReadOnlyList<float> xs, IReadOnlyList<float> ys) = DiagramTable.GridOf(shape);

        // Assert
        Assert.True(xs[2] - xs[1] > 3 * (xs[1] - xs[0]));
        Assert.Equal([shape.Bounds.Left, shape.Bounds.Right], [xs[0], xs[^1]]);
        Assert.Equal([shape.Bounds.Top, shape.Bounds.Bottom], [ys[0], ys[^1]]);
        Assert.Equal((1, 1), DiagramTable.CellAt(shape, new PointF(xs[1] + 3, ys[1] + 3)));
        Assert.Null(DiagramTable.CellAt(shape, new PointF(xs[0] - 3, ys[0])));
        Assert.Equal(
            Rectangle.FromLTRB((int)xs[1], (int)Math.Round(ys[1]), (int)xs[2], (int)ys[2]),
            DiagramTable.CellBounds(shape, 1, 1));
    }

    [Fact]
    public void BorderAt_FindsTheBordersInside_NotTheOuterEdges()
    {
        // Arrange
        DiagramShapeModel shape = ShapeOf(Table(["a", "b"], ["c", "d"]));
        (IReadOnlyList<float> xs, IReadOnlyList<float> ys) = DiagramTable.GridOf(shape);

        // Act & Assert
        Assert.Equal(new DiagramTableBorderModel(true, 0), DiagramTable.BorderAt(shape, new PointF(xs[1] + 2, ys[1] + 10), 4));
        Assert.Equal(new DiagramTableBorderModel(false, 0), DiagramTable.BorderAt(shape, new PointF(xs[0] + 10, ys[1] - 2), 4));
        Assert.Null(DiagramTable.BorderAt(shape, new PointF(xs[0], ys[1] + 10), 4));
        Assert.Null(DiagramTable.BorderAt(shape, new PointF(xs[0] + 10, ys[^1]), 4));
    }

    [Fact]
    public void Resized_AColumnBorder_TakesFromTheNextColumn_KeepingTheWidth_AndNoColumnUnderItsLeast()
    {
        // Arrange
        DiagramShapeModel shape = ShapeOf(Table(["first", "second"], ["c", "d"]));
        IReadOnlyList<float> before = DiagramTable.ColumnWidthsOf(shape.Table!, 14);

        // Act
        DiagramShapeModel wider = DiagramTable.Resized(shape, new DiagramTableBorderModel(true, 0), 20);
        DiagramShapeModel squeezed = DiagramTable.Resized(shape, new DiagramTableBorderModel(true, 0), 5000);

        // Assert
        Assert.Equal([(int)Math.Round(before[0] + 20), (int)Math.Round(before[1] - 20)], wider.Table!.ColumnWidths!);
        Assert.Equal(shape.Bounds.Width, wider.Bounds.Width);
        Assert.Equal(DiagramTable.MinColumnWidth, squeezed.Table!.ColumnWidths![1]);
    }

    [Fact]
    public void Resized_ARowBorder_MakesTheRowAndTheTableHigher_ButNeverLowerThanItsText()
    {
        // Arrange
        DiagramShapeModel shape = ShapeOf(Table(["a", "b"], ["c", "d"]));

        // Act
        DiagramShapeModel higher = DiagramTable.Resized(shape, new DiagramTableBorderModel(false, 0), 30);
        DiagramShapeModel lower = DiagramTable.Resized(shape, new DiagramTableBorderModel(false, 0), -500);

        // Assert: to a pixel, rows' heights being kept in whole pixels
        Assert.InRange(higher.Bounds.Height, shape.Bounds.Height + 29, shape.Bounds.Height + 31);
        Assert.InRange(lower.Bounds.Height, shape.Bounds.Height - 1, shape.Bounds.Height + 1);
    }

    [Fact]
    public void InsertAndDelete_RowsAndColumns_KeepTheSizesInStep()
    {
        // Arrange
        DiagramTableModel table = Table(["a", "b"], ["c", "d"]) with { ColumnWidths = [60, 90] };

        // Act
        DiagramTableModel column = DiagramTable.InsertColumn(table, 1);
        DiagramTableModel row = DiagramTable.InsertRow(table, 2);
        DiagramTableModel deleted = DiagramTable.DeleteColumn(DiagramTable.DeleteRow(table, 0), 0);

        // Assert
        Assert.Equal([["a", "", "b"], ["c", "", "d"]], RowsOf(column));
        Assert.Equal([60, 80, 90], column.ColumnWidths!);
        Assert.Equal([["a", "b"], ["c", "d"], ["", ""]], RowsOf(row));
        Assert.Equal([["d"]], RowsOf(deleted));
        Assert.Equal([90], deleted.ColumnWidths!);
        Assert.Same(deleted, DiagramTable.DeleteRow(deleted, 0));
        Assert.Same(deleted, DiagramTable.DeleteColumn(deleted, 0));
    }

    [Fact]
    public void Rescaled_KeepsTheScaleTheShapeHad()
    {
        // Arrange: twice as large as its table
        DiagramTableModel table = Table(["a", "b"], ["c", "d"]);
        DiagramShapeModel shape = ShapeOf(table, scale: 2);
        DiagramTableModel more = DiagramTable.InsertRow(table, 2);

        // Act
        Rectangle bounds = DiagramTable.Rescaled(shape, more);

        // Assert
        Size natural = DiagramTable.NaturalSize(more, _style);
        Assert.Equal(shape.Bounds.Location, bounds.Location);
        Assert.InRange(bounds.Width, (natural.Width * 2) - 2, (natural.Width * 2) + 2);
        Assert.InRange(bounds.Height, (natural.Height * 2) - 2, (natural.Height * 2) + 2);
    }

    [Fact]
    public void Tables_WithTheSameCells_AreEqual()
    {
        Assert.Equal(Table(["a"], ["b"]), Table(["a"], ["b"]));
        Assert.NotEqual(Table(["a"], ["b"]), Table(["a"], ["c"]));
        Assert.NotEqual(Table(["a"]), Table(["a"]) with { ColumnWidths = [40] });
    }

    [Fact]
    public void TheFile_KeepsATable_ItsHeaderAndSizes()
    {
        // Arrange
        DiagramShapeModel shape = ShapeOf(
            Table(["Name", "Notes"], ["Ann", "Two\nlines"]) with { HasHeader = false, ColumnWidths = [50, 120] });

        // Act
        DiagramModel read = DiagramJson.Read(DiagramJson.Write(new DiagramModel([shape], [])));

        // Assert
        Assert.Equal(shape.Table, read.Shapes[0].Table);
        Assert.Equal(DiagramShapeKind.Table, read.Shapes[0].Kind);
    }

    [Fact]
    public void TheSvgFile_DrawsTheCells_AndOpensAsTheTable()
    {
        // Arrange
        DiagramShapeModel shape = ShapeOf(Table(["Name", "Type"], ["invoice_id", "int"]));
        var diagram = new DiagramModel([shape], []);

        // Act
        string svg = DiagramSvg.Write(diagram);

        // Assert: the cells' text is in the picture, and the table in what opens it again
        Assert.Contains("invoice_id", svg, StringComparison.Ordinal);
        Assert.Equal(shape.Table, DiagramSvg.Read(svg).Shapes[0].Table);
    }

    [Fact]
    public void TheFile_ATableWithoutCells_GetsTheNewTables()
    {
        // Arrange: written by hand
        const string Json = """
            {"format":"mytools-diagram","version":1,"shapes":[{"id":1,"kind":"Table","x":0,"y":0,"width":100,
            "height":50,"text":"","style":null,"groupId":null,"cornerRadius":null}],"connectors":[]}
            """;

        // Act
        DiagramModel read = DiagramJson.Read(Json);

        // Assert
        Assert.Equal(DiagramTable.Default, read.Shapes[0].Table);
    }
}
