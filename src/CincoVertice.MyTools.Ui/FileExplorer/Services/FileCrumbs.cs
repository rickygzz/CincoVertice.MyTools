using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     A path as the path bar shows it: each folder from the drive down, a button to go there, and which of them fit
///     when the path is longer than the bar (the last ones, as Windows Explorer keeps; the others go in a menu).
/// </summary>
public static class FileCrumbs
{
    /// <returns>The folders from the root down to the folder itself; none for an empty path.</returns>
    public static IReadOnlyList<FileCrumbModel> Of(string folder)
    {
        List<FileCrumbModel> crumbs = [];

        for (string? path = folder.Length == 0 ? null : folder; path is not null; path = FileAddress.ParentOf(path))
        {
            crumbs.Add(new FileCrumbModel(TitleOf(path), path));
        }

        crumbs.Reverse();

        return crumbs;
    }

    /// <summary>The first folder that fits, the folders after it all shown, the last one always.</summary>
    /// <param name="widths">Each folder's width, with its separator after it.</param>
    /// <param name="available">The width there is, less the menu's button for the folders left out.</param>
    public static int FirstShown(IReadOnlyList<int> widths, int available)
    {
        int first = widths.Count - 1;
        int used = first >= 0 ? widths[first] : 0;

        while (first > 0 && used + widths[first - 1] <= available)
        {
            first--;
            used += widths[first];
        }

        return Math.Max(first, 0);
    }

    /// <summary>A folder as its button shows it: a drive as its letter ("C:"), a folder by its name.</summary>
    public static string TitleOf(string path)
    {
        string name = FileAddress.TitleOf(path);
        string trimmed = name.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        return trimmed.Length > 0 ? trimmed : name;
    }
}
