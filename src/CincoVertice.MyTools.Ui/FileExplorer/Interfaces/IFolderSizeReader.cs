using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

/// <summary>Measures a folder with everything in it.</summary>
public interface IFolderSizeReader
{
    /// <summary>
    ///     Reads it all and adds it up. Canceled, it gives what it had read by then, added up too. A folder inside that
    ///     can't be read is marked and left; only the folder asked for throws.
    /// </summary>
    /// <exception cref="IOException">The folder is gone or can't be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder can't be opened.</exception>
    FolderSizeNodeModel Read(
        string folder, IProgress<FolderSizeProgressModel>? progress, CancellationToken cancellation);
}
