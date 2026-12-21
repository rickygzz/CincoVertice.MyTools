namespace CincoVertice.MyTools.Ui.FileExplorer.Presenters;

/// <summary>A pane: its tabs, the one shown, and the watching of that tab's folder.</summary>
internal sealed class FileExplorerPane
{
    public FileExplorerPane(IEnumerable<FileExplorerTab> tabs, int shown)
    {
        Tabs = [.. tabs];
        Shown = Math.Clamp(shown, 0, Tabs.Count - 1);
    }

    public List<FileExplorerTab> Tabs { get; }

    public int Shown { get; set; }

    public FileExplorerTab Tab => Tabs[Shown];

    public IDisposable? Watching { get; set; }

    public string? WatchedFolder { get; set; }

    public void StopWatching()
    {
        Watching?.Dispose();
        Watching = null;
        WatchedFolder = null;
    }
}
