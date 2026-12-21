namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>Files or folders of a pane, by their paths.</summary>
public sealed record FilePathsModel(int Pane, IReadOnlyList<string> Paths);
