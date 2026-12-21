using System.ComponentModel;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Diagramming.Services;

namespace CincoVertice.MyTools.Ui.Win.Diagramming;

/// <summary>
///     A table's cells, to change in a grid: rows and columns inserted and deleted with the buttons above it (through
///     <see cref="DiagramTable"/>, which keeps their sizes in step), the header turned on or off. Tab goes to the next
///     cell, and from the last makes a new row; Shift+Enter writes a new line in a cell; Ctrl+Enter is OK, Esc cancels.
///     Apply hands the table to the diagram, which draws it while the window stays open (Alt+A).
/// </summary>
public partial class DiagramTableForm : Form
{
    private readonly Action<DiagramTableModel>? _apply;
    private DiagramTableModel _table;

    // Set while the grid is filled from the table, so that isn't taken as the user's typing
    private bool _isFilling;

    // The header row's, made once; disposed with the window
    private Font? _headerFont;

    /// <param name="cell">The cell to start in; null for the first.</param>
    /// <param name="apply">Draws the table in the diagram, as a preview; null hides Apply.</param>
    public DiagramTableForm(
        DiagramTableModel table,
        (int Row, int Column)? cell = null,
        Action<DiagramTableModel>? apply = null)
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        new ToolbarIcons
        {
            { RowAboveButton, DiagramTableIcons.Insert(DiagramTableIcons.Side.Top) },
            { RowBelowButton, DiagramTableIcons.Insert(DiagramTableIcons.Side.Bottom) },
            { ColumnLeftButton, DiagramTableIcons.Insert(DiagramTableIcons.Side.Left) },
            { ColumnRightButton, DiagramTableIcons.Insert(DiagramTableIcons.Side.Right) },
            { DeleteRowButton, DiagramTableIcons.Delete(DiagramTableIcons.Side.Bottom) },
            { DeleteColumnButton, DiagramTableIcons.Delete(DiagramTableIcons.Side.Right) },
            { HeaderButton, DiagramTableIcons.Header },
        }.Attach(this);
        DpiFollower.Attach(this, _ => { });
        _table = DiagramTable.Normalized(table);
        _apply = apply;
        ApplyButton.Visible = apply is not null;
        HeaderButton.Checked = _table.HasHeader;
        Fill(cell ?? (0, 0));
    }

    /// <summary>The table as it is now, with \n for each new line in a cell.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DiagramTableModel Table => _table;

    /// <summary>The grid; for the tests.</summary>
    internal DataGridView Cells => Grid;

    /// <summary>A key pressed, as the window gets it; for the tests.</summary>
    internal bool Press(Keys keyData)
    {
        Message message = default;

        return ProcessCmdKey(ref message, keyData);
    }

    /// <summary>One of the toolbar's buttons or Apply clicked, by its name; for the tests.</summary>
    internal void PressButton(string button)
    {
        switch (button)
        {
            case "Apply":
                ApplyButton.PerformClick();
                break;
            default:
                Tools.Items[button + "Button"]!.PerformClick();
                break;
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Enter))
        {
            Grid.EndEdit();
            DialogResult = DialogResult.OK;

            return true;
        }

        // A new line in the cell being typed in
        if (keyData == (Keys.Shift | Keys.Enter) && Grid.EditingControl is TextBox box)
        {
            box.SelectedText = Environment.NewLine;

            return true;
        }

        // Past the last cell, a new row to go on typing in
        if (keyData == Keys.Tab
            && Grid.CurrentCell is { } current
            && current.RowIndex == _table.RowCount - 1
            && current.ColumnIndex == _table.ColumnCount - 1)
        {
            Grid.EndEdit();
            Change(DiagramTable.InsertRow(_table, _table.RowCount), (_table.RowCount, 0));

            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Column names as a spreadsheet's: A to Z, then AA, AB...</summary>
    private static string ColumnName(int index)
    {
        string name = string.Empty;

        for (int number = index + 1; number > 0; number = (number - 1) / 26)
        {
            name = (char)('A' + ((number - 1) % 26)) + name;
        }

        return name;
    }

    /// <summary>The grid made again from the table, with a cell chosen.</summary>
    private void Fill((int Row, int Column) chosen)
    {
        _isFilling = true;

        try
        {
            Grid.SuspendLayout();
            Grid.Rows.Clear();
            Grid.Columns.Clear();

            for (int column = 0; column < _table.ColumnCount; column++)
            {
                Grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    HeaderText = ColumnName(column),
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    MinimumWidth = 40,
                    Width = 140,
                    DefaultCellStyle = { WrapMode = DataGridViewTriState.True },
                });
            }

            foreach (IReadOnlyList<string> row in _table.Rows)
            {
                int index = Grid.Rows.Add([.. row.Select(cell => cell.Replace("\n", Environment.NewLine, StringComparison.Ordinal))]);
                Grid.Rows[index].HeaderCell.Value = (index + 1).ToString();
            }

            ShowHeader();
            Grid.CurrentCell = Grid[
                Math.Clamp(chosen.Column, 0, _table.ColumnCount - 1),
                Math.Clamp(chosen.Row, 0, _table.RowCount - 1)];
        }
        finally
        {
            Grid.ResumeLayout();
            _isFilling = false;
        }
    }

    // The header row in bold, as the diagram draws it
    private void ShowHeader()
    {
        if (Grid.Rows.Count > 0)
        {
            _headerFont ??= new Font(Grid.Font, FontStyle.Bold);
            Grid.Rows[0].DefaultCellStyle.Font = _table.HasHeader ? _headerFont : null;
        }
    }

    private void Change(DiagramTableModel table, (int Row, int Column) chosen)
    {
        _table = DiagramTable.Normalized(table);
        Fill(chosen);
    }

    private (int Row, int Column) Current()
    {
        Grid.EndEdit();

        return Grid.CurrentCell is { } cell ? (cell.RowIndex, cell.ColumnIndex) : (0, 0);
    }

    private void Grid_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
    {
        if (_isFilling || e.RowIndex < 0 || e.ColumnIndex < 0)
        {
            return;
        }

        string text = (Grid[e.ColumnIndex, e.RowIndex].Value as string ?? string.Empty).ReplaceLineEndings("\n");
        _table = DiagramTable.WithCell(_table, e.RowIndex, e.ColumnIndex, text);
    }

    // Typed in on several lines, Shift+Enter: Enter alone still goes to the cell below
    private void Grid_EditingControlShowing(object? sender, DataGridViewEditingControlShowingEventArgs e)
    {
        if (e.Control is TextBox box)
        {
            box.Multiline = true;
            box.AcceptsReturn = false;
        }
    }

    private void RowAboveButton_Click(object? sender, EventArgs e)
    {
        (int row, int column) = Current();
        Change(DiagramTable.InsertRow(_table, row), (row, column));
    }

    private void RowBelowButton_Click(object? sender, EventArgs e)
    {
        (int row, int column) = Current();
        Change(DiagramTable.InsertRow(_table, row + 1), (row + 1, column));
    }

    private void ColumnLeftButton_Click(object? sender, EventArgs e)
    {
        (int row, int column) = Current();
        Change(DiagramTable.InsertColumn(_table, column), (row, column));
    }

    private void ColumnRightButton_Click(object? sender, EventArgs e)
    {
        (int row, int column) = Current();
        Change(DiagramTable.InsertColumn(_table, column + 1), (row, column + 1));
    }

    private void DeleteRowButton_Click(object? sender, EventArgs e)
    {
        (int row, int column) = Current();
        Change(DiagramTable.DeleteRow(_table, row), (Math.Min(row, _table.RowCount - 2), column));
    }

    private void DeleteColumnButton_Click(object? sender, EventArgs e)
    {
        (int row, int column) = Current();
        Change(DiagramTable.DeleteColumn(_table, column), (row, Math.Min(column, _table.ColumnCount - 2)));
    }

    private void HeaderButton_CheckedChanged(object? sender, EventArgs e)
    {
        _table = _table with { HasHeader = HeaderButton.Checked };
        ShowHeader();
    }

    private void ApplyButton_Click(object? sender, EventArgs e)
    {
        Grid.EndEdit();
        _apply?.Invoke(_table);
        Grid.Focus();
    }

    // What's being typed in a cell counts, as when the user leaves it
    private void DiagramTableForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (DialogResult == DialogResult.OK)
        {
            Grid.EndEdit();
        }
    }
}
