using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     Icons by name, as VS Code's file icon themes give them: a folder's by its name, a file's by its whole name,
///     else by its extensions, the longest first ("x.test.ts": "test.ts", then "ts"), else the theme's plain folder or
///     file. Names ignore case, as in VS Code. Light colors have icons of their own for some names.
/// </summary>
public sealed class FileIconTheme
{
    private readonly IReadOnlyDictionary<string, string> _paths;
    private readonly FileIconNamesModel _dark;
    private readonly FileIconNamesModel _light;

    /// <param name="paths">Each icon's SVG file.</param>
    /// <param name="dark">The icons for dark colors, which VS Code's themes are made for.</param>
    /// <param name="light">The icons for light colors.</param>
    public FileIconTheme(
        IReadOnlyDictionary<string, string> paths, FileIconNamesModel dark, FileIconNamesModel light)
    {
        _paths = paths;
        _dark = dark;
        _light = light;
    }

    /// <summary>Every icon, by name.</summary>
    public IEnumerable<string> Icons => _paths.Keys;

    /// <returns>The icon of a folder or file of the name; null when the theme has none.</returns>
    /// <param name="isOpen">A folder shown open, as a node of the tree.</param>
    public string? IconOf(string name, bool isFolder, bool isOpen = false, bool isLight = false)
    {
        FileIconNamesModel names = isLight ? _light : _dark;

        if (isFolder)
        {
            return isOpen
                ? Found(names.OpenFolders, name) ?? names.OpenFolder
                : Found(names.Folders, name) ?? names.Folder;
        }

        if (Found(names.FileNames, name) is string named)
        {
            return named;
        }

        for (int dot = name.IndexOf('.', StringComparison.Ordinal);
             dot >= 0;
             dot = name.IndexOf('.', dot + 1))
        {
            if (Found(names.Extensions, name[(dot + 1)..]) is string extension)
            {
                return extension;
            }
        }

        return names.File;
    }

    /// <returns>The icon's SVG file; null for an icon the theme hasn't.</returns>
    public string? PathOf(string icon) => _paths.GetValueOrDefault(icon);

    private string? Found(IReadOnlyDictionary<string, string> names, string name) =>
        name.Length > 0 && names.TryGetValue(name, out string? icon) && _paths.ContainsKey(icon) ? icon : null;
}
