using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.FileExplorer.Views;

namespace CincoVertice.MyTools.Ui.FileExplorer.Presenters;

/// <summary>
///     What takes the space in a folder: it's measured once, all of it, in the background, then going into its folders
///     and back up reads nothing more. Refresh measures again and stays in the folder shown.
/// </summary>
public sealed class FolderSizePresenter : IDisposable
{
    private readonly IFolderSizeView _view;
    private readonly IFolderSizeReader _reader;
    private readonly string _root;

    private FolderSizeNodeModel? _shown;
    private CancellationTokenSource? _measuring;
    private bool _isStopped;
    private bool _showsLargest;
    private bool _isDisposed;

    /// <param name="folder">The folder to measure.</param>
    public FolderSizePresenter(IFolderSizeView view, IFolderSizeReader reader, string folder)
    {
        _view = view;
        _reader = reader;
        _root = folder;

        _view.RowOpened += View_RowOpened;
        _view.RowShown += View_RowShown;
        _view.UpRequested += View_UpRequested;
        _view.RefreshRequested += View_RefreshRequested;
        _view.StopRequested += View_StopRequested;
        _view.LargestFilesToggled += View_LargestFilesToggled;
    }

    /// <summary>Raised with the path of a file or folder to show in the file explorer.</summary>
    public event EventHandler<string>? ShowRequested;

    /// <summary>The measuring started last; for tests.</summary>
    public Task Measuring { get; private set; } = Task.CompletedTask;

    public void Start()
    {
        _view.ShowFolder(_root, canGoUp: false);
        Measuring = MeasureAsync();
    }

    public void Dispose()
    {
        _isDisposed = true;
        _measuring?.Cancel();
    }

    private async Task MeasureAsync()
    {
        using var measuring = new CancellationTokenSource();
        string shown = _shown?.Path ?? _root;

        _measuring = measuring;
        _view.ShowMeasuring(true);
        _view.ShowStatus("Measuring…");

        // A report can come after the end, posted before it
        var progress = new Progress<FolderSizeProgressModel>(done =>
        {
            if (_measuring == measuring && !_isDisposed)
            {
                _view.ShowStatus($"Measuring… {FileSizeText.Of(done.Size)} in {Count(done.Files, "file")} so far");
            }
        });

        FolderSizeNodeModel? root = null;
        string? error = null;

        try
        {
            root = await Task.Run(() => _reader.Read(_root, progress, measuring.Token));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            error = exception.Message;
        }

        _measuring = null;

        if (_isDisposed)
        {
            return;
        }

        _view.ShowMeasuring(false);

        if (root is null)
        {
            _view.ShowStatus(error!);

            return;
        }

        _isStopped = measuring.IsCancellationRequested;
        _shown = root.All().FirstOrDefault(node => FileAddress.AreSame(node.Path, shown)) ?? root;
        Show(null);
    }

    private void Show(string? selected)
    {
        if (_shown is not FolderSizeNodeModel folder)
        {
            return;
        }

        _view.ShowFolder(folder.Path, canGoUp: folder.Parent is not null);
        _view.ShowLargestFiles(_showsLargest);
        _view.ShowRows(_showsLargest ? FolderSizeRows.LargestFilesOf(folder) : FolderSizeRows.Of(folder), selected);
        _view.ShowStatus(StatusOf(folder, _isStopped));
    }

    /// <summary>What a folder takes, and what isn't counted.</summary>
    public static string StatusOf(FolderSizeNodeModel folder, bool isStopped)
    {
        string status = $"{FileSizeText.Of(folder.TotalSize)} in {Count(folder.TotalFiles, "file")} "
            + $"and {Count(folder.TotalFolders, "folder")}";

        if (isStopped)
        {
            status += ". Stopped before the end: there may be more";
        }

        if (folder.TotalUnread > 0)
        {
            status += $". Windows didn't let {Count(folder.TotalUnread, "folder")} be read";
        }

        if (folder.TotalOnlineOnly > 0)
        {
            status += $". {Count(folder.TotalOnlineOnly, "file")} only online, counted as taking nothing";
        }

        return status;
    }

    private static string Count(long count, string name) => count == 1 ? $"1 {name}" : $"{count:N0} {name}s";

    private void View_RowOpened(object? sender, FolderSizeRowModel e)
    {
        if (!e.IsFolder)
        {
            View_RowShown(sender, e);

            return;
        }

        if (_measuring is null
            && _shown?.Folders.FirstOrDefault(folder => folder.Name == e.Name) is FolderSizeNodeModel folder)
        {
            _shown = folder;
            Show(null);
        }
    }

    private void View_RowShown(object? sender, FolderSizeRowModel e)
    {
        if (e.Path.Length > 0)
        {
            ShowRequested?.Invoke(this, e.Path);
        }
    }

    private void View_UpRequested(object? sender, EventArgs e)
    {
        if (_measuring is null && _shown is { Parent: FolderSizeNodeModel parent } left)
        {
            _shown = parent;
            Show(left.Path);
        }
    }

    private void View_RefreshRequested(object? sender, EventArgs e)
    {
        if (_measuring is null)
        {
            Measuring = MeasureAsync();
        }
    }

    private void View_StopRequested(object? sender, EventArgs e) => _measuring?.Cancel();

    private void View_LargestFilesToggled(object? sender, bool e)
    {
        _showsLargest = e;

        if (_measuring is null)
        {
            Show(null);
        }
    }
}
