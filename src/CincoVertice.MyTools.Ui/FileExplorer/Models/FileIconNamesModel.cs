namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>
///     A file icon theme's icons by name, for dark or light colors: folders by their name (closed and open), files by
///     their whole name or an extension (without its first dot: "ts", "d.ts"), ignoring case; and the icons of any
///     folder or file named nowhere.
/// </summary>
public sealed record FileIconNamesModel(
    IReadOnlyDictionary<string, string> Folders,
    IReadOnlyDictionary<string, string> OpenFolders,
    IReadOnlyDictionary<string, string> FileNames,
    IReadOnlyDictionary<string, string> Extensions,
    string? Folder,
    string? OpenFolder,
    string? File);
