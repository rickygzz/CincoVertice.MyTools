namespace CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

/// <summary>
///     Copying, moving and deleting as Windows does them: with its progress, its questions when a name is taken, and
///     the Recycle Bin. Each returns false when the user cancelled or it failed (Windows has said why).
/// </summary>
public interface IFileOperations
{
    /// <summary>Copies into a folder; a file copied into its own folder gets a new name, as "a - Copy.txt".</summary>
    bool Copy(IReadOnlyList<string> paths, string folder);

    bool Move(IReadOnlyList<string> paths, string folder);

    /// <param name="permanently">Gone for good, which Windows asks about, rather than to the Recycle Bin.</param>
    bool Delete(IReadOnlyList<string> paths, bool permanently);
}
