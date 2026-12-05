using System.Windows.Forms;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using CincoVertice.MyTools.Ui.Win.Diagramming;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Diagramming;

public sealed class DiagramTableFormTests
{
    private static DiagramTableModel Table(params string[][] rows) => new([.. rows.Select(row => (IReadOnlyList<string>)row)]);

    private static string[][] RowsOf(DiagramTableModel table) => [.. table.Rows.Select(row => row.ToArray())];

    [Fact]
    public void TheGrid_ShowsTheCells_StartingAtTheCellGiven_AndATypedCellChangesTheTable()
    {
        // Arrange
        using var dialog = new DiagramTableForm(Table(["Name", "Type"], ["id", "int"]), (1, 1));
        dialog.Show();

        // Act: as typed, on two lines
        dialog.Cells[0, 1].Value = "key\r\nfield";

        // Assert
        Assert.Equal((2, 2), (dialog.Cells.RowCount, dialog.Cells.ColumnCount));
        Assert.Equal((1, 1), (dialog.Cells.CurrentCell!.RowIndex, dialog.Cells.CurrentCell.ColumnIndex));
        Assert.Equal("A", dialog.Cells.Columns[0].HeaderText);
        Assert.Equal([["Name", "Type"], ["key\nfield", "int"]], RowsOf(dialog.Table));
    }

    [Fact]
    public void TheButtons_InsertAndDeleteRowsAndColumns_AtTheCellChosen()
    {
        // Arrange: the cell at row 1, column 0 chosen
        using var dialog = new DiagramTableForm(Table(["a", "b"], ["c", "d"]), (1, 0));
        dialog.Show();

        // Act & Assert
        dialog.PressButton("RowAbove");
        Assert.Equal([["a", "b"], ["", ""], ["c", "d"]], RowsOf(dialog.Table));
        dialog.PressButton("ColumnRight");
        Assert.Equal([["a", "", "b"], ["", "", ""], ["c", "", "d"]], RowsOf(dialog.Table));
        dialog.PressButton("DeleteRow");
        dialog.PressButton("DeleteColumn");
        Assert.Equal([["a", "b"], ["c", "d"]], RowsOf(dialog.Table));
        Assert.Equal((2, 2), (dialog.Cells.RowCount, dialog.Cells.ColumnCount));
    }

    [Fact]
    public void Tab_FromTheLastCell_MakesARow_AndGoesToItsFirstCell()
    {
        // Arrange
        using var dialog = new DiagramTableForm(Table(["a", "b"], ["c", "d"]), (1, 1));
        dialog.Show();

        // Act
        bool took = dialog.Press(Keys.Tab);

        // Assert
        Assert.True(took);
        Assert.Equal(3, dialog.Table.RowCount);
        Assert.Equal((2, 0), (dialog.Cells.CurrentCell!.RowIndex, dialog.Cells.CurrentCell.ColumnIndex));
        Assert.False(dialog.Press(Keys.Tab));
    }

    [Fact]
    public void ShiftEnter_WhileTyping_WritesANewLineInTheCell()
    {
        // Arrange
        using var dialog = new DiagramTableForm(Table(["a"]));
        dialog.Show();
        dialog.Cells.BeginEdit(selectAll: false);
        var box = (TextBox)dialog.Cells.EditingControl!;
        box.Text = "one";
        box.Select(box.TextLength, 0);

        // Act
        dialog.Press(Keys.Shift | Keys.Enter);
        box.SelectedText = "two";
        dialog.Cells.EndEdit();

        // Assert
        Assert.Equal("one\ntwo", dialog.Table.Rows[0][0]);
    }

    [Fact]
    public void Header_Off_IsTheTables_AndApply_HandsItOver_WithTheWindowOpen()
    {
        // Arrange
        var applied = new List<DiagramTableModel>();
        using var dialog = new DiagramTableForm(DiagramTable.Default, apply: applied.Add);
        dialog.Show();

        // Act
        dialog.PressButton("Header");
        dialog.PressButton("Apply");

        // Assert
        Assert.False(Assert.Single(applied).HasHeader);
        Assert.True(dialog.Visible);
        Assert.Equal(DialogResult.None, dialog.DialogResult);
    }

    [Fact]
    public void CtrlEnter_IsOk_KeepingTheCellBeingTyped()
    {
        // Arrange
        using var dialog = new DiagramTableForm(Table(["a"]));
        dialog.Show();
        dialog.Cells.BeginEdit(selectAll: true);
        dialog.Cells.EditingControl!.Text = "typed";

        // Act
        dialog.Press(Keys.Control | Keys.Enter);

        // Assert
        Assert.Equal(DialogResult.OK, dialog.DialogResult);
        Assert.Equal("typed", dialog.Table.Rows[0][0]);
    }
}
