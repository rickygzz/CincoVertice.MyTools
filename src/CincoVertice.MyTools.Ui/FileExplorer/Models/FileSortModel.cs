namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>How a folder is sorted: folders always come first, as in Windows Explorer.</summary>
public sealed record FileSortModel(FileSortColumn Column, bool IsDescending = false)
{
    public static FileSortModel Default { get; } = new(FileSortColumn.Name);
}
