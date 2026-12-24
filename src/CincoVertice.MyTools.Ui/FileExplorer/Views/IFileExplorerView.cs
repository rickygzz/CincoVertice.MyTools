using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Views;

/// <summary>
///     The file explorer window: one or two panes side by side (0 the left, 1 the right), each with its tabs, and a
///     preview. Toolbar commands (Back, Up, Refresh...) act on the pane in use, the one last clicked.
/// </summary>
public interface IFileExplorerView
{
    /// <summary>Raised for a folder typed in a pane's address box, or chosen among the favorites and drives.</summary>
    event EventHandler<FileAddressModel>? NavigateRequested;

    /// <summary>Raised for Enter or a double-click: a folder is gone into, files open with their programs.</summary>
    event EventHandler<FilePathsModel>? OpenRequested;

    event EventHandler? BackRequested;

    event EventHandler? ForwardRequested;

    event EventHandler? UpRequested;

    event EventHandler? RefreshRequested;

    /// <summary>Raised when a pane is clicked or gets the keys, making it the one in use.</summary>
    event EventHandler<int>? PaneActivated;

    event EventHandler<FilePathsModel>? SelectionChanged;

    event EventHandler<FileSortRequestModel>? SortRequested;

    /// <summary>
    ///     Raised when a name edited in a list is accepted; the list shows the old one until it's read again.
    /// </summary>
    event EventHandler<FileRenameModel>? RenameRequested;

    event EventHandler<FileDeleteModel>? DeleteRequested;

    event EventHandler<FilePathsModel>? CopyRequested;

    event EventHandler<FilePathsModel>? CutRequested;

    /// <summary>Raised to copy the paths themselves, as text, quoted.</summary>
    event EventHandler<FilePathsModel>? CopyPathRequested;

    event EventHandler<int>? PasteRequested;

    event EventHandler<int>? NewFolderRequested;

    event EventHandler<FileDropModel>? FilesDropped;

    /// <summary>Raised to copy files to the folder the other pane shows.</summary>
    event EventHandler<FilePathsModel>? CopyToOtherPaneRequested;

    event EventHandler<FilePathsModel>? MoveToOtherPaneRequested;

    /// <summary>Raised to show the pane's folder in Windows Explorer, the files given selected.</summary>
    event EventHandler<FilePathsModel>? ShowInExplorerRequested;

    /// <summary>Raised to open files or folders in Visual Studio Code; none for the pane's folder.</summary>
    event EventHandler<FilePathsModel>? OpenInCodeRequested;

    /// <summary>
    ///     Raised to compare files or folders in WinMerge: two or three; one with the left side chosen before, or alone.
    /// </summary>
    event EventHandler<FilePathsModel>? WinMergeCompareRequested;

    /// <summary>Raised to keep a file or folder as WinMerge's left side, for a compare with another.</summary>
    event EventHandler<FilePathsModel>? WinMergeLeftChosen;

    /// <summary>Raised to open a folder in PowerShell or Git Bash.</summary>
    event EventHandler<FileTerminalRequestModel>? TerminalRequested;

    /// <summary>Raised for a new tab in a pane, at the drive's root.</summary>
    event EventHandler<int>? NewTabRequested;

    /// <summary>Raised when the user shows another tab; the view has already marked it.</summary>
    event EventHandler<FileTabModel>? TabChosen;

    event EventHandler<FileTabModel>? TabCloseRequested;

    /// <summary>Raised for another tab beside one, at the same folder and sorted as it.</summary>
    event EventHandler<FileTabModel>? TabDuplicateRequested;

    /// <summary>Raised when the user dragged a tab to another place; the view has already moved it.</summary>
    event EventHandler<FileTabMoveModel>? TabMoved;

    /// <summary>Raised to empty the list of folders shown lately.</summary>
    event EventHandler? RecentCleared;

    /// <summary>Raised to zoom the lists and the tree in, out or back to 100%.</summary>
    event EventHandler<NoteZoomStep>? ZoomRequested;

    event EventHandler? TwoPanesToggled;

    event EventHandler? PreviewToggled;

    event EventHandler? HiddenToggled;

    /// <summary>Raised to show or hide the folder tree.</summary>
    event EventHandler? TreeToggled;

    event EventHandler? ThemeToggled;

    /// <summary>Raised to show Windows' icons or the icon theme's.</summary>
    event EventHandler<FileIconStyle>? IconStyleChosen;

    event EventHandler<string>? FavoriteAdded;

    event EventHandler<string>? FavoriteRemoved;

    /// <summary>Raised when a folder of the tree opens, for its subfolders (<see cref="ShowSubfolders" />).</summary>
    event EventHandler<string>? SubfoldersRequested;

    /// <summary>Raised however the window closes, with its size.</summary>
    event EventHandler<FileExplorerClosingModel>? WindowClosing;

    /// <summary>Whether Windows is in dark mode, for a window that hasn't chosen.</summary>
    bool IsDark { get; }

    void ShowWindow(FileExplorerWindowModel window);

    void ShowTheme(bool isDark);

    void ShowLayout(FileLayoutModel layout);

    /// <summary>A pane's tabs, by the folder each shows, which names it.</summary>
    void ShowTabs(int pane, IReadOnlyList<string> folders, int shown);

    void ShowFolder(int pane, FileFolderModel folder);

    void ShowActivePane(int pane);

    void ShowNavigation(FileNavigationModel navigation);

    void ShowStatus(string status);

    /// <summary>Shows a file in the preview; null for nothing selected.</summary>
    void ShowPreview(FilePreviewModel? preview);

    void ShowFavorites(IReadOnlyList<string> folders);

    void ShowRoots(IReadOnlyList<string> roots);

    /// <summary>The folders shown lately, the last first, for the Recent menu.</summary>
    void ShowRecent(IReadOnlyList<string> folders);

    /// <summary>The lists' and the tree's zoom, in percent: their text, icons and columns.</summary>
    void ShowZoom(int percent);

    /// <summary>The icons of the lists and the tree: the theme's by name; Windows' for null.</summary>
    void ShowIcons(FileIconTheme? theme);

    /// <summary>Whether Visual Studio Code is installed, for its Open in Code commands.</summary>
    void ShowCodeAvailable(bool isAvailable);

    /// <summary>Whether WinMerge is installed, and the left side chosen for its compare; null for none.</summary>
    void ShowWinMerge(bool isAvailable, string? left);

    /// <summary>Whether Git Bash is installed, for its Open in Git Bash commands.</summary>
    void ShowGitBashAvailable(bool isAvailable);

    /// <summary>The folders in a folder of the tree, sorted by name.</summary>
    void ShowSubfolders(string folder, IReadOnlyList<string> subfolders);

    /// <summary>Starts editing an entry's name in its list, as F2 does.</summary>
    void StartRename(int pane, string path);

    void ShowError(string message);
}
