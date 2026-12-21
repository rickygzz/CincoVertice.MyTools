namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>A folder of a path, as the path bar shows it: its name (a drive's letter) and its full path.</summary>
public sealed record FileCrumbModel(string Title, string Path);
