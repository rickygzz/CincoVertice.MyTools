namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>
///     What a table shape holds (<see cref="DiagramShapeKind.Table"/>): rows of cells, each row as long as the others
///     (<see cref="Services.DiagramTable.Normalized"/>). Two tables with the same cells and sizes are equal, though
///     their lists aren't the same objects.
/// </summary>
/// <param name="Rows">The cells, row by row; a cell's text can have several lines, \n between them.</param>
/// <param name="HasHeader">True when the first row is drawn as a header: bold, on the shape's title fill.</param>
/// <param name="ColumnWidths">
///     Each column's width, in pixels before the shape is scaled; null for widths from the text, until a border
///     is dragged.
/// </param>
/// <param name="RowHeights">
///     Each row's least height, in pixels before the shape is scaled; a row is always as high as its text needs.
///     Null for heights from the text alone.
/// </param>
public sealed record DiagramTableModel(
    IReadOnlyList<IReadOnlyList<string>> Rows,
    bool HasHeader = true,
    IReadOnlyList<int>? ColumnWidths = null,
    IReadOnlyList<int>? RowHeights = null)
{
    public int RowCount => Rows.Count;

    public int ColumnCount => Rows.Count == 0 ? 0 : Rows[0].Count;

    public bool Equals(DiagramTableModel? other) =>
        other is not null
        && HasHeader == other.HasHeader
        && Rows.Count == other.Rows.Count
        && Rows.Zip(other.Rows).All(pair => pair.First.SequenceEqual(pair.Second))
        && SameSizes(ColumnWidths, other.ColumnWidths)
        && SameSizes(RowHeights, other.RowHeights);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(HasHeader);

        foreach (IReadOnlyList<string> row in Rows)
        {
            foreach (string cell in row)
            {
                hash.Add(cell);
            }
        }

        return hash.ToHashCode();
    }

    private static bool SameSizes(IReadOnlyList<int>? first, IReadOnlyList<int>? second) =>
        first is null ? second is null : second is not null && first.SequenceEqual(second);
}
