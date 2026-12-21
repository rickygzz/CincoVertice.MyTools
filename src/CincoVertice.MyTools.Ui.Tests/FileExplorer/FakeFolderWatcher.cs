using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

/// <summary>Watches nothing: a test says when a folder changed.</summary>
internal sealed class FakeFolderWatcher : IFolderWatcher
{
    private readonly List<(string Folder, Action Changed, Watching Watching)> _watched = [];

    /// <summary>The folders watched now.</summary>
    public IReadOnlyList<string> Folders =>
        [.. _watched.Where(watch => !watch.Watching.IsStopped).Select(watch => watch.Folder)];

    public IDisposable Watch(string folder, Action changed)
    {
        var watching = new Watching();
        _watched.Add((folder, changed, watching));

        return watching;
    }

    /// <summary>Tells the folder's watchers it changed, on another thread, as a real one does.</summary>
    public void Change(string folder)
    {
        foreach ((string watched, Action changed, Watching watching) in _watched.ToList())
        {
            if (!watching.IsStopped && string.Equals(watched, folder, StringComparison.OrdinalIgnoreCase))
            {
                Task.Run(changed);
            }
        }
    }

    private sealed class Watching : IDisposable
    {
        public bool IsStopped { get; private set; }

        public void Dispose() => IsStopped = true;
    }
}
