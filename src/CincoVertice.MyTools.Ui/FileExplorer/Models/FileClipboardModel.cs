namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>Files on the clipboard, and whether they were cut, so pasting moves them.</summary>
public sealed record FileClipboardModel(IReadOnlyList<string> Paths, bool IsCut);
