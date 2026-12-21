using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;

namespace CincoVertice.MyTools.Ui.FileExplorer.Presenters;

/// <summary>
///     A tab of a pane: where it went, what its folder holds as read last, how it's sorted and what's selected.
/// </summary>
internal sealed class FileExplorerTab
{
    public FileExplorerTab(string folder, FileSortModel? sort = null)
    {
        History = new FolderHistory(folder);
        Sort = sort ?? FileSortModel.Default;
    }

    public FolderHistory History { get; }

    public string Folder => History.Current;

    public IReadOnlyList<FileEntryModel> Entries { get; set; } = [];

    public FileSortModel Sort { get; set; }

    public IReadOnlyList<string> Selected { get; set; } = [];

    public string? Error { get; set; }

    /// <summary>Counts the readings started, so one finished after another started is dropped.</summary>
    public int Version { get; set; }
}
