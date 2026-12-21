using CincoVertice.MyTools.Ui.Win.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer.Actions;

/// <summary>Shows the file explorer, with the tabs left open last time.</summary>
public sealed class OpenFileExplorerAction : IAppAction
{
    private readonly FileExplorerWindowService _window;

    public OpenFileExplorerAction(FileExplorerWindowService window)
    {
        _window = window;
    }

    public string Name => "OpenFileExplorer";

    // F for files: Ctrl+Alt+E would be AltGr+E, which types € on many layouts
    public string? DefaultShortcut => "Ctrl+Alt+F";

    public Task ExecuteAsync()
    {
        _window.Open();

        return Task.CompletedTask;
    }
}
