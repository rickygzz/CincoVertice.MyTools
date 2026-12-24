namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>
///     A pane's tabs, as the folders they show, and the one shown. <paramref name="Sorts" /> is how each tab is sorted,
///     in the tabs' order; a tab without one is sorted by name.
/// </summary>
public sealed record FilePaneSettingsModel(
    IReadOnlyList<string> Tabs,
    int Shown = 0,
    IReadOnlyList<FileSortModel>? Sorts = null);
