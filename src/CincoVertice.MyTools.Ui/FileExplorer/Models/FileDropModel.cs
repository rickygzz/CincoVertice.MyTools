namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>
///     Files dropped on a pane: into the folder dropped on, or the folder it shows (null); Ctrl copies and Shift
///     moves, as in Windows Explorer.
/// </summary>
public sealed record FileDropModel(
    int Pane,
    IReadOnlyList<string> Paths,
    string? TargetFolder,
    bool IsControlDown = false,
    bool IsShiftDown = false);
