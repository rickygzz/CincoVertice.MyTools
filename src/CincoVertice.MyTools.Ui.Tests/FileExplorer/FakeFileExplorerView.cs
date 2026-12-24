using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.FileExplorer.Views;
using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

/// <summary>The file explorer window as what it was told last, per pane, and the user's doings as methods.</summary>
internal sealed class FakeFileExplorerView : IFileExplorerView
{
    public event EventHandler<FileAddressModel>? NavigateRequested;

    public event EventHandler<FilePathsModel>? OpenRequested;

    public event EventHandler? BackRequested;

    public event EventHandler? ForwardRequested;

    public event EventHandler? UpRequested;

    public event EventHandler? RefreshRequested;

    public event EventHandler<int>? PaneActivated;

    public event EventHandler<FilePathsModel>? SelectionChanged;

    public event EventHandler<FileSortRequestModel>? SortRequested;

    public event EventHandler<FileRenameModel>? RenameRequested;

    public event EventHandler<FileDeleteModel>? DeleteRequested;

    public event EventHandler<FilePathsModel>? CopyRequested;

    public event EventHandler<FilePathsModel>? CutRequested;

    public event EventHandler<FilePathsModel>? CopyPathRequested;

    public event EventHandler<int>? PasteRequested;

    public event EventHandler<int>? NewFolderRequested;

    public event EventHandler<FileDropModel>? FilesDropped;

    public event EventHandler<FilePathsModel>? CopyToOtherPaneRequested;

    public event EventHandler<FilePathsModel>? MoveToOtherPaneRequested;

    public event EventHandler<FilePathsModel>? ShowInExplorerRequested;

    public event EventHandler<FilePathsModel>? OpenInCodeRequested;

    public event EventHandler<FilePathsModel>? WinMergeCompareRequested;

    public event EventHandler<FilePathsModel>? WinMergeLeftChosen;

    public event EventHandler<FileTerminalRequestModel>? TerminalRequested;

    public event EventHandler<int>? NewTabRequested;

    public event EventHandler<FileTabModel>? TabChosen;

    public event EventHandler<FileTabModel>? TabCloseRequested;

    public event EventHandler<FileTabModel>? TabDuplicateRequested;

    public event EventHandler<FileTabMoveModel>? TabMoved;

    public event EventHandler? RecentCleared;

    public event EventHandler<NoteZoomStep>? ZoomRequested;

    public event EventHandler? TwoPanesToggled;

    public event EventHandler? PreviewToggled;

    public event EventHandler? HiddenToggled;

    public event EventHandler? TreeToggled;

    public event EventHandler? ThemeToggled;

    public event EventHandler<FileIconStyle>? IconStyleChosen;

    public event EventHandler<string>? FavoriteAdded;

    public event EventHandler<string>? FavoriteRemoved;

    public event EventHandler<string>? SubfoldersRequested;

    public event EventHandler<FileExplorerClosingModel>? WindowClosing;

    public bool IsDark { get; set; }

    public bool? ShownDark { get; private set; }

    public FileExplorerWindowModel? Window { get; private set; }

    public FileLayoutModel? Layout { get; private set; }

    public FileFolderModel?[] Folders { get; } = new FileFolderModel?[2];

    public IReadOnlyList<string>[] TabTitles { get; } = [[], []];

    public int[] ShownTabs { get; } = new int[2];

    public int ActivePane { get; private set; }

    public FileNavigationModel? Navigation { get; private set; }

    public string Status { get; private set; } = string.Empty;

    public FilePreviewModel? Preview { get; private set; }

    public IReadOnlyList<string> Favorites { get; private set; } = [];

    public IReadOnlyList<string> Roots { get; private set; } = [];

    public Dictionary<string, IReadOnlyList<string>> Subfolders { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<string> Renaming { get; } = [];

    public List<string> Errors { get; } = [];

    /// <summary>The names the pane shows, in order.</summary>
    public IReadOnlyList<string> NamesOf(int pane) => [.. Folders[pane]?.Entries.Select(entry => entry.Name) ?? []];

    public void ShowWindow(FileExplorerWindowModel window) => Window = window;

    public void ShowTheme(bool isDark) => ShownDark = isDark;

    public void ShowLayout(FileLayoutModel layout) => Layout = layout;

    public void ShowTabs(int pane, IReadOnlyList<string> folders, int shown)
    {
        TabTitles[pane] = [.. folders.Select(FileAddress.TitleOf)];
        ShownTabs[pane] = shown;
    }

    public void ShowFolder(int pane, FileFolderModel folder) => Folders[pane] = folder;

    public void ShowActivePane(int pane) => ActivePane = pane;

    public void ShowNavigation(FileNavigationModel navigation) => Navigation = navigation;

    public void ShowStatus(string status) => Status = status;

    public void ShowPreview(FilePreviewModel? preview) => Preview = preview;

    public void ShowFavorites(IReadOnlyList<string> folders) => Favorites = [.. folders];

    public void ShowRoots(IReadOnlyList<string> roots) => Roots = roots;

    public IReadOnlyList<string> Recent { get; private set; } = [];

    public void ShowRecent(IReadOnlyList<string> folders) => Recent = [.. folders];

    public int? Zoom { get; private set; }

    public void ShowZoom(int percent) => Zoom = percent;

    public FileIconTheme? Icons { get; private set; }

    public int IconsShown { get; private set; }

    public void ShowIcons(FileIconTheme? theme)
    {
        Icons = theme;
        IconsShown++;
    }

    public bool? IsCodeAvailable { get; private set; }

    public void ShowCodeAvailable(bool isAvailable) => IsCodeAvailable = isAvailable;

    public bool IsWinMergeAvailable { get; private set; }

    public string? WinMergeLeft { get; private set; }

    public bool IsGitBashAvailable { get; private set; }

    public void ShowGitBashAvailable(bool isAvailable) => IsGitBashAvailable = isAvailable;

    public void ShowWinMerge(bool isAvailable, string? left)
    {
        IsWinMergeAvailable = isAvailable;
        WinMergeLeft = left;
    }

    public void ShowSubfolders(string folder, IReadOnlyList<string> subfolders) => Subfolders[folder] = subfolders;

    public void StartRename(int pane, string path) => Renaming.Add(path);

    public void ShowError(string message) => Errors.Add(message);

    public void Navigate(string text, int pane = 0, bool inNewTab = false) =>
        NavigateRequested?.Invoke(this, new FileAddressModel(pane, text, inNewTab));

    public void Open(int pane, params string[] paths) => OpenRequested?.Invoke(this, new FilePathsModel(pane, paths));

    public void Back() => BackRequested?.Invoke(this, EventArgs.Empty);

    public void Forward() => ForwardRequested?.Invoke(this, EventArgs.Empty);

    public void Up() => UpRequested?.Invoke(this, EventArgs.Empty);

    public void Refresh() => RefreshRequested?.Invoke(this, EventArgs.Empty);

    public void Activate(int pane) => PaneActivated?.Invoke(this, pane);

    public void Select(int pane, params string[] paths) =>
        SelectionChanged?.Invoke(this, new FilePathsModel(pane, paths));

    public void Sort(int pane, FileSortColumn column) =>
        SortRequested?.Invoke(this, new FileSortRequestModel(pane, column));

    public void Rename(int pane, string path, string newName) =>
        RenameRequested?.Invoke(this, new FileRenameModel(pane, path, newName));

    public void Delete(int pane, bool isPermanent, params string[] paths) =>
        DeleteRequested?.Invoke(this, new FileDeleteModel(pane, paths, isPermanent));

    public void Copy(int pane, params string[] paths) => CopyRequested?.Invoke(this, new FilePathsModel(pane, paths));

    public void Cut(int pane, params string[] paths) => CutRequested?.Invoke(this, new FilePathsModel(pane, paths));

    public void CopyPath(int pane, params string[] paths) =>
        CopyPathRequested?.Invoke(this, new FilePathsModel(pane, paths));

    public void Paste(int pane) => PasteRequested?.Invoke(this, pane);

    public void NewFolder(int pane) => NewFolderRequested?.Invoke(this, pane);

    public void Drop(FileDropModel drop) => FilesDropped?.Invoke(this, drop);

    public void CopyToOtherPane(int pane, params string[] paths) =>
        CopyToOtherPaneRequested?.Invoke(this, new FilePathsModel(pane, paths));

    public void MoveToOtherPane(int pane, params string[] paths) =>
        MoveToOtherPaneRequested?.Invoke(this, new FilePathsModel(pane, paths));

    public void ShowInExplorer(int pane, params string[] paths) =>
        ShowInExplorerRequested?.Invoke(this, new FilePathsModel(pane, paths));

    public void OpenInCode(int pane, params string[] paths) =>
        OpenInCodeRequested?.Invoke(this, new FilePathsModel(pane, paths));

    public void CompareInWinMerge(params string[] paths) =>
        WinMergeCompareRequested?.Invoke(this, new FilePathsModel(0, paths));

    public void ChooseWinMergeLeft(string path) => WinMergeLeftChosen?.Invoke(this, new FilePathsModel(0, [path]));

    public void OpenTerminal(FileTerminal terminal, params string[] paths) =>
        TerminalRequested?.Invoke(this, new FileTerminalRequestModel(0, paths, terminal));

    public void NewTab(int pane) => NewTabRequested?.Invoke(this, pane);

    public void ChooseTab(int pane, int tab) => TabChosen?.Invoke(this, new FileTabModel(pane, tab));

    public void CloseTab(int pane, int tab) => TabCloseRequested?.Invoke(this, new FileTabModel(pane, tab));

    public void DuplicateTab(int pane, int tab) =>
        TabDuplicateRequested?.Invoke(this, new FileTabModel(pane, tab));

    public void MoveTab(int pane, int from, int to) => TabMoved?.Invoke(this, new FileTabMoveModel(pane, from, to));

    public void ClearRecent() => RecentCleared?.Invoke(this, EventArgs.Empty);

    public void ZoomBy(NoteZoomStep step) => ZoomRequested?.Invoke(this, step);

    public void ChooseIcons(FileIconStyle style) => IconStyleChosen?.Invoke(this, style);

    public void ToggleTwoPanes() => TwoPanesToggled?.Invoke(this, EventArgs.Empty);

    public void TogglePreview() => PreviewToggled?.Invoke(this, EventArgs.Empty);

    public void ToggleHidden() => HiddenToggled?.Invoke(this, EventArgs.Empty);

    public void ToggleTree() => TreeToggled?.Invoke(this, EventArgs.Empty);

    public void ToggleTheme() => ThemeToggled?.Invoke(this, EventArgs.Empty);

    public void AddFavorite(string folder) => FavoriteAdded?.Invoke(this, folder);

    public void RemoveFavorite(string folder) => FavoriteRemoved?.Invoke(this, folder);

    public void ExpandFolder(string folder) => SubfoldersRequested?.Invoke(this, folder);

    public void Close(FileExplorerWindowModel window) =>
        WindowClosing?.Invoke(this, new FileExplorerClosingModel(window));
}
