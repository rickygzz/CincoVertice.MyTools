using System.Collections.Concurrent;
using System.IO.Enumeration;
using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     Measures a folder from what Windows gives with each name, opening no file, several folders at a time. Links to
///     other folders aren't followed: what they lead to is counted where it is, or is somewhere else. Hidden files
///     count: they take space too.
/// </summary>
public sealed class DiskFolderSizeReader : IFolderSizeReader
{
    // Windows', which .NET has no name for: a cloud file whose content isn't on this disk
    private const FileAttributes RecallOnDataAccess = (FileAttributes)0x400000;

    // Past any real folder: a drive mounted inside itself would never end
    private const int MaxDepth = 256;

    private static readonly TimeSpan _progressEvery = TimeSpan.FromMilliseconds(200);

    private static readonly EnumerationOptions _everything = new()
    {
        IgnoreInaccessible = false,
        RecurseSubdirectories = false,
        ReturnSpecialDirectories = false,
        AttributesToSkip = 0,
    };

    private readonly record struct Entry(string Name, bool IsFolder, bool IsLinkMaybe, bool IsOnlineOnly, long Size);

    private readonly record struct Waiting(FolderSizeNodeModel Node, string Path, int Depth);

    public FolderSizeNodeModel Read(
        string folder, IProgress<FolderSizeProgressModel>? progress, CancellationToken cancellation)
    {
        var root = new FolderSizeNodeModel(folder, null);
        var waiting = new ConcurrentStack<Waiting>();
        long files = 0;
        long size = 0;

        // The folders found and not read yet: at none, it's done
        int left = 0;

        void ReadOne(Waiting next)
        {
            (long readFiles, long readSize) = ReadInto(next, found =>
            {
                Interlocked.Increment(ref left);
                waiting.Push(found);
            });

            Interlocked.Add(ref files, readFiles);
            Interlocked.Add(ref size, readSize);
        }

        void Work()
        {
            var wait = new SpinWait();

            while (!cancellation.IsCancellationRequested && Volatile.Read(ref left) > 0)
            {
                if (!waiting.TryPop(out Waiting next))
                {
                    wait.SpinOnce();
                    continue;
                }

                try
                {
                    ReadOne(next);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    next.Node.IsUnread = true;
                }
                finally
                {
                    Interlocked.Decrement(ref left);
                }
            }
        }

        if (!Directory.Exists(folder))
        {
            throw new DirectoryNotFoundException($"{folder} isn't there.");
        }

        ReadOne(new Waiting(root, folder, 0));

        using (new Timer(
                   _ => progress?.Report(new FolderSizeProgressModel(Interlocked.Read(ref files), Interlocked.Read(ref size))),
                   null,
                   _progressEvery,
                   _progressEvery))
        {
            Task.WaitAll([.. Enumerable.Range(0, Math.Clamp(Environment.ProcessorCount, 2, 8)).Select(_ => Task.Run(Work, CancellationToken.None))], CancellationToken.None);
        }

        root.AddUp();

        return root;
    }

    // What was read before a failure stays
    private static (long Files, long Size) ReadInto(Waiting next, Action<Waiting> found)
    {
        List<FolderSizeFileModel> files = [];
        List<FolderSizeNodeModel> folders = [];
        FolderSizeNodeModel node = next.Node;
        long size = 0;

        try
        {
            foreach (Entry entry in new FileSystemEnumerable<Entry>(next.Path, ToEntry, _everything))
            {
                if (entry.IsFolder)
                {
                    string path = Path.Combine(next.Path, entry.Name);

                    if (next.Depth < MaxDepth && !(entry.IsLinkMaybe && IsLink(path)))
                    {
                        var folder = new FolderSizeNodeModel(entry.Name, node);
                        folders.Add(folder);
                        found(new Waiting(folder, path, next.Depth + 1));
                    }

                    continue;
                }

                node.OnlineOnly += entry.IsOnlineOnly ? 1 : 0;
                long taken = entry.IsOnlineOnly ? 0 : entry.Size;
                files.Add(new FolderSizeFileModel(entry.Name, taken));
                size += taken;
            }
        }
        finally
        {
            node.Files = [.. files];
            node.Folders = [.. folders];
        }

        return (files.Count, size);
    }

    private static Entry ToEntry(ref FileSystemEntry entry) => new(
        entry.FileName.ToString(),
        entry.IsDirectory,
        (entry.Attributes & FileAttributes.ReparsePoint) != 0,
        (entry.Attributes & (RecallOnDataAccess | FileAttributes.Offline)) != 0,
        entry.IsDirectory ? 0 : entry.Length);

    // OneDrive's folders are marked as links are, but lead nowhere else
    private static bool IsLink(string path)
    {
        try
        {
            return new DirectoryInfo(path).LinkTarget is not null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }
}
