namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>A file measured, in its folder's <see cref="FolderSizeNodeModel.Files" />.</summary>
public readonly record struct FolderSizeFileModel(string Name, long Size);
