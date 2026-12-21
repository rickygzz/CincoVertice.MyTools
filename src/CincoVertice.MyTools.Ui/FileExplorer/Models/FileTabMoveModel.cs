namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>A tab of a pane dragged to another place: where it was, where it is now.</summary>
public sealed record FileTabMoveModel(int Pane, int From, int To);
