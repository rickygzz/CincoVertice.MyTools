namespace CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

/// <summary>Tells when what a folder holds changes, on any thread, once for each burst of changes.</summary>
public interface IFolderWatcher
{
    /// <returns>What stops watching when disposed; nothing to stop when the folder can't be watched.</returns>
    IDisposable Watch(string folder, Action changed);
}
