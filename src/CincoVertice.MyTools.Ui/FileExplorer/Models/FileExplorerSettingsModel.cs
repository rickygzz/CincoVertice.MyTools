namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>
///     What the file explorer brings back when it opens: each pane's tabs, the pane in use, whether the second pane
///     and the preview are shown, whether hidden files are; the favorites, in order; the window's size; dark or light,
///     null for Windows' mode until the user chooses; whether the folder tree is shown; the folders shown lately,
///     the last first; the lists' zoom, in percent; whose icons they show.
/// </summary>
public sealed record FileExplorerSettingsModel(
    IReadOnlyList<FilePaneSettingsModel> Panes,
    int ActivePane = 0,
    bool IsTwoPanes = false,
    bool IsPreviewShown = false,
    bool ShowsHidden = false,
    IReadOnlyList<string>? Favorites = null,
    FileExplorerWindowModel? Window = null,
    bool? IsDark = null,
    bool IsTreeShown = true,
    IReadOnlyList<string>? RecentFolders = null,
    int Zoom = 100,
    FileIconStyle Icons = FileIconStyle.Windows);
