using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     A <see cref="FileSystemWatcher" /> per folder shown. A burst of changes (a copy, a download being written) is
///     told once, and again at most every <see cref="Pause" /> while it goes on, so the list follows without
///     being read again for every file.
/// </summary>
public sealed class DiskFolderWatcher : IFolderWatcher
{
    public static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(250);

    public IDisposable Watch(string folder, Action changed)
    {
        try
        {
            return new Watching(folder, changed);
        }
        catch (Exception exception)
            when (exception is ArgumentException or IOException or PlatformNotSupportedException)
        {
            // A drive that can't be watched, as some network ones: F5 reads it again
            return new Watching();
        }
    }

    private sealed class Watching : IDisposable
    {
        private readonly FileSystemWatcher? _watcher;
        private readonly System.Threading.Timer? _timer;
        private readonly Action? _changed;
        private int _isPending;

        public Watching()
        {
        }

        public Watching(string folder, Action changed)
        {
            _changed = changed;
            _timer = new System.Threading.Timer(Timer_Tick);
            _watcher = new FileSystemWatcher(folder)
            {
                IncludeSubdirectories = false,
                InternalBufferSize = 64 * 1024,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size
                    | NotifyFilters.LastWrite | NotifyFilters.Attributes,
            };
            _watcher.Created += Watcher_Changed;
            _watcher.Deleted += Watcher_Changed;
            _watcher.Changed += Watcher_Changed;
            _watcher.Renamed += Watcher_Changed;
            _watcher.Error += Watcher_Error;
            _watcher.EnableRaisingEvents = true;
        }

        public void Dispose()
        {
            _watcher?.Dispose();
            _timer?.Dispose();
        }

        private void Watcher_Changed(object sender, FileSystemEventArgs e) => Raise();

        // Too many changes at once for its buffer: reading the folder again catches them all
        private void Watcher_Error(object sender, ErrorEventArgs e) => Raise();

        private void Raise()
        {
            if (Interlocked.Exchange(ref _isPending, 1) == 0)
            {
                try
                {
                    _timer?.Change(Pause, Timeout.InfiniteTimeSpan);
                }
                catch (ObjectDisposedException)
                {
                    // Stopped meanwhile
                }
            }
        }

        private void Timer_Tick(object? state)
        {
            Interlocked.Exchange(ref _isPending, 0);
            _changed?.Invoke();
        }
    }
}
