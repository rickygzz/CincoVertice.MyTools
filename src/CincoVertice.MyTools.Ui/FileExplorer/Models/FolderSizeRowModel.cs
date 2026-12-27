namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>A row of the folder sizes window: a folder or file, and its part of what's shown.</summary>
/// <param name="Path">Its path; empty for the row that adds up those not listed.</param>
/// <param name="Part">Its part of the total, from 0 to 1.</param>
/// <param name="Files">How many files are in it; null for a file.</param>
public sealed record FolderSizeRowModel(
    string Name,
    string Path,
    bool IsFolder,
    long Size,
    double Part,
    int? Files);
