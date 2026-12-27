using System.Globalization;
using System.Security;
using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.FileExplorer.Views;
using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;

namespace CincoVertice.MyTools.Ui.FileExplorer.Presenters;

/// <summary>
///     The file explorer: two panes (the second shown only when asked), each with tabs, each tab a folder with its
///     history. Folders are read in the background and read again when they change; copying, moving and deleting are
///     Windows' own, with its progress and questions.
/// </summary>
public sealed class FileExplorerPresenter : IDisposable
{
    private const int PaneCount = 2;

    /// <summary>How many folders the Recent menu lists.</summary>
    public const int MaxRecent = 15;

    private readonly IFileExplorerView _view;
    private readonly IFileSystem _files;
    private readonly IFileOperations _operations;
    private readonly IFileClipboard _clipboard;
    private readonly IFileLauncher _launcher;
    private readonly IFolderWatcher _watcher;
    private readonly IFileExplorerSettingsStore _store;
    private readonly IFileIconThemeStore? _iconThemes;
    private readonly IReadOnlyList<string> _defaultFavorites;
    private readonly string _startFolder;
    private readonly SynchronizationContext _context;
    private readonly List<Task> _tasks = [];

    private FileExplorerPane[] _panes = [];
    private List<string> _favorites = [];
    private List<string> _recent = [];
    private int _zoom = NoteZoom.Default;
    private FileIconStyle _iconStyle;
    private bool _hasWinMerge;
    private string? _winMergeLeft;
    private int _activePane;
    private bool _isTwoPanes;
    private bool _isPreviewShown;
    private bool _showsHidden;
    private bool _isTreeShown = true;
    private bool? _isDark;
    private FileExplorerWindowModel? _window;
    private int _previewVersion;

    /// <param name="defaultFavorites">
    ///     The favorites before the user changes them: Desktop, Documents and the like.
    /// </param>
    /// <param name="startFolder">The folder of a pane that has none, as the first time.</param>
    /// <param name="iconThemes">The icon theme, for Material icons; none to show only Windows'.</param>
    public FileExplorerPresenter(
        IFileExplorerView view,
        IFileSystem files,
        IFileOperations operations,
        IFileClipboard clipboard,
        IFileLauncher launcher,
        IFolderWatcher watcher,
        IFileExplorerSettingsStore store,
        IReadOnlyList<string> defaultFavorites,
        string startFolder,
        IFileIconThemeStore? iconThemes = null)
    {
        _view = view;
        _files = files;
        _operations = operations;
        _clipboard = clipboard;
        _launcher = launcher;
        _watcher = watcher;
        _store = store;
        _defaultFavorites = defaultFavorites;
        _startFolder = startFolder;
        _iconThemes = iconThemes;

        // The window's thread, where the watchers' news is brought
        _context = SynchronizationContext.Current ?? new SynchronizationContext();

        _view.NavigateRequested += View_NavigateRequested;
        _view.OpenRequested += View_OpenRequested;
        _view.BackRequested += View_BackRequested;
        _view.ForwardRequested += View_ForwardRequested;
        _view.UpRequested += View_UpRequested;
        _view.RefreshRequested += View_RefreshRequested;
        _view.PaneActivated += View_PaneActivated;
        _view.SelectionChanged += View_SelectionChanged;
        _view.SortRequested += View_SortRequested;
        _view.RenameRequested += View_RenameRequested;
        _view.DeleteRequested += View_DeleteRequested;
        _view.CopyRequested += View_CopyRequested;
        _view.CutRequested += View_CutRequested;
        _view.CopyPathRequested += View_CopyPathRequested;
        _view.PasteRequested += View_PasteRequested;
        _view.NewFolderRequested += View_NewFolderRequested;
        _view.FilesDropped += View_FilesDropped;
        _view.CopyToOtherPaneRequested += View_CopyToOtherPaneRequested;
        _view.MoveToOtherPaneRequested += View_MoveToOtherPaneRequested;
        _view.ShowInExplorerRequested += View_ShowInExplorerRequested;
        _view.OpenInCodeRequested += View_OpenInCodeRequested;
        _view.WinMergeCompareRequested += View_WinMergeCompareRequested;
        _view.WinMergeLeftChosen += View_WinMergeLeftChosen;
        _view.TerminalRequested += View_TerminalRequested;
        _view.NewTabRequested += View_NewTabRequested;
        _view.TabChosen += View_TabChosen;
        _view.TabCloseRequested += View_TabCloseRequested;
        _view.TabDuplicateRequested += View_TabDuplicateRequested;
        _view.TabMoved += View_TabMoved;
        _view.RecentCleared += View_RecentCleared;
        _view.ZoomRequested += View_ZoomRequested;
        _view.TwoPanesToggled += View_TwoPanesToggled;
        _view.PreviewToggled += View_PreviewToggled;
        _view.HiddenToggled += View_HiddenToggled;
        _view.TreeToggled += View_TreeToggled;
        _view.ThemeToggled += View_ThemeToggled;
        _view.IconStyleChosen += View_IconStyleChosen;
        _view.FavoriteAdded += View_FavoriteAdded;
        _view.FavoriteRemoved += View_FavoriteRemoved;
        _view.SubfoldersRequested += View_SubfoldersRequested;
        _view.WindowClosing += View_WindowClosing;
    }

    /// <summary>The pane in use.</summary>
    public int ActivePane => _activePane;

    /// <summary>The folder each pane shows.</summary>
    public IReadOnlyList<string> Folders => [.. _panes.Select(pane => pane.Tab.Folder)];

    /// <summary>Finishes when every reading started has, those they started too; for tests.</summary>
    public async Task WhenIdle()
    {
        while (true)
        {
            Task[] pending;

            lock (_tasks)
            {
                _tasks.RemoveAll(task => task.IsCompleted);
                pending = [.. _tasks];
            }

            if (pending.Length == 0)
            {
                return;
            }

            await Task.WhenAll(pending);
        }
    }

    /// <summary>
    ///     Shows the session kept last: each pane's tabs, the favorites, the layout and the window's size.
    /// </summary>
    public void Start()
    {
        FileExplorerSettingsModel? settings = _store.Load();

        _favorites = [.. settings?.Favorites ?? _defaultFavorites];
        _recent = [.. (settings?.RecentFolders ?? []).Take(MaxRecent)];
        _zoom = NoteZoom.Valid(settings?.Zoom ?? NoteZoom.Default);
        _iconStyle = settings?.Icons ?? FileIconStyle.Windows;
        _isTwoPanes = settings?.IsTwoPanes ?? false;
        _isPreviewShown = settings?.IsPreviewShown ?? false;
        _showsHidden = settings?.ShowsHidden ?? false;
        _isTreeShown = settings?.IsTreeShown ?? true;
        _isDark = settings?.IsDark;
        _window = settings?.Window;
        _panes =
        [
            .. Enumerable.Range(0, PaneCount).Select(index => PaneFrom(settings?.Panes.ElementAtOrDefault(index))),
        ];
        _activePane = _isTwoPanes ? Math.Clamp(settings?.ActivePane ?? 0, 0, PaneCount - 1) : 0;

        if (_window is not null)
        {
            _view.ShowWindow(_window);
        }

        _view.ShowTheme(IsDark);
        _view.ShowLayout(Layout);
        _view.ShowFavorites(_favorites);
        _view.ShowRoots(_files.Roots());
        _view.ShowCodeAvailable(_launcher.HasCode);
        _hasWinMerge = _launcher.HasWinMerge;
        _view.ShowWinMerge(_hasWinMerge, _winMergeLeft);
        _view.ShowGitBashAvailable(_launcher.HasGitBash);
        _view.ShowRecent(_recent);
        _view.ShowZoom(_zoom);
        ShowIcons();

        for (int pane = 0; pane < PaneCount; pane++)
        {
            ShowTabs(pane);
            Load(pane);
        }

        _view.ShowActivePane(_activePane);
        ShowNavigation();
    }

    public void Dispose()
    {
        foreach (FileExplorerPane pane in _panes)
        {
            pane.StopWatching();
        }
    }

    /// <summary>Shows a folder in the pane in use, as typed in its address box.</summary>
    public void Navigate(string folder) => GoTo(_activePane, folder, inNewTab: false);

    private bool IsDark => _isDark ?? _view.IsDark;

    private FileLayoutModel Layout => new(_isTwoPanes, _isPreviewShown, _showsHidden, _isTreeShown);

    private FileExplorerPane Active => _panes[_activePane];

    private FileExplorerPane PaneFrom(FilePaneSettingsModel? settings)
    {
        List<FileExplorerTab> tabs =
        [
            // Each with its sort before the folders gone are left out, which would shift them
            .. (settings?.Tabs ?? [])
                .Select((folder, i) => new FileExplorerTab(folder, settings?.Sorts?.ElementAtOrDefault(i)))
                .Where(tab => _files.FolderExists(tab.Folder)),
        ];

        if (tabs.Count == 0)
        {
            tabs.Add(new FileExplorerTab(_startFolder));
        }

        return new FileExplorerPane(tabs, settings?.Shown ?? 0);
    }

    // Reads the folder of a pane's tab shown, and shows it; selected and focused are paths to mark once read
    private void Load(
        int pane,
        IReadOnlyList<string>? selected = null,
        string? focused = null,
        string? renamed = null)
    {
        if (pane == 1 && !_isTwoPanes)
        {
            return;
        }

        FileExplorerPane owner = _panes[pane];
        FileExplorerTab tab = owner.Tab;
        int version = ++tab.Version;

        Watch(pane);
        Track(LoadAsync(pane, owner, tab, version, selected ?? tab.Selected, focused, renamed));
    }

    private async Task LoadAsync(
        int pane,
        FileExplorerPane owner,
        FileExplorerTab tab,
        int version,
        IReadOnlyList<string> selected,
        string? focused,
        string? renamed)
    {
        string folder = tab.Folder;
        bool showsHidden = _showsHidden;
        IReadOnlyList<FileEntryModel> entries = [];
        string? nearest = null;
        string? error = null;

        try
        {
            // A folder gone is looked for first: it is common, and its exception would stop a debugger
            (entries, nearest) = await Task.Run(() =>
                !_files.FolderExists(folder) && NearestExisting(folder) is string found
                    ? ([], found)
                    : (_files.List(folder, showsHidden), (string?)null));
        }
        catch (DirectoryNotFoundException) when (NearestExisting(folder) is not null)
        {
            // Gone since it was looked for
            nearest = NearestExisting(folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            entries = [];
            error = exception.Message;
        }

        if (tab.Version != version)
        {
            return;
        }

        if (nearest is not null)
        {
            // The folder shown was deleted or renamed: its nearest folder still there, as Windows Explorer does
            tab.History.Replace(nearest);
            ShowTabs(pane);
            Load(pane, [folder]);

            return;
        }

        tab.Entries = FileSorter.Sorted(entries, tab.Sort);
        tab.Error = error;

        // What's still there stays selected
        var names = new HashSet<string>(tab.Entries.Select(entry => entry.Path), StringComparer.OrdinalIgnoreCase);
        tab.Selected = [.. selected.Where(names.Contains)];

        if (owner.Tab != tab)
        {
            return;
        }

        _view.ShowFolder(pane, FolderOf(tab, focused));

        if (renamed is not null && names.Contains(renamed))
        {
            _view.StartRename(pane, renamed);
        }

        if (pane == _activePane)
        {
            ShowStatus();
            ShowPreview();
        }
    }

    private string? NearestExisting(string folder)
    {
        for (string? parent = FileAddress.ParentOf(folder); parent is not null; parent = FileAddress.ParentOf(parent))
        {
            if (_files.FolderExists(parent))
            {
                return parent;
            }
        }

        return null;
    }

    private static FileFolderModel FolderOf(FileExplorerTab tab, string? focused = null) =>
        new(tab.Folder, tab.Entries, tab.Sort, tab.Selected, focused ?? tab.Selected.FirstOrDefault(), tab.Error);

    private void Track(Task task)
    {
        lock (_tasks)
        {
            _tasks.RemoveAll(done => done.IsCompleted);
            _tasks.Add(task);
        }
    }

    // One watcher per pane shown, on its tab's folder; news comes on any thread
    private void Watch(int pane)
    {
        FileExplorerPane owner = _panes[pane];
        string folder = owner.Tab.Folder;

        if (owner.WatchedFolder is string watched && FileAddress.AreSame(watched, folder))
        {
            return;
        }

        owner.StopWatching();
        owner.WatchedFolder = folder;
        owner.Watching = _watcher.Watch(folder, () => _context.Post(_ => FolderChanged(pane, folder), null));
    }

    private void FolderChanged(int pane, string folder)
    {
        if (pane < _panes.Length && FileAddress.AreSame(_panes[pane].Tab.Folder, folder))
        {
            Load(pane);
        }
    }

    private void GoTo(int pane, string text, bool inNewTab, IReadOnlyList<string>? selected = null)
    {
        FileExplorerPane owner = _panes[pane];

        if (FileAddress.Resolve(text, owner.Tab.Folder) is not string path)
        {
            _view.ShowError($"\"{text}\" isn't a folder's path.");

            return;
        }

        // A file's path shows its folder with it selected
        if (!_files.FolderExists(path))
        {
            if (_files.FileExists(path) && FileAddress.ParentOf(path) is string parent)
            {
                selected = [path];
                path = parent;
            }
            else
            {
                _view.ShowError($"{path} isn't there.");

                return;
            }
        }

        if (inNewTab)
        {
            owner.Tabs.Insert(owner.Shown + 1, new FileExplorerTab(path, owner.Tab.Sort));
            owner.Shown++;
        }
        else
        {
            owner.Tab.History.Go(path);
        }

        owner.Tab.Selected = [];
        Activate(pane);
        ShowTabs(pane);
        Load(pane, selected ?? [], selected?.FirstOrDefault());
        ShowNavigation();
        Remember(path);
        Save();
    }

    // The folder first in the Recent menu, once
    private void Remember(string folder)
    {
        _recent.RemoveAll(other => FileAddress.AreSame(other, folder));
        _recent.Insert(0, folder);

        if (_recent.Count > MaxRecent)
        {
            _recent.RemoveRange(MaxRecent, _recent.Count - MaxRecent);
        }

        _view.ShowRecent(_recent);
    }

    private void Activate(int pane)
    {
        if (_activePane == pane)
        {
            return;
        }

        _activePane = pane;
        _view.ShowActivePane(pane);
        ShowNavigation();
        ShowStatus();
        ShowPreview();
    }

    private void ShowTabs(int pane)
    {
        FileExplorerPane owner = _panes[pane];

        _view.ShowTabs(pane, [.. owner.Tabs.Select(tab => tab.Folder)], owner.Shown);
    }

    private void ShowNavigation()
    {
        FileExplorerTab tab = Active.Tab;

        _view.ShowNavigation(new FileNavigationModel(
            tab.History.CanGoBack, tab.History.CanGoForward, FileAddress.ParentOf(tab.Folder) is not null));
    }

    private void ShowStatus()
    {
        FileExplorerTab tab = Active.Tab;

        if (tab.Error is string error)
        {
            _view.ShowStatus(error);

            return;
        }

        string status = Count(tab.Entries.Count, "item");

        if (tab.Selected.Count > 0)
        {
            status += $"  |  {tab.Selected.Count} selected";

            if (SizeOf(tab, tab.Selected) is long size)
            {
                status += $", {FileSizeText.Of(size)}";
            }
        }

        _view.ShowStatus(status);
    }

    private static string Count(int count, string noun) =>
        string.Create(CultureInfo.CurrentCulture, $"{count:N0} {noun}{(count == 1 ? string.Empty : "s")}");

    // The files' sizes added up; null when only folders are selected
    private static long? SizeOf(FileExplorerTab tab, IReadOnlyList<string> paths)
    {
        var selected = new HashSet<string>(paths, StringComparer.OrdinalIgnoreCase);
        List<long> sizes = [.. tab.Entries.Where(entry => selected.Contains(entry.Path) && entry.Size is not null)
            .Select(entry => entry.Size!.Value)];

        return sizes.Count > 0 ? sizes.Sum() : null;
    }

    private void ShowPreview()
    {
        int version = ++_previewVersion;

        if (!_isPreviewShown)
        {
            return;
        }

        FileExplorerTab tab = Active.Tab;

        if (tab.Selected.Count == 0)
        {
            _view.ShowPreview(null);

            return;
        }

        if (tab.Selected.Count > 1)
        {
            string summary = $"{tab.Selected.Count} items selected";

            if (SizeOf(tab, tab.Selected) is long size)
            {
                summary += $" · {FileSizeText.Of(size)}";
            }

            _view.ShowPreview(new FilePreviewModel(FilePreviewKind.Summary, summary));

            return;
        }

        string path = tab.Selected[0];
        FileEntryModel? entry = tab.Entries.FirstOrDefault(
            candidate => string.Equals(candidate.Path, path, StringComparison.OrdinalIgnoreCase));

        if (entry is null)
        {
            _view.ShowPreview(null);
        }
        else if (entry.IsFolder)
        {
            _view.ShowPreview(new FilePreviewModel(FilePreviewKind.Summary, SummaryOf(entry)));
        }
        else
        {
            Track(PreviewAsync(entry, version));
        }
    }

    private static string SummaryOf(FileEntryModel entry)
    {
        string kind = entry.IsFolder ? "Folder" : FileSizeText.Of(entry.Size ?? 0);

        return string.Create(CultureInfo.CurrentCulture, $"{entry.Name} · {kind} · {entry.Modified:g}");
    }

    private async Task PreviewAsync(FileEntryModel entry, int version)
    {
        FilePreviewModel preview;

        try
        {
            preview = await Task.Run(() => PreviewOf(entry));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            preview = new FilePreviewModel(FilePreviewKind.Summary, $"{SummaryOf(entry)} · {exception.Message}");
        }

        if (version == _previewVersion)
        {
            _view.ShowPreview(preview);
        }
    }

    // On a thread of its own: reads what the preview needs of the file
    private FilePreviewModel PreviewOf(FileEntryModel entry)
    {
        string summary = SummaryOf(entry);
        FilePreviewKind? kind = FilePreviews.KindOf(entry.Path);

        if (kind == FilePreviewKind.Image)
        {
            return (entry.Size ?? 0) <= FilePreviews.MaxImageBytes
                ? new FilePreviewModel(
                    FilePreviewKind.Image, summary, Image: _files.ReadStart(entry.Path, FilePreviews.MaxImageBytes))
                : new FilePreviewModel(FilePreviewKind.Summary, summary);
        }

        byte[] start = _files.ReadStart(entry.Path, FilePreviews.MaxTextBytes);

        if (kind is null && !FilePreviews.IsText(start.AsSpan(0, Math.Min(start.Length, 4096))))
        {
            return new FilePreviewModel(FilePreviewKind.Summary, summary);
        }

        string text = FilePreviews.Decode(start);

        if ((entry.Size ?? 0) > start.Length)
        {
            summary += $" · its first {FileSizeText.Of(start.Length)}";
        }

        return kind == FilePreviewKind.Markdown
            ? new FilePreviewModel(FilePreviewKind.Markdown, summary, text, Document: MarkdownParser.Parse(text))
            : new FilePreviewModel(FilePreviewKind.Text, summary, text, FilePreviews.LanguageOf(entry.Path));
    }

    private FileExplorerSettingsModel Settings =>
        new(
            [
                .. _panes.Select(pane => new FilePaneSettingsModel(
                    [.. pane.Tabs.Select(tab => tab.Folder)],
                    pane.Shown,
                    [.. pane.Tabs.Select(tab => tab.Sort)])),
            ],
            _activePane,
            _isTwoPanes,
            _isPreviewShown,
            _showsHidden,
            _favorites,
            _window,
            _isDark,
            _isTreeShown,
            [.. _recent],
            _zoom,
            _iconStyle);

    private void Save() => _store.Save(Settings);

    private void View_NavigateRequested(object? sender, FileAddressModel e) => GoTo(e.Pane, e.Text, e.InNewTab);

    private void View_OpenRequested(object? sender, FilePathsModel e)
    {
        FileExplorerTab tab = _panes[e.Pane].Tab;
        var folders = new HashSet<string>(
            tab.Entries.Where(entry => entry.IsFolder).Select(entry => entry.Path), StringComparer.OrdinalIgnoreCase);

        // One folder is gone into; several open each in a tab of its own
        if (e.Paths.Count == 1 && folders.Contains(e.Paths[0]))
        {
            GoTo(e.Pane, e.Paths[0], inNewTab: false);

            return;
        }

        foreach (string path in e.Paths)
        {
            if (folders.Contains(path))
            {
                GoTo(e.Pane, path, inNewTab: true);

                continue;
            }

            try
            {
                _launcher.Open(path);
            }
            catch (InvalidOperationException exception)
            {
                _view.ShowError(exception.Message);

                return;
            }
        }
    }

    private void View_BackRequested(object? sender, EventArgs e)
    {
        string from = Active.Tab.Folder;

        if (Active.Tab.History.Back() is not null)
        {
            ShowTabs(_activePane);
            Load(_activePane, [from], from);
            ShowNavigation();
            Remember(Active.Tab.Folder);
            Save();
        }
    }

    private void View_ForwardRequested(object? sender, EventArgs e)
    {
        if (Active.Tab.History.Forward() is not null)
        {
            ShowTabs(_activePane);
            Load(_activePane, []);
            ShowNavigation();
            Remember(Active.Tab.Folder);
            Save();
        }
    }

    // The folder above, with the one left selected
    private void View_UpRequested(object? sender, EventArgs e)
    {
        string from = Active.Tab.Folder;

        if (FileAddress.ParentOf(from) is string parent)
        {
            GoTo(_activePane, parent, inNewTab: false, selected: [from]);
        }
    }

    private void View_RefreshRequested(object? sender, EventArgs e)
    {
        // Associations edited meanwhile are shown
        if (_iconStyle == FileIconStyle.Material)
        {
            ShowIcons();
        }

        _view.ShowRoots(_files.Roots());
        Load(_activePane);
    }

    private void View_PaneActivated(object? sender, int e)
    {
        if (e >= 0 && e < PaneCount && (e == 0 || _isTwoPanes))
        {
            Activate(e);
        }
    }

    private void View_SelectionChanged(object? sender, FilePathsModel e)
    {
        _panes[e.Pane].Tab.Selected = e.Paths;
        Activate(e.Pane);

        if (e.Pane == _activePane)
        {
            ShowStatus();
            ShowPreview();
        }
    }

    // The same column again turns the order around
    private void View_SortRequested(object? sender, FileSortRequestModel e)
    {
        FileExplorerTab tab = _panes[e.Pane].Tab;

        tab.Sort = tab.Sort.Column == e.Column
            ? tab.Sort with { IsDescending = !tab.Sort.IsDescending }
            : new FileSortModel(e.Column);
        tab.Entries = FileSorter.Sorted(tab.Entries, tab.Sort);
        _view.ShowFolder(e.Pane, FolderOf(tab));
        Save();
    }

    private void View_RenameRequested(object? sender, FileRenameModel e)
    {
        string newName = e.NewName.Trim();

        if (string.Equals(Path.GetFileName(e.Path), newName, StringComparison.Ordinal))
        {
            return;
        }

        if (FileNames.ProblemOf(newName) is string problem)
        {
            _view.ShowError(problem);

            return;
        }

        try
        {
            string renamed = _files.Rename(e.Path, newName);
            Load(e.Pane, [renamed], renamed);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _view.ShowError(exception.Message);
        }
    }

    private void View_DeleteRequested(object? sender, FileDeleteModel e)
    {
        if (e.Paths.Count > 0 && _operations.Delete(e.Paths, e.IsPermanent))
        {
            Load(e.Pane, []);
        }
    }

    private void View_CopyRequested(object? sender, FilePathsModel e)
    {
        if (e.Paths.Count > 0)
        {
            _clipboard.PutFiles(e.Paths, isCut: false);
        }
    }

    private void View_CutRequested(object? sender, FilePathsModel e)
    {
        if (e.Paths.Count > 0)
        {
            _clipboard.PutFiles(e.Paths, isCut: true);
        }
    }

    private void View_CopyPathRequested(object? sender, FilePathsModel e)
    {
        IReadOnlyList<string> paths = e.Paths.Count > 0 ? e.Paths : [_panes[e.Pane].Tab.Folder];

        _clipboard.PutText(string.Join(Environment.NewLine, paths.Select(path => $"\"{path}\"")));
    }

    private void View_PasteRequested(object? sender, int e)
    {
        if (_clipboard.ReadFiles() is not FileClipboardModel pasted)
        {
            return;
        }

        string folder = _panes[e].Tab.Folder;
        FileDropEffect effect = pasted.IsCut ? FileDropEffect.Move : FileDropEffect.Copy;

        if (Transfer(pasted.Paths, folder, effect, e) && pasted.IsCut)
        {
            _clipboard.Clear();
        }
    }

    // Copies or moves into a folder, then shows them selected in the pane that showed it
    private bool Transfer(IReadOnlyList<string> paths, string folder, FileDropEffect effect, int pane)
    {
        if (!FileDrops.CanDrop(paths, folder, effect))
        {
            return false;
        }

        bool isDone = effect == FileDropEffect.Move ? _operations.Move(paths, folder) : _operations.Copy(paths, folder);

        if (isDone)
        {
            if (FileAddress.AreSame(_panes[pane].Tab.Folder, folder))
            {
                Load(pane, [.. paths.Select(path => Path.Combine(folder, Path.GetFileName(path)))]);
            }

            for (int other = 0; other < PaneCount; other++)
            {
                if (other != pane)
                {
                    Load(other);
                }
            }
        }

        return isDone;
    }

    private void View_NewFolderRequested(object? sender, int e)
    {
        FileExplorerTab tab = _panes[e].Tab;
        string name = FileNames.NewFolderName(tab.Entries.Select(entry => entry.Name));

        try
        {
            string folder = _files.CreateFolder(tab.Folder, name);
            Load(e, [folder], folder, renamed: folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _view.ShowError(exception.Message);
        }
    }

    private void View_FilesDropped(object? sender, FileDropModel e)
    {
        string folder = e.TargetFolder ?? _panes[e.Pane].Tab.Folder;
        FileDropEffect effect = FileDrops.EffectOf(e.Paths, folder, e.IsControlDown, e.IsShiftDown);

        Transfer(e.Paths, folder, effect, e.Pane);
    }

    private void View_CopyToOtherPaneRequested(object? sender, FilePathsModel e) =>
        ToOtherPane(e, FileDropEffect.Copy);

    private void View_MoveToOtherPaneRequested(object? sender, FilePathsModel e) =>
        ToOtherPane(e, FileDropEffect.Move);

    private void ToOtherPane(FilePathsModel e, FileDropEffect effect)
    {
        if (!_isTwoPanes || e.Paths.Count == 0)
        {
            return;
        }

        int other = e.Pane == 0 ? 1 : 0;

        Transfer(e.Paths, _panes[other].Tab.Folder, effect, other);
    }

    private void View_ShowInExplorerRequested(object? sender, FilePathsModel e) =>
        _launcher.ShowInExplorer(_panes[e.Pane].Tab.Folder, e.Paths.FirstOrDefault());

    // The one folder chosen, else the pane's folder, as Windows Explorer's Open in Terminal does
    private void View_TerminalRequested(object? sender, FileTerminalRequestModel e)
    {
        string folder = e.Paths is [string path] && _files.FolderExists(path) ? path : _panes[e.Pane].Tab.Folder;

        try
        {
            _launcher.OpenTerminal(e.Terminal, folder);
        }
        catch (InvalidOperationException exception)
        {
            _view.ShowError(exception.Message);
        }
    }

    private void View_OpenInCodeRequested(object? sender, FilePathsModel e)
    {
        try
        {
            _launcher.OpenInCode(e.Paths.Count > 0 ? e.Paths : [_panes[e.Pane].Tab.Folder]);
        }
        catch (InvalidOperationException exception)
        {
            _view.ShowError(exception.Message);
        }
    }

    // One file with the left side chosen before is compared to it, as WinMerge's own menu does; the left side is then
    // forgotten
    private void View_WinMergeCompareRequested(object? sender, FilePathsModel e)
    {
        string? left = e.Paths.Count == 1 && _winMergeLeft is string chosen && !FileAddress.AreSame(chosen, e.Paths[0])
            ? chosen
            : null;
        IReadOnlyList<string> paths = left is null ? e.Paths : [left, e.Paths[0]];

        if (paths.Count is 0 or > 3)
        {
            return;
        }

        try
        {
            _launcher.CompareInWinMerge(paths);
        }
        catch (InvalidOperationException exception)
        {
            _view.ShowError(exception.Message);

            return;
        }

        if (left is not null)
        {
            _winMergeLeft = null;
            _view.ShowWinMerge(_hasWinMerge, _winMergeLeft);
        }
    }

    private void View_WinMergeLeftChosen(object? sender, FilePathsModel e)
    {
        if (e.Paths.Count == 1)
        {
            _winMergeLeft = e.Paths[0];
            _view.ShowWinMerge(_hasWinMerge, _winMergeLeft);
        }
    }

    // At C:, or the first drive of a computer without one
    private void View_NewTabRequested(object? sender, int e)
    {
        IReadOnlyList<string> roots = _files.Roots();
        string root = roots.FirstOrDefault(path => path.StartsWith("C:", StringComparison.OrdinalIgnoreCase))
            ?? roots.FirstOrDefault()
            ?? _panes[e].Tab.Folder;

        GoTo(e, root, inNewTab: true);
    }

    // Beside it, at its folder and sorted as it, with a history of its own
    private void View_TabDuplicateRequested(object? sender, FileTabModel e)
    {
        FileExplorerPane owner = _panes[e.Pane];

        if (e.Tab < 0 || e.Tab >= owner.Tabs.Count)
        {
            return;
        }

        FileExplorerTab tab = owner.Tabs[e.Tab];

        owner.Tabs.Insert(e.Tab + 1, new FileExplorerTab(tab.Folder, tab.Sort));
        owner.Shown = e.Tab + 1;
        Activate(e.Pane);
        ShowTabs(e.Pane);
        Load(e.Pane);
        ShowNavigation();
        Save();
    }

    private void View_TabChosen(object? sender, FileTabModel e)
    {
        FileExplorerPane owner = _panes[e.Pane];

        if (e.Tab < 0 || e.Tab >= owner.Tabs.Count)
        {
            return;
        }

        owner.Shown = e.Tab;
        Activate(e.Pane);

        // What it held last at once, then read again
        _view.ShowFolder(e.Pane, FolderOf(owner.Tab));
        Load(e.Pane);
        ShowNavigation();
        ShowStatus();
        ShowPreview();
        Save();
    }

    // The last tab of a pane stays
    private void View_TabCloseRequested(object? sender, FileTabModel e)
    {
        FileExplorerPane owner = _panes[e.Pane];

        if (owner.Tabs.Count <= 1 || e.Tab < 0 || e.Tab >= owner.Tabs.Count)
        {
            return;
        }

        owner.Tabs[e.Tab].Version++;
        owner.Tabs.RemoveAt(e.Tab);

        if (owner.Shown > e.Tab || owner.Shown == owner.Tabs.Count)
        {
            owner.Shown--;
        }

        ShowTabs(e.Pane);
        _view.ShowFolder(e.Pane, FolderOf(owner.Tab));
        Load(e.Pane);

        if (e.Pane == _activePane)
        {
            ShowNavigation();
            ShowStatus();
            ShowPreview();
        }

        Save();
    }

    // The view has moved its button already; the same tab stays shown
    private void View_TabMoved(object? sender, FileTabMoveModel e)
    {
        FileExplorerPane owner = _panes[e.Pane];

        if (e.From == e.To || Math.Min(e.From, e.To) < 0 || Math.Max(e.From, e.To) >= owner.Tabs.Count)
        {
            return;
        }

        FileExplorerTab shown = owner.Tab;
        FileExplorerTab moved = owner.Tabs[e.From];
        owner.Tabs.RemoveAt(e.From);
        owner.Tabs.Insert(e.To, moved);
        owner.Shown = owner.Tabs.IndexOf(shown);
        Save();
    }

    // A step as the notes zoom, kept for next time
    private void View_ZoomRequested(object? sender, NoteZoomStep e)
    {
        int zoom = NoteZoom.Of(_zoom, e);

        if (zoom != _zoom)
        {
            _zoom = zoom;
            _view.ShowZoom(zoom);
            Save();
        }
    }

    private void View_RecentCleared(object? sender, EventArgs e)
    {
        _recent.Clear();
        _view.ShowRecent(_recent);
        Save();
    }

    private void View_TwoPanesToggled(object? sender, EventArgs e)
    {
        _isTwoPanes = !_isTwoPanes;
        _view.ShowLayout(Layout);

        if (_isTwoPanes)
        {
            Load(1);
        }
        else
        {
            _panes[1].StopWatching();
            Activate(0);
        }

        Save();
    }

    private void View_PreviewToggled(object? sender, EventArgs e)
    {
        _isPreviewShown = !_isPreviewShown;
        _view.ShowLayout(Layout);
        ShowPreview();
        Save();
    }

    private void View_TreeToggled(object? sender, EventArgs e)
    {
        _isTreeShown = !_isTreeShown;
        _view.ShowLayout(Layout);
        Save();
    }

    private void View_HiddenToggled(object? sender, EventArgs e)
    {
        _showsHidden = !_showsHidden;
        _view.ShowLayout(Layout);

        for (int pane = 0; pane < PaneCount; pane++)
        {
            Load(pane);
        }

        Save();
    }

    private void View_ThemeToggled(object? sender, EventArgs e)
    {
        _isDark = !IsDark;
        _view.ShowTheme(IsDark);
        Save();
    }

    private void View_IconStyleChosen(object? sender, FileIconStyle e)
    {
        _iconStyle = e;
        ShowIcons();
        Save();
    }

    // The theme read again, with the user's associations as they are now; Windows' icons when it can't be read
    private void ShowIcons()
    {
        FileIconTheme? theme = null;

        if (_iconStyle == FileIconStyle.Material)
        {
            theme = _iconThemes?.Load();

            if (theme is null)
            {
                _view.ShowError("The Material icons couldn't be read; the lists show Windows' icons.");
            }
        }

        _view.ShowIcons(theme);
    }

    private void View_FavoriteAdded(object? sender, string e)
    {
        if (!_favorites.Any(favorite => FileAddress.AreSame(favorite, e)))
        {
            _favorites.Add(e);
            _view.ShowFavorites(_favorites);
            Save();
        }
    }

    private void View_FavoriteRemoved(object? sender, string e)
    {
        if (_favorites.RemoveAll(favorite => FileAddress.AreSame(favorite, e)) > 0)
        {
            _view.ShowFavorites(_favorites);
            Save();
        }
    }

    private void View_SubfoldersRequested(object? sender, string e) => Track(SubfoldersAsync(e));

    private async Task SubfoldersAsync(string folder)
    {
        bool showsHidden = _showsHidden;
        IReadOnlyList<string> subfolders;

        try
        {
            subfolders = await Task.Run(() => FileSorter.Sorted(_files.List(folder, showsHidden), FileSortModel.Default)
                .TakeWhile(entry => entry.IsFolder)
                .Select(entry => entry.Path)
                .ToList());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            subfolders = [];
        }

        _view.ShowSubfolders(folder, subfolders);
    }

    private void View_WindowClosing(object? sender, FileExplorerClosingModel e)
    {
        _window = e.Window;
        Save();
        Dispose();
    }
}
