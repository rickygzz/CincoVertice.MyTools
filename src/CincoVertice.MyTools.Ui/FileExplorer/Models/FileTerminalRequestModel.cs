namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>
///     A folder to open in a command line program: the one folder of the paths, else the pane's folder (none given,
///     files, or several).
/// </summary>
public sealed record FileTerminalRequestModel(int Pane, IReadOnlyList<string> Paths, FileTerminal Terminal);
