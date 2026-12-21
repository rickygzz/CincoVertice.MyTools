using System.IO.Enumeration;
using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     The disk through .NET: a folder is listed from what Windows gives with each name, without opening any file,
///     which is what keeps a folder of thousands quick.
/// </summary>
public sealed class DiskFileSystem : IFileSystem
{
    public IReadOnlyList<FileEntryModel> List(string folder, bool includeHidden)
    {
        if (!Directory.Exists(folder))
        {
            throw new DirectoryNotFoundException($"{folder} isn't there.");
        }

        // The folder itself not readable throws; what's in it is listed without opening it
        var options = new EnumerationOptions
        {
            IgnoreInaccessible = false,
            RecurseSubdirectories = false,
            ReturnSpecialDirectories = false,
            AttributesToSkip = includeHidden ? 0 : FileAttributes.Hidden,
        };

        var entries = new FileSystemEnumerable<FileEntryModel>(
            folder,
            (ref FileSystemEntry entry) => new FileEntryModel(
                entry.FileName.ToString(),
                entry.ToFullPath(),
                entry.IsDirectory,
                entry.IsDirectory ? null : entry.Length,
                entry.LastWriteTimeUtc.LocalDateTime,
                entry.IsHidden),
            options);

        return [.. entries];
    }

    public bool FolderExists(string path) => Directory.Exists(path);

    public bool FileExists(string path) => File.Exists(path);

    public IReadOnlyList<string> Roots() => Directory.GetLogicalDrives();

    public string Rename(string path, string newName)
    {
        string parent = Path.GetDirectoryName(path) ?? throw new IOException($"{path} can't be renamed.");
        string target = Path.Combine(parent, newName);
        bool isOtherCase = string.Equals(path, target, StringComparison.OrdinalIgnoreCase);

        if (!isOtherCase && Path.Exists(target))
        {
            throw new IOException($"There's already something named {newName} here.");
        }

        if (Directory.Exists(path))
        {
            Directory.Move(path, target);
        }
        else
        {
            File.Move(path, target);
        }

        return target;
    }

    public string CreateFolder(string parent, string name)
    {
        string path = Path.Combine(parent, name);
        Directory.CreateDirectory(path);

        return path;
    }

    public byte[] ReadStart(string path, int maxBytes)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        byte[] buffer = new byte[(int)Math.Min(maxBytes, stream.Length)];
        int read = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);

        return read == buffer.Length ? buffer : buffer[..read];
    }

    public long LengthOf(string path) => new FileInfo(path).Length;
}
