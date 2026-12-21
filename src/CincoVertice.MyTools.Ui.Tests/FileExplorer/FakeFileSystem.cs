using System.Text;
using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

/// <summary>A disk in memory: folders and their entries, files and their bytes.</summary>
internal sealed class FakeFileSystem : IFileSystem
{
    public static readonly DateTime Modified = new(2026, 6, 12, 8, 15, 0);

    private readonly Dictionary<string, List<FileEntryModel>> _folders = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);

    public FakeFileSystem(string root)
    {
        Root = root;
        _folders[root] = [];
    }

    public string Root { get; }

    /// <summary>Folders that throw when listed, with the message.</summary>
    public Dictionary<string, string> Denied { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string AddFolder(string path, bool isHidden = false)
    {
        if (!_folders.ContainsKey(path))
        {
            _folders[path] = [];
            AddEntry(new FileEntryModel(Path.GetFileName(path), path, IsFolder: true, null, Modified, isHidden));
        }

        return path;
    }

    public string AddFile(string path, string text, bool isHidden = false) =>
        AddFile(path, Encoding.UTF8.GetBytes(text), isHidden);

    public string AddFile(string path, byte[] content, bool isHidden = false)
    {
        _files[path] = content;
        AddEntry(new FileEntryModel(Path.GetFileName(path), path, IsFolder: false, content.Length, Modified, isHidden));

        return path;
    }

    /// <summary>Deletes a folder and what it holds, as another program would.</summary>
    public void DeleteFolder(string path)
    {
        foreach (string folder in _folders.Keys
                     .Where(key => key.StartsWith(path, StringComparison.OrdinalIgnoreCase))
                     .ToList())
        {
            _folders.Remove(folder);
        }

        if (Path.GetDirectoryName(path) is string parent
            && _folders.TryGetValue(parent, out List<FileEntryModel>? entries))
        {
            entries.RemoveAll(entry => string.Equals(entry.Path, path, StringComparison.OrdinalIgnoreCase));
        }
    }

    public IReadOnlyList<FileEntryModel> List(string folder, bool includeHidden)
    {
        if (Denied.TryGetValue(folder, out string? message))
        {
            throw new UnauthorizedAccessException(message);
        }

        if (!_folders.TryGetValue(folder, out List<FileEntryModel>? entries))
        {
            throw new DirectoryNotFoundException($"{folder} isn't there.");
        }

        return [.. entries.Where(entry => includeHidden || !entry.IsHidden)];
    }

    public bool FolderExists(string path) => _folders.ContainsKey(path);

    public bool FileExists(string path) => _files.ContainsKey(path);

    public IReadOnlyList<string> Roots() => [Root];

    public string Rename(string path, string newName)
    {
        string parent = Path.GetDirectoryName(path)!;
        string target = Path.Combine(parent, newName);
        List<FileEntryModel> entries = _folders[parent];

        if (entries.Any(entry => string.Equals(entry.Name, newName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new IOException($"There's already something named {newName} here.");
        }

        int index = entries.FindIndex(entry => string.Equals(entry.Path, path, StringComparison.OrdinalIgnoreCase));
        entries[index] = entries[index] with { Name = newName, Path = target };

        if (_folders.Remove(path, out List<FileEntryModel>? inner))
        {
            _folders[target] = inner;
        }

        if (_files.Remove(path, out byte[]? content))
        {
            _files[target] = content;
        }

        return target;
    }

    public string CreateFolder(string parent, string name) => AddFolder(Path.Combine(parent, name));

    public byte[] ReadStart(string path, int maxBytes)
    {
        byte[] content = _files[path];

        return content.Length <= maxBytes ? content : content[..maxBytes];
    }

    public long LengthOf(string path) => _files[path].Length;

    private void AddEntry(FileEntryModel entry)
    {
        string parent = Path.GetDirectoryName(entry.Path)!;

        if (!_folders.ContainsKey(parent))
        {
            AddFolder(parent);
        }

        _folders[parent].Add(entry);
    }
}
