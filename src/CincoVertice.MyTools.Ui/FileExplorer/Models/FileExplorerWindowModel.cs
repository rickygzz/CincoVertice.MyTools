namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>The file explorer window's size, in pixels, and whether it was maximized.</summary>
public sealed record FileExplorerWindowModel(int Width, int Height, bool IsMaximized = false);
