namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>A column header clicked: sorted by it, or the other way when it's already sorted by it.</summary>
public sealed record FileSortRequestModel(int Pane, FileSortColumn Column);
