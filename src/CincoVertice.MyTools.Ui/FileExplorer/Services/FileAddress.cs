namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     A path as typed in the address box: quoted or not, with %VARIABLES%, or relative to the folder shown.
/// </summary>
public static class FileAddress
{
    /// <returns>The full path, without a separator at its end but a drive's; null when it isn't a path.</returns>
    public static string? Resolve(string text, string current)
    {
        string path = Environment.ExpandEnvironmentVariables(text.Trim().Trim('"').Trim());

        if (path.Length == 0)
        {
            return null;
        }

        // "D:" alone is the drive, not the folder last used on it
        if (path.Length == 2 && path[1] == ':' && char.IsAsciiLetter(path[0]))
        {
            path += Path.DirectorySeparatorChar;
        }

        try
        {
            string full = Path.IsPathFullyQualified(path)
                ? Path.GetFullPath(path)
                : Path.GetFullPath(Path.Combine(current, path));

            return Path.TrimEndingDirectorySeparator(full);
        }
        catch (Exception exception)
            when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <returns>The folder holding it; null for a drive or a root.</returns>
    public static string? ParentOf(string folder) => Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(folder));

    /// <summary>What a tab shows as its title: the folder's name, or the drive.</summary>
    public static string TitleOf(string folder)
    {
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));

        return name.Length > 0 ? name : folder;
    }

    public static bool AreSame(string a, string b) =>
        string.Equals(
            Path.TrimEndingDirectorySeparator(a),
            Path.TrimEndingDirectorySeparator(b),
            StringComparison.OrdinalIgnoreCase);

    /// <returns>Whether <paramref name="path" /> is <paramref name="folder" /> or inside it.</returns>
    public static bool IsInside(string path, string folder)
    {
        string inner = Path.TrimEndingDirectorySeparator(path);
        string outer = Path.TrimEndingDirectorySeparator(folder);

        return AreSame(inner, outer)
            || inner.StartsWith(outer + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || (outer.EndsWith(Path.DirectorySeparatorChar)
                && inner.StartsWith(outer, StringComparison.OrdinalIgnoreCase));
    }
}
