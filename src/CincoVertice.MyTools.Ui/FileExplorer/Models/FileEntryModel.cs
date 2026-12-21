namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>A file or folder in a folder listed: its size is null for a folder.</summary>
public sealed record FileEntryModel(
    string Name,
    string Path,
    bool IsFolder,
    long? Size,
    DateTime Modified,
    bool IsHidden = false)
{
    /// <summary>The extension, with its dot, in lower case; empty for a folder or a name without one.</summary>
    public string Extension => IsFolder ? string.Empty : System.IO.Path.GetExtension(Name).ToLowerInvariant();
}
