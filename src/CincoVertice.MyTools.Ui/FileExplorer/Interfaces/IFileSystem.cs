using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

/// <summary>
///     The disk, as the file explorer reads and changes it itself; copying, moving and deleting are Windows'.
/// </summary>
public interface IFileSystem
{
    /// <summary>The files and folders in a folder, in no order, hidden ones only when asked.</summary>
    /// <exception cref="IOException">The folder is gone or can't be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder can't be opened.</exception>
    IReadOnlyList<FileEntryModel> List(string folder, bool includeHidden);

    bool FolderExists(string path);

    bool FileExists(string path);

    /// <summary>The drives, as their root folders.</summary>
    IReadOnlyList<string> Roots();

    /// <returns>The new path.</returns>
    /// <exception cref="IOException">A file of that name is there, or the file is in use.</exception>
    string Rename(string path, string newName);

    /// <returns>The folder's path.</returns>
    string CreateFolder(string parent, string name);

    /// <summary>The start of a file, at most <paramref name="maxBytes" /> long.</summary>
    byte[] ReadStart(string path, int maxBytes);

    long LengthOf(string path);
}
