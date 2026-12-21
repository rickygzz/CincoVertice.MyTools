using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     Whether files dropped on a folder are copied or moved, as Windows Explorer decides: Ctrl copies, Shift moves;
///     without either, files move on their own drive and are copied to another.
/// </summary>
public static class FileDrops
{
    public static FileDropEffect EffectOf(
        IReadOnlyList<string> paths, string folder, bool isControlDown, bool isShiftDown)
    {
        if (isControlDown)
        {
            return FileDropEffect.Copy;
        }

        if (isShiftDown)
        {
            return FileDropEffect.Move;
        }

        string target = Path.GetPathRoot(folder) ?? string.Empty;

        return paths.Count > 0
            && paths.All(path => string.Equals(Path.GetPathRoot(path), target, StringComparison.OrdinalIgnoreCase))
                ? FileDropEffect.Move
                : FileDropEffect.Copy;
    }

    /// <summary>
    ///     Whether files can go into a folder: not into themselves or a folder inside them, and not where they
    ///     already are when moved.
    /// </summary>
    public static bool CanDrop(IReadOnlyList<string> paths, string folder, FileDropEffect effect) =>
        paths.Count > 0
        && !paths.Any(path => FileAddress.IsInside(folder, path))
        && (effect == FileDropEffect.Copy
            || !paths.All(path => FileAddress.ParentOf(path) is string parent && FileAddress.AreSame(parent, folder)));
}
