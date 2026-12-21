using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     The icon theme shipped next to the exe (its JSON and a folder of SVG files), with the user's associations in
///     config\fileexplorericons.json, read again at each load.
/// </summary>
public sealed class JsonFileIconThemeStore : IFileIconThemeStore
{
    private readonly string _manifestPath;
    private readonly string _iconsFolder;
    private readonly string _associationsPath;

    public JsonFileIconThemeStore(string manifestPath, string iconsFolder, string associationsPath)
    {
        _manifestPath = manifestPath;
        _iconsFolder = iconsFolder;
        _associationsPath = associationsPath;
    }

    public FileIconTheme? Load()
    {
        string? manifest = TextOf(_manifestPath);

        return manifest is null ? null : FileIconThemeReader.Read(manifest, _iconsFolder, TextOf(_associationsPath));
    }

    private static string? TextOf(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
