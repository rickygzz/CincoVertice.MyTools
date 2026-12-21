namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>Files to delete: to the Recycle Bin, or for good (Shift+Delete), which Windows asks about first.</summary>
public sealed record FileDeleteModel(int Pane, IReadOnlyList<string> Paths, bool IsPermanent = false);
