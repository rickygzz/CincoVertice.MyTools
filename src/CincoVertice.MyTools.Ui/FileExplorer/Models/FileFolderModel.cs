namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>
///     What a pane shows: its folder, the entries sorted, which to select and which to scroll to (paths); the error
///     when the folder can't be read, with no entries then.
/// </summary>
public sealed record FileFolderModel(
    string Folder,
    IReadOnlyList<FileEntryModel> Entries,
    FileSortModel Sort,
    IReadOnlyList<string> Selected,
    string? Focused = null,
    string? Error = null);
