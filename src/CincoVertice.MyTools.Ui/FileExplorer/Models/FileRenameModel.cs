namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>A file or folder of a pane renamed in its list.</summary>
public sealed record FileRenameModel(int Pane, string Path, string NewName);
