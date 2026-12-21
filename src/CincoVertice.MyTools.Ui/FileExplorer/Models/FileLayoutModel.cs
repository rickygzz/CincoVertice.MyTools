namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>Which parts of the window show: the second pane, the preview, hidden files.</summary>
public sealed record FileLayoutModel(bool IsTwoPanes, bool IsPreviewShown, bool ShowsHidden);
