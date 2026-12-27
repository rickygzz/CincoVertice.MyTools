using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Views;

/// <summary>The folder sizes window: what takes the space in a folder, the largest first.</summary>
public interface IFolderSizeView
{
    /// <summary>Raised for a row double-clicked: a folder to go into, a file to show in the file explorer.</summary>
    event EventHandler<FolderSizeRowModel>? RowOpened;

    /// <summary>Raised to show a row's file or folder in the file explorer.</summary>
    event EventHandler<FolderSizeRowModel>? RowShown;

    event EventHandler? UpRequested;

    event EventHandler? RefreshRequested;

    event EventHandler? StopRequested;

    /// <summary>Raised to list the largest files of all, or a folder's contents again.</summary>
    event EventHandler<bool>? LargestFilesToggled;

    void ShowFolder(string path, bool canGoUp);

    /// <param name="selected">The path of the row to select; the first one when null.</param>
    void ShowRows(IReadOnlyList<FolderSizeRowModel> rows, string? selected);

    void ShowLargestFiles(bool isOn);

    void ShowMeasuring(bool isMeasuring);

    void ShowStatus(string text);
}
