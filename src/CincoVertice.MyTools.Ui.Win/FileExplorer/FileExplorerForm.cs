using CincoVertice.Common.WinApi.Helpers;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.FileExplorer.Views;
using CincoVertice.MyTools.Ui.Help.Services.Highlighting;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.Notes;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer;

/// <summary>
///     The file explorer window: favorites and drives on the left, one or two <see cref="FilePaneControl" />s, and a
///     preview. Right-clicking files shows Windows Explorer's own menu (<see cref="ShellContextMenu" />).
///     <see cref="Ui.FileExplorer.Presenters.FileExplorerPresenter" /> decides everything; this only shows it.
/// </summary>
public partial class FileExplorerForm : Form, IFileExplorerView
{
    // Coloring is slow per span: a longer text shows in one color
    private const int MaxColoredLength = 60_000;
    private const string PropertiesVerb = "properties";

    // The name 7-Zip registers its context menu under
    private const string SevenZipName = "7-Zip";

    private static readonly object Placeholder = new();

    private readonly ShellIcons _icons = new();
    private readonly TreeNode _favoritesNode = new("Favorites");
    private readonly TreeNode _drivesNode = new("This PC");
    private readonly bool _isWindowsDark;
    private readonly int[] _tabCounts = [1, 1];
    private readonly int[] _shownTabs = [0, 0];

    // 7-Zip's context menu, when it's installed: its submenu is read from it when it opens, for the files of the menu
    private readonly Guid? _sevenZip = ShellMenuExtension.Find(SevenZipName);
    private ShellMenuExtension? _sevenZipMenu;

    // The programs whose icons the item menus show beside their items, and those icons, drawn for the monitor
    private readonly (ToolStripMenuItem[] Items, string? Program)[] _programs;
    private readonly List<Bitmap> _programIcons = [];
    private readonly ToolbarIcons _toolbarIcons;
    private bool _hasCode;
    private bool _hasWinMerge;
    private bool _hasGitBash;
    private string? _winMergeLeft;

    // The lists' and the tree's zoom in percent, the tree's font for it, and a wheel's turn not yet a step
    private int _zoom = 100;
    private Font? _treeFont;
    private int _zoomWheel;

    private bool _isDark;
    private bool _isTwoPanes;
    private bool _isPreviewShown;
    private int _activePane;

    private IReadOnlyList<string> _favorites = [];

    // What the item menu shown last is for: files of a pane, or a folder of the tree
    private IReadOnlyList<string> _menuPaths = [];
    private int _menuPane;

    // The folder the tree is opening down to, while it waits for a folder's subfolders on the way
    private string? _revealedFolder;
    private bool _isMenuFromTree;
    private Point _menuPoint;

    public FileExplorerForm()
        : this(DarkMode.IsOn())
    {
    }

    /// <param name="isWindowsDark">Windows' mode, for a window that hasn't chosen; for the tests.</param>
    internal FileExplorerForm(bool isWindowsDark)
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        _isWindowsDark = isWindowsDark;
        _isDark = isWindowsDark;

        _toolbarIcons = new ToolbarIcons
        {
            { BackButton, ToolbarGlyphs.Back },
            { ForwardButton, ToolbarGlyphs.Forward },
            { UpButton, ToolbarGlyphs.Up },
            { RecentMenu, ToolbarGlyphs.History },
            { RefreshButton, ToolbarGlyphs.Refresh },
            { NewFolderButton, ToolbarGlyphs.NewFolder },
            { CopyToOtherButton, ToolbarGlyphs.Copy },
            { MoveToOtherButton, ToolbarGlyphs.MoveToFolder },
            { ViewMenu, ToolbarGlyphs.View },
            { ThemeButton, ToolbarGlyphs.Moon },
        };
        _programs =
        [
            ([OpenInCodeItem, OpenFolderInCodeItem], ShellFileLauncher.CodePath()),
            ([WinMergeItem], ShellFileLauncher.WinMergePath()),
            ([OpenInPowerShellItem, OpenFolderInPowerShellItem], ShellFileLauncher.PowerShellPath()),
            ([OpenInGitBashItem, OpenFolderInGitBashItem], ShellFileLauncher.GitBashPath()),
            ([SevenZipItem], _sevenZip is Guid clsid ? ShellMenuExtension.ProgramBeside(clsid, "7zFM.exe") : null),
        ];
        LeftPane.Icons = _icons;
        RightPane.Icons = _icons;
        NavTree.ImageList = _icons.Images;
        NavTree.Nodes.AddRange([_favoritesNode, _drivesNode]);
        _favoritesNode.ImageIndex = _favoritesNode.SelectedImageIndex = -1;

        DpiFollower.Attach(this, FollowDpi);
        ApplyColors();
        _toolbarIcons.Attach(this);
        Disposed += (_, _) => FreeProgramIcons();
    }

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

    /// <summary>Raised with a folder to see what takes the space in it, in a window of its own.</summary>
    public event EventHandler<string>? FolderSizesRequested;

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

    public event EventHandler<FileIconStyle>? IconStyleChosen;

    public event EventHandler? TreeToggled;

    public event EventHandler? ThemeToggled;

    public event EventHandler<string>? FavoriteAdded;

    public event EventHandler<string>? FavoriteRemoved;

    public event EventHandler<string>? SubfoldersRequested;

    public event EventHandler<FileExplorerClosingModel>? WindowClosing;

    public bool IsDark => _isWindowsDark;

    /// <summary>Whether the window shows dark; for tests.</summary>
    internal bool IsShownDark => _isDark;

    internal FilePaneControl LeftFiles => LeftPane;

    /// <summary>The icons' size in pixels, for the lists and the tree; for the tests.</summary>
    internal int IconSize => _icons.Images.ImageSize.Width;

    /// <summary>The tree's font size, in points; for the tests.</summary>
    internal float TreeFontSize => NavTree.Font.SizeInPoints;

    /// <summary>Clicks View > Reset zoom; for the tests.</summary>
    internal void ClickResetZoom() => ResetZoomItem.PerformClick();

    /// <summary>Clicks View > Windows icons or Material icons; for the tests.</summary>
    internal void ClickIcons(bool isMaterial) =>
        (isMaterial ? MaterialIconsItem : WindowsIconsItem).PerformClick();

    /// <summary>Whether View > Material icons is ticked; for the tests.</summary>
    internal bool ShowsMaterialIcons => MaterialIconsItem.Checked;

    /// <summary>The places in the image list of the favorites' icons in the tree; for the tests.</summary>
    internal IReadOnlyList<int> FavoriteIcons =>
        [.. _favoritesNode.Nodes.Cast<TreeNode>().Select(node => node.ImageIndex)];

    /// <summary>Presses keys that work anywhere in the window, as the keyboard would; for the tests.</summary>
    internal bool PressWindowKeys(Keys keys) => ProcessWindowKey(keys);

    internal FilePaneControl RightFiles => RightPane;

    internal string Status => StatusLabel.Text ?? string.Empty;

    internal string PreviewText => PreviewSummary.Text;

    /// <summary>The favorites' titles in the tree; for tests.</summary>
    internal IReadOnlyList<string> FavoriteTitles =>
        [.. _favoritesNode.Nodes.Cast<TreeNode>().Select(node => node.Text)];

    private FilePaneControl ActivePane => _activePane == 1 ? RightPane : LeftPane;

    public void ShowWindow(FileExplorerWindowModel window)
    {
        Size = new Size(window.Width, window.Height);

        if (window.IsMaximized)
        {
            WindowState = FormWindowState.Maximized;
        }
    }

    public void ShowTheme(bool isDark)
    {
        _isDark = isDark;
        ApplyColors();

        if (IsHandleCreated)
        {
            ApplyWindowTheme();
        }
    }

    public void ShowLayout(FileLayoutModel layout)
    {
        bool wasTwoPanes = _isTwoPanes;
        bool wasPreviewShown = _isPreviewShown;

        _isTwoPanes = layout.IsTwoPanes;
        _isPreviewShown = layout.IsPreviewShown;

        PanesSplit.Panel2Collapsed = !_isTwoPanes;
        MainSplit.Panel1Collapsed = !layout.IsTreeShown;
        ContentSplit.Panel2Collapsed = !_isPreviewShown;

        if (_isTwoPanes && !wasTwoPanes)
        {
            SplitPanesInHalves();
        }

        if (_isPreviewShown && !wasPreviewShown)
        {
            ContentSplit.SplitterDistance = Math.Max(
                ContentSplit.Panel1MinSize, ContentSplit.Width - LogicalToDeviceUnits(340));
        }

        TwoPanesItem.Checked = _isTwoPanes;
        PreviewItem.Checked = _isPreviewShown;
        HiddenItem.Checked = layout.ShowsHidden;
        TreeItem.Checked = layout.IsTreeShown;
        RevealInTree();
        CopyToOtherButton.Visible = _isTwoPanes;
        MoveToOtherButton.Visible = _isTwoPanes;
        ShowActiveMarks();
    }

    public void ShowTabs(int pane, IReadOnlyList<string> folders, int shown)
    {
        _tabCounts[pane] = folders.Count;
        _shownTabs[pane] = shown;
        PaneOf(pane).ShowTabs(folders, shown);

        if (pane == _activePane)
        {
            ShowTitle();
        }
    }

    public void ShowFolder(int pane, FileFolderModel folder)
    {
        PaneOf(pane).ShowFolder(folder);

        // Windows' menu for a folder and a file, once a run, so the first right-click is quicker
        ShellContextMenu.WarmUp(
        [
            folder.Folder,
            .. folder.Entries.Where(entry => !entry.IsFolder).Take(1).Select(entry => entry.Path),
        ]);

        if (pane == _activePane)
        {
            ShowTitle();
            RevealInTree();
        }
    }

    public void ShowActivePane(int pane)
    {
        _activePane = pane;
        ShowActiveMarks();
        ShowTitle();
        RevealInTree();
    }

    public void ShowNavigation(FileNavigationModel navigation)
    {
        BackButton.Enabled = navigation.CanGoBack;
        ForwardButton.Enabled = navigation.CanGoForward;
        UpButton.Enabled = navigation.CanGoUp;
    }

    public void ShowStatus(string status) => StatusLabel.Text = status;

    public void ShowPreview(FilePreviewModel? preview)
    {
        PreviewSummary.Text = preview?.Summary ?? "Select a file to see it here.";
        PreviewCode.Visible = false;
        PreviewPage.Visible = false;
        PreviewImage.Visible = false;

        Image? old = PreviewImage.Image;
        PreviewImage.Image = null;
        old?.Dispose();

        switch (preview?.Kind)
        {
            case FilePreviewKind.Text when preview.Text is string text:
                PreviewCode.SetCode(text);
                PreviewCode.SetHighlights(
                    text.Length <= MaxColoredLength && CodeBlockHighlighters.For(preview.Language) is { } highlighter
                        ? highlighter.Find(text)
                        : []);
                PreviewCode.Visible = true;
                break;

            case FilePreviewKind.Markdown when preview.Document is { } document:
                PreviewPage.ShowDocument(document);
                PreviewPage.Visible = true;
                break;

            case FilePreviewKind.Image when preview.Image is byte[] bytes:
                ShowImage(bytes);
                break;
        }
    }

    public void ShowFavorites(IReadOnlyList<string> folders)
    {
        _favorites = [.. folders];
        LeftPane.Favorites = _favorites;
        RightPane.Favorites = _favorites;
        NavTree.BeginUpdate();
        _favoritesNode.Nodes.Clear();

        foreach (string folder in folders)
        {
            _favoritesNode.Nodes.Add(FolderNode(folder, FileAddress.TitleOf(folder), _icons.IndexOfFolder(folder)));
        }

        _favoritesNode.Expand();
        NavTree.EndUpdate();
    }

    public void ShowCodeAvailable(bool isAvailable) => _hasCode = isAvailable;

    public void ShowGitBashAvailable(bool isAvailable) => _hasGitBash = isAvailable;

    public void ShowWinMerge(bool isAvailable, string? left)
    {
        _hasWinMerge = isAvailable;
        _winMergeLeft = left;
    }

    // The lists and the tree, text and icons; toolbars, path bars and preview keep their size
    public void ShowZoom(int percent)
    {
        if (percent != _zoom)
        {
            Font font = NavTree.Font;
            _treeFont = FontSwap.Of(
                NavTree, _treeFont, new Font(font.FontFamily, font.Size * percent / _zoom, font.Style, font.Unit));
            LeftPane.ShowZoom(percent);
            RightPane.ShowZoom(percent);
            _zoom = percent;
            FollowDpi(DeviceDpi);
        }

        ResetZoomItem.Text = $"&Reset zoom ({percent}%)";
        ResetZoomItem.Enabled = percent != 100;
    }

    public void ShowIcons(FileIconTheme? theme)
    {
        if (_icons.ShowTheme(theme, !_isDark))
        {
            RefreshIcons();
        }

        WindowsIconsItem.Checked = theme is null;
        MaterialIconsItem.Checked = theme is not null;
    }

    public void ShowRecent(IReadOnlyList<string> folders)
    {
        foreach (ToolStripItem old in RecentMenu.DropDownItems.OfType<ToolStripMenuItem>()
                     .Where(item => item.Tag is string)
                     .ToList())
        {
            RecentMenu.DropDownItems.Remove(old);
            old.Dispose();
        }

        for (int index = 0; index < folders.Count; index++)
        {
            var item = new ToolStripMenuItem(folders[index].Replace("&", "&&", StringComparison.Ordinal))
            {
                Tag = folders[index],
            };
            item.Click += RecentItem_Click;
            RecentMenu.DropDownItems.Insert(index, item);
        }

        RecentSeparator.Visible = folders.Count > 0;
        RecentClearItem.Enabled = folders.Count > 0;
    }

    /// <summary>The Recent menu's folders, in order; for the tests.</summary>
    internal IReadOnlyList<string> RecentTitles =>
    [
        .. RecentMenu.DropDownItems.OfType<ToolStripMenuItem>().Where(item => item.Tag is string)
            .Select(item => (string)item.Tag!),
    ];

    public void ShowRoots(IReadOnlyList<string> roots)
    {
        LeftPane.ShowRoots(roots);
        RightPane.ShowRoots(roots);
        NavTree.BeginUpdate();
        _drivesNode.Nodes.Clear();

        foreach (string root in roots)
        {
            _drivesNode.Nodes.Add(FolderNode(root, root.TrimEnd('\\'), _icons.IndexOfDrive(root)));
        }

        _drivesNode.Expand();
        NavTree.EndUpdate();
        RevealInTree();
    }

    public void ShowSubfolders(string folder, IReadOnlyList<string> subfolders)
    {
        LeftPane.ShowSubfolders(folder, subfolders);
        RightPane.ShowSubfolders(folder, subfolders);
        NavTree.BeginUpdate();

        foreach (TreeNode node in NodesOf(NavTree.Nodes).Where(node => IsWaiting(node, folder)).ToList())
        {
            node.Nodes.Clear();

            foreach (string subfolder in subfolders)
            {
                node.Nodes.Add(FolderNode(subfolder, FileAddress.TitleOf(subfolder), _icons.IndexOfFolder(subfolder)));
            }
        }

        NavTree.EndUpdate();

        // One step further down to the folder shown
        if (_revealedFolder is not null)
        {
            ContinueReveal();
        }
    }

    public void StartRename(int pane, string path) => PaneOf(pane).StartRename(path);

    public void ShowError(string message) =>
        MessageBox.Show(this, message, "File explorer", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (ProcessWindowKey(keyData))
        {
            return true;
        }

        // Only while a list has the keys: a name being edited, an address or the preview keep a text box's keys
        if (ActivePane.IsListFocused && ProcessListKey(keyData))
        {
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    // Keys that work wherever the keys are
    private bool ProcessWindowKey(Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.T:
                NewTabRequested?.Invoke(this, _activePane);
                return true;
            case Keys.Control | Keys.W:
            case Keys.Control | Keys.F4:
                TabCloseRequested?.Invoke(this, new FileTabModel(_activePane, _shownTabs[_activePane]));
                return true;
            case Keys.Control | Keys.Tab:
                ChooseTab(1);
                return true;
            case Keys.Control | Keys.Shift | Keys.Tab:
                ChooseTab(-1);
                return true;
            case Keys.Control | Keys.L:
            case Keys.Alt | Keys.D:
            case Keys.F4:
                ActivePane.FocusAddress();
                return true;
            case Keys.Alt | Keys.Left:
                BackRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Alt | Keys.Right:
                ForwardRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Alt | Keys.Up:
                UpRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.F5:
                RefreshRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.F6:
                TwoPanesToggled?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Alt | Keys.P:
                PreviewToggled?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.B:
                TreeToggled?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.Shift | Keys.S:
                FolderSizesRequested?.Invoke(this, ActivePane.Folder);
                return true;
            case Keys.Control | Keys.H:
                HiddenToggled?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.D:
                FavoriteAdded?.Invoke(this, ActivePane.Folder);
                return true;
            case Keys.F7:
                CopyToOtherPaneRequested?.Invoke(this, Selection);
                return true;
            case Keys.F8:
                MoveToOtherPaneRequested?.Invoke(this, Selection);
                return true;
            case Keys.Control | Keys.Oemplus:
            case Keys.Control | Keys.Shift | Keys.Oemplus:
            case Keys.Control | Keys.Add:
                ZoomRequested?.Invoke(this, NoteZoomStep.In);
                return true;
            case Keys.Control | Keys.OemMinus:
            case Keys.Control | Keys.Subtract:
                ZoomRequested?.Invoke(this, NoteZoomStep.Out);
                return true;
            default:
                // Ctrl and a tab's number shows it, as in the notes
                if ((keyData & Keys.Modifiers) == Keys.Control
                    && NoteTabButton.IndexOfKey(keyData & Keys.KeyCode) is int tab)
                {
                    ChooseTabAt(tab);

                    return true;
                }

                return false;
        }
    }

    // Keys about the files of the pane in use
    private bool ProcessListKey(Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Back:
                UpRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.F2:
                ActivePane.StartRenameFocused();
                return true;
            case Keys.Delete:
                DeleteRequested?.Invoke(this, new FileDeleteModel(_activePane, ActivePane.SelectedPaths));
                return true;
            case Keys.Shift | Keys.Delete:
                DeleteRequested?.Invoke(
                    this, new FileDeleteModel(_activePane, ActivePane.SelectedPaths, IsPermanent: true));
                return true;
            case Keys.Control | Keys.C:
                CopyRequested?.Invoke(this, Selection);
                return true;
            case Keys.Control | Keys.X:
                CutRequested?.Invoke(this, Selection);
                return true;
            case Keys.Control | Keys.V:
                PasteRequested?.Invoke(this, _activePane);
                return true;
            case Keys.Control | Keys.Shift | Keys.C:
                CopyPathRequested?.Invoke(this, Selection);
                return true;
            case Keys.Control | Keys.A:
                ActivePane.SelectAll();
                return true;
            case Keys.Control | Keys.Shift | Keys.N:
                NewFolderRequested?.Invoke(this, _activePane);
                return true;
            case Keys.Apps:
            case Keys.Shift | Keys.F10:
                ShowContextMenu(ActivePane, ActivePane.MenuPoint());
                return true;
            case Keys.Alt | Keys.Enter when ActivePane.SelectedPaths.Count > 0:
                ShellContextMenu.Run(this, ActivePane.SelectedPaths, PropertiesVerb);
                return true;
            case Keys.Tab when _isTwoPanes:
                PaneOf(_activePane == 0 ? 1 : 0).FocusList();
                return true;
            default:
                return false;
        }
    }

    private FilePathsModel Selection => new(_activePane, ActivePane.SelectedPaths);

    private FilePaneControl PaneOf(int pane) => pane == 1 ? RightPane : LeftPane;

    private void ChooseTab(int step)
    {
        int count = _tabCounts[_activePane];

        if (count > 1)
        {
            ChooseTabAt((_shownTabs[_activePane] + step + count) % count);
        }
    }

    // A tab of the pane in use, by its place: marked here, then the presenter shows its folder
    private void ChooseTabAt(int index)
    {
        if (index == _shownTabs[_activePane] || index < 0 || index >= _tabCounts[_activePane])
        {
            return;
        }

        _shownTabs[_activePane] = index;
        ActivePane.MarkTab(index);
        TabChosen?.Invoke(this, new FileTabModel(_activePane, index));
    }

    private void ShowTitle()
    {
        string folder = ActivePane.Folder;

        Text = folder.Length > 0 ? $"{FileAddress.TitleOf(folder)} - File explorer" : "File explorer";
    }

    private void ShowActiveMarks()
    {
        LeftPane.IsActive = _isTwoPanes && _activePane == 0;
        RightPane.IsActive = _isTwoPanes && _activePane == 1;
    }

    private void SplitPanesInHalves()
    {
        if (PanesSplit.Width > PanesSplit.Panel1MinSize + PanesSplit.Panel2MinSize)
        {
            PanesSplit.SplitterDistance = PanesSplit.Width / 2;
        }
    }

    private void ShowImage(byte[] bytes)
    {
        try
        {
            using var stream = new MemoryStream(bytes);
            using var loaded = Image.FromStream(stream);

            // A copy, since an image read from a stream needs the stream for as long as it lives
            PreviewImage.Image = new Bitmap(loaded);
            PreviewImage.Visible = true;
        }
        catch (Exception exception) when (exception is ArgumentException or OutOfMemoryException)
        {
            PreviewSummary.Text += " · it can't be shown";
        }
    }

    private static TreeNode FolderNode(string path, string title, int image)
    {
        var node = new TreeNode(title, image, image) { Tag = path, ToolTipText = path };

        // Opened, it asks for its folders
        node.Nodes.Add(new TreeNode("…") { Tag = Placeholder });

        return node;
    }

    /// <summary>The tree node selected, by its folder; for the tests.</summary>
    internal string? TreeSelection => NavTree.SelectedNode?.Tag as string;

    // The tree follows the folder of the pane in use, as Windows Explorer's: its drive opened down to it, selected.
    // A favorite clicked stays selected while it's the folder shown.
    private void RevealInTree()
    {
        string folder = ActivePane.Folder;

        if (MainSplit.Panel1Collapsed
            || folder.Length == 0
            || (NavTree.SelectedNode?.Tag is string selected && FileAddress.AreSame(selected, folder)))
        {
            _revealedFolder = null;

            return;
        }

        _revealedFolder = folder;
        ContinueReveal();
    }

    // Goes down from the drive; a folder whose subfolders aren't read yet is opened, which asks for them, and
    // ShowSubfolders comes back here. A folder the tree doesn't list (hidden) leaves the deepest one selected.
    private void ContinueReveal()
    {
        if (_revealedFolder is not string target)
        {
            return;
        }

        TreeNode? node = _drivesNode.Nodes.Cast<TreeNode>()
            .FirstOrDefault(drive => drive.Tag is string root && FileAddress.IsInside(target, root));

        while (node is { Tag: string path })
        {
            if (FileAddress.AreSame(path, target))
            {
                break;
            }

            if (IsWaiting(node, path))
            {
                node.Expand();

                return;
            }

            TreeNode? inner = node.Nodes.Cast<TreeNode>()
                .FirstOrDefault(child => child.Tag is string childPath && FileAddress.IsInside(target, childPath));

            if (inner is null)
            {
                break;
            }

            node.Expand();
            node = inner;
        }

        _revealedFolder = null;

        if (node is not null)
        {
            NavTree.SelectedNode = node;
            node.EnsureVisible();
        }
    }

    private static bool IsWaiting(TreeNode node, string folder) =>
        node.Tag is string path
        && FileAddress.AreSame(path, folder)
        && node.Nodes.Count == 1
        && node.Nodes[0].Tag == Placeholder;

    private static IEnumerable<TreeNode> NodesOf(TreeNodeCollection nodes)
    {
        foreach (TreeNode node in nodes)
        {
            yield return node;

            foreach (TreeNode inner in NodesOf(node.Nodes))
            {
                yield return inner;
            }
        }
    }

    // The folder of a tree node under a point of the screen, for a drop on it
    private string? TreeFolderAt(Point screen) => NavTree.GetNodeAt(NavTree.PointToClient(screen))?.Tag as string;

    private void ShowContextMenu(FilePaneControl pane, Point screen)
    {
        IReadOnlyList<string> paths = pane.SelectedPaths;

        if (paths.Count == 0)
        {
            BackgroundMenu.Show(screen);

            return;
        }

        ShowItemMenu(paths, pane.Pane, pane.AreAllFolders(paths), isFromTree: false, screen);
    }

    // Our menu, quick to show; with Shift, Windows' at once, as Windows 11 does
    private void ShowItemMenu(
        IReadOnlyList<string> paths, int pane, bool areFolders, bool isFromTree, Point screen)
    {
        _menuPaths = paths;
        _menuPane = pane;
        _isMenuFromTree = isFromTree;
        _menuPoint = screen;

        if ((ModifierKeys & Keys.Shift) != 0)
        {
            ShowShellMenu();

            return;
        }

        PrepareItemMenu(paths, areFolders, isFromTree);
        ItemMenu.Show(screen);
    }

    /// <summary>Shows the item menu's commands that apply to these files; for the tests.</summary>
    internal void PrepareItemMenu(IReadOnlyList<string> paths, bool areFolders, bool isFromTree)
    {
        bool isOne = paths.Count == 1;
        bool isFavorite = isOne && _favorites.Any(favorite => FileAddress.AreSame(favorite, paths[0]));

        _menuPaths = paths;

        OpenInTabItem.Visible = areFolders;
        OpenInCodeItem.Visible = _hasCode;
        ItemSizesItem.Visible = isOne && areFolders;
        OpenInPowerShellItem.Visible = isOne && areFolders;
        OpenInGitBashItem.Visible = isOne && areFolders && _hasGitBash;
        RenameItem.Visible = isOne && !isFromTree;
        DeleteItem.Visible = !isFromTree;
        AddFavoriteItemsItem.Visible = isOne && areFolders && !isFavorite;
        RemoveFavoriteItem.Visible = isFavorite;
        SevenZipItem.Visible = _sevenZip is not null;
        ForgetSevenZipMenu();
        PrepareWinMerge(paths);
    }

    // Two or three are compared; one is compared to the left side chosen before, or alone (WinMerge asks for the other)
    private void PrepareWinMerge(IReadOnlyList<string> paths)
    {
        bool isOne = paths.Count == 1;
        string? left = isOne && _winMergeLeft is string chosen && !FileAddress.AreSame(chosen, paths[0])
            ? chosen
            : null;

        WinMergeItem.Visible = _hasWinMerge && paths.Count is >= 1 and <= 3;
        WinMergeCompareItem.Text = !isOne ? "&Compare"
            : left is not null ? $"&Compare to {FileAddress.TitleOf(left).Replace("&", "&&", StringComparison.Ordinal)}"
            : "&Compare...";
        WinMergeLeftItem.Visible = isOne;
        WinMergeLeftItem.Text = _winMergeLeft is null ? "Select &left side" : "Re-select &left side";
    }

    /// <summary>The WinMerge submenu's commands shown, by their text; for the tests.</summary>
    internal IReadOnlyList<string> WinMergeTexts =>
    [
        .. WinMergeItem.DropDownItems.OfType<ToolStripMenuItem>().Where(item => item.Available)
            .Select(item => item.Text ?? ""),
    ];

    /// <summary>The 7-Zip submenu's text color; for the tests.</summary>
    internal Color SevenZipTextColor => SevenZipItem.DropDown.ForeColor;

    /// <summary>Fills the 7-Zip submenu for the item menu's files, as opening it does; for the tests.</summary>
    internal IReadOnlyList<string> OpenSevenZipMenu()
    {
        FillSevenZipMenu();

        return
        [
            .. SevenZipItem.DropDownItems.OfType<ToolStripMenuItem>()
                .Where(item => item.Available)
                .Select(item => item.Text ?? ""),
        ];
    }

    // The 7-Zip submenu as 7-Zip makes it for these files; its own submenu's items, as it puts them in one
    private void FillSevenZipMenu()
    {
        if (_sevenZipMenu is not null || _sevenZip is not Guid clsid)
        {
            return;
        }

        _sevenZipMenu = ShellMenuExtension.Create(Handle, clsid, _menuPaths);
        IReadOnlyList<ShellMenuEntry> entries = _sevenZipMenu?.Entries ?? [];

        if (entries is [{ Children.Count: > 0 } only])
        {
            entries = only.Children;
        }

        SevenZipItem.DropDown.SuspendLayout();

        foreach (ShellMenuEntry entry in entries)
        {
            SevenZipItem.DropDownItems.Add(ItemOf(entry));
        }

        SevenZipWaitItem.Text = "Nothing for these";
        SevenZipWaitItem.Visible = SevenZipItem.DropDownItems.Count == 1;
        SevenZipItem.DropDown.ResumeLayout();
    }

    private ToolStripItem ItemOf(ShellMenuEntry entry)
    {
        if (entry.IsSeparator)
        {
            return new ToolStripSeparator();
        }

        var item = new ToolStripMenuItem(entry.Text) { Enabled = entry.IsEnabled, Checked = entry.IsChecked };

        if (entry.Children.Count > 0)
        {
            item.DropDownItems.AddRange([.. entry.Children.Select(ItemOf)]);
            DarkToolStrips.Apply(_isDark, item.DropDown);
        }
        else if (entry.Offset is uint offset)
        {
            // Made at run time, from 7-Zip's menu: no designer to wire it
            item.Tag = offset;
            item.Click += SevenZipCommand_Click;
        }

        return item;
    }

    // The items read for the menu shown before, and 7-Zip's menu itself
    private void ForgetSevenZipMenu()
    {
        foreach (ToolStripItem item in SevenZipItem.DropDownItems.Cast<ToolStripItem>().ToList())
        {
            if (item != SevenZipWaitItem)
            {
                SevenZipItem.DropDownItems.Remove(item);
                item.Dispose();
            }
        }

        SevenZipWaitItem.Text = "...";
        SevenZipWaitItem.Visible = true;
        _sevenZipMenu?.Dispose();
        _sevenZipMenu = null;
    }

    /// <summary>The item menu's commands shown, by their text; for the tests.</summary>
    internal IReadOnlyList<string> ItemMenuTexts =>
    [
        .. ItemMenu.Items.OfType<ToolStripMenuItem>().Where(item => item.Available).Select(item => item.Text ?? ""),
    ];

    // Windows' own menu for the item menu's files; Rename is done in the list
    private void ShowShellMenu()
    {
        bool isExtended = (ModifierKeys & Keys.Shift) != 0;
        string? verb = ShellContextMenu.Show(this, _menuPaths, _menuPoint, isExtended);

        if (verb == ShellContextMenu.RenameVerb && !_isMenuFromTree)
        {
            PaneOf(_menuPane).StartRenameFocused();
        }
    }

    private void ApplyColors()
    {
        Color back = _isDark ? DarkColorTable.Background : SystemColors.Control;
        Color box = DarkColorTable.BoxOf(_isDark);
        Color text = _isDark ? DarkColorTable.Text : SystemColors.ControlText;

        BackColor = back;
        ForeColor = text;

        DarkToolStrips.Apply(
            _isDark,
            Tools,
            StatusBar,
            LeftPane.Tabs,
            RightPane.Tabs,
            ViewMenu.DropDown,
            RecentMenu.DropDown,
            BackgroundMenu,
            ItemMenu,
            SevenZipItem.DropDown,
            WinMergeItem.DropDown);

        NavTree.BackColor = box;
        NavTree.ForeColor = text;
        MainSplit.BackColor = back;
        ContentSplit.BackColor = back;
        PanesSplit.BackColor = back;
        LeftPane.ApplyColors(_isDark);
        RightPane.ApplyColors(_isDark);
        PreviewPanel.BackColor = box;
        PreviewSummary.BackColor = box;
        PreviewSummary.ForeColor = text;
        PreviewImage.BackColor = box;
        PreviewCode.IsDark = _isDark;
        PreviewPage.IsDark = _isDark;
        ThemeButton.Text = _isDark ? "&Light" : "&Dark";
        ThemeButton.ToolTipText = _isDark ? "Show the window in light colors" : "Show the window in dark colors";
        _toolbarIcons.Set(ThemeButton, _isDark ? ToolbarGlyphs.Sun : ToolbarGlyphs.Moon);

        // Some of a theme's icons have light versions
        if (_icons.ShowTheme(_icons.Theme, !_isDark))
        {
            RefreshIcons();
        }
    }

    private void ApplyWindowTheme()
    {
        DarkMode.UseDarkTitleBar(Handle, _isDark);
        DarkMode.UseDarkScrollBars(NavTree.Handle, _isDark);
        DarkMode.UseDarkScrollBars(PreviewCode.Handle, _isDark);
        DarkMode.UseDarkScrollBars(PreviewPage.Handle, _isDark);
    }

    // The icons drawn at the monitor's scaling and the zoom
    private void FollowDpi(int dpi)
    {
        ShowProgramIcons(dpi);
        _icons.Resize((int)Math.Round(16f * dpi / 96 * _zoom / 100));
        RefreshIcons();
    }

    // Code's, WinMerge's and 7-Zip's own icons beside their items, at the menu's size for the monitor
    private void ShowProgramIcons(int dpi)
    {
        FreeProgramIcons();
        int size = DpiFollower.Scaled(16, dpi);

        foreach ((ToolStripMenuItem[] items, string? program) in _programs)
        {
            using Icon? icon = program is null ? null : Icon.ExtractIcon(program, 0, size);
            Bitmap? picture = icon?.ToBitmap();

            if (picture is not null)
            {
                _programIcons.Add(picture);
            }

            foreach (ToolStripMenuItem item in items)
            {
                item.ImageScaling = ToolStripItemImageScaling.None;
                item.Image = picture;
            }
        }
    }

    private void FreeProgramIcons()
    {
        foreach (ToolStripMenuItem item in _programs.SelectMany(program => program.Items))
        {
            item.Image = null;
        }

        _programIcons.ForEach(picture => picture.Dispose());
        _programIcons.Clear();
    }

    // The lists and the tree's nodes take their icons again, as made now
    private void RefreshIcons()
    {
        LeftPane.RefreshIcons();
        RightPane.RefreshIcons();

        foreach (TreeNode node in NodesOf(NavTree.Nodes))
        {
            ShowIconOf(node);
        }
    }

    private void ShowIconOf(TreeNode node)
    {
        if (node.Tag is string path)
        {
            node.ImageIndex = node.SelectedImageIndex = node.Parent == _drivesNode
                ? _icons.IndexOfDrive(path)
                : _icons.IndexOfFolder(path, node.IsExpanded);
        }
    }

    private void FileExplorerForm_Load(object? sender, EventArgs e) => ApplyWindowTheme();

    private void FileExplorerForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;

        WindowClosing?.Invoke(
            this,
            new FileExplorerClosingModel(new FileExplorerWindowModel(
                bounds.Width, bounds.Height, WindowState == FormWindowState.Maximized)));
    }

    private void PanesSplit_SizeChanged(object? sender, EventArgs e)
    {
        if (_isTwoPanes)
        {
            SplitPanesInHalves();
        }
    }

    private void Pane_PaneEntered(object? sender, EventArgs e)
    {
        if (sender is FilePaneControl pane && pane.Pane != _activePane)
        {
            PaneActivated?.Invoke(this, pane.Pane);
        }
    }

    private void Pane_NavigateRequested(object? sender, FileAddressModel e) => NavigateRequested?.Invoke(this, e);

    private void Pane_OpenRequested(object? sender, FilePathsModel e) => OpenRequested?.Invoke(this, e);

    private void Pane_SelectionChanged(object? sender, FilePathsModel e) => SelectionChanged?.Invoke(this, e);

    private void Pane_SortRequested(object? sender, FileSortRequestModel e) => SortRequested?.Invoke(this, e);

    private void Pane_RenameRequested(object? sender, FileRenameModel e) => RenameRequested?.Invoke(this, e);

    private void Pane_FilesDropped(object? sender, FileDropModel e) => FilesDropped?.Invoke(this, e);

    private void Pane_TabChosen(object? sender, FileTabModel e)
    {
        _shownTabs[e.Pane] = e.Tab;
        TabChosen?.Invoke(this, e);
    }

    // The tab shown stays shown, wherever it went
    private void Pane_TabMoved(object? sender, FileTabMoveModel e)
    {
        int shown = _shownTabs[e.Pane];

        if (shown == e.From)
        {
            _shownTabs[e.Pane] = e.To;
        }
        else if (e.From < shown && shown <= e.To)
        {
            _shownTabs[e.Pane] = shown - 1;
        }
        else if (e.To <= shown && shown < e.From)
        {
            _shownTabs[e.Pane] = shown + 1;
        }

        TabMoved?.Invoke(this, e);
    }

    private void RecentClearItem_Click(object? sender, EventArgs e) => RecentCleared?.Invoke(this, EventArgs.Empty);

    private void ZoomInItem_Click(object? sender, EventArgs e) => ZoomRequested?.Invoke(this, NoteZoomStep.In);

    private void ZoomOutItem_Click(object? sender, EventArgs e) => ZoomRequested?.Invoke(this, NoteZoomStep.Out);

    private void ResetZoomItem_Click(object? sender, EventArgs e) => ZoomRequested?.Invoke(this, NoteZoomStep.Reset);

    private void Pane_ZoomWheeled(object? sender, int e) => ZoomByWheel(e);

    // Ctrl and the wheel over the tree zoom too; it doesn't scroll then
    private void NavTree_MouseWheel(object? sender, MouseEventArgs e)
    {
        if ((ModifierKeys & Keys.Control) != 0)
        {
            if (e is HandledMouseEventArgs handled)
            {
                handled.Handled = true;
            }

            ZoomByWheel(e.Delta);
        }
    }

    // A step a notch; a touchpad sends a notch in small parts
    private void ZoomByWheel(int delta)
    {
        _zoomWheel += delta;

        while (Math.Abs(_zoomWheel) >= 120)
        {
            ZoomRequested?.Invoke(this, _zoomWheel > 0 ? NoteZoomStep.In : NoteZoomStep.Out);
            _zoomWheel -= Math.Sign(_zoomWheel) * 120;
        }
    }

    // Made from the list each time it changes, so wired here
    private void RecentItem_Click(object? sender, EventArgs e)
    {
        if (sender is ToolStripMenuItem { Tag: string folder })
        {
            NavigateRequested?.Invoke(this, new FileAddressModel(_activePane, folder));
        }
    }

    private void Pane_TabCloseRequested(object? sender, FileTabModel e) => TabCloseRequested?.Invoke(this, e);

    private void Pane_TabDuplicateRequested(object? sender, FileTabModel e) => TabDuplicateRequested?.Invoke(this, e);

    private void Pane_CopyPathRequested(object? sender, FilePathsModel e) => CopyPathRequested?.Invoke(this, e);

    private void Pane_FavoriteAdded(object? sender, string e) => FavoriteAdded?.Invoke(this, e);

    private void Pane_FavoriteRemoved(object? sender, string e) => FavoriteRemoved?.Invoke(this, e);

    private void Pane_NewTabRequested(object? sender, int e) => NewTabRequested?.Invoke(this, e);

    private void Pane_SubfoldersRequested(object? sender, string e) => SubfoldersRequested?.Invoke(this, e);

    private void Pane_ContextMenuRequested(object? sender, Point e)
    {
        if (sender is FilePaneControl pane)
        {
            ShowContextMenu(pane, e);
        }
    }

    private void BackButton_Click(object? sender, EventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);

    private void ForwardButton_Click(object? sender, EventArgs e) => ForwardRequested?.Invoke(this, EventArgs.Empty);

    private void UpButton_Click(object? sender, EventArgs e) => UpRequested?.Invoke(this, EventArgs.Empty);

    private void RefreshButton_Click(object? sender, EventArgs e) => RefreshRequested?.Invoke(this, EventArgs.Empty);

    private void NewFolderButton_Click(object? sender, EventArgs e) => NewFolderRequested?.Invoke(this, _activePane);

    private void CopyToOtherButton_Click(object? sender, EventArgs e) =>
        CopyToOtherPaneRequested?.Invoke(this, Selection);

    private void MoveToOtherButton_Click(object? sender, EventArgs e) =>
        MoveToOtherPaneRequested?.Invoke(this, Selection);

    private void TwoPanesItem_Click(object? sender, EventArgs e) => TwoPanesToggled?.Invoke(this, EventArgs.Empty);

    private void PreviewItem_Click(object? sender, EventArgs e) => PreviewToggled?.Invoke(this, EventArgs.Empty);

    private void HiddenItem_Click(object? sender, EventArgs e) => HiddenToggled?.Invoke(this, EventArgs.Empty);

    private void TreeItem_Click(object? sender, EventArgs e) => TreeToggled?.Invoke(this, EventArgs.Empty);

    private void WindowsIconsItem_Click(object? sender, EventArgs e) =>
        IconStyleChosen?.Invoke(this, FileIconStyle.Windows);

    private void MaterialIconsItem_Click(object? sender, EventArgs e) =>
        IconStyleChosen?.Invoke(this, FileIconStyle.Material);

    private void ThemeButton_Click(object? sender, EventArgs e) => ThemeToggled?.Invoke(this, EventArgs.Empty);

    private void AddFavoriteItem_Click(object? sender, EventArgs e) => FavoriteAdded?.Invoke(this, ActivePane.Folder);

    private void RemoveFavoriteItem_Click(object? sender, EventArgs e) => FavoriteRemoved?.Invoke(this, _menuPaths[0]);

    private FilePathsModel MenuSelection => new(_menuPane, _menuPaths);

    // A folder of the tree is gone to, files of a list opened as Enter does
    private void OpenItem_Click(object? sender, EventArgs e)
    {
        if (_isMenuFromTree)
        {
            NavigateRequested?.Invoke(this, new FileAddressModel(_menuPane, _menuPaths[0]));
        }
        else
        {
            OpenRequested?.Invoke(this, MenuSelection);
        }
    }

    private void OpenInTabItem_Click(object? sender, EventArgs e)
    {
        foreach (string folder in _menuPaths)
        {
            NavigateRequested?.Invoke(this, new FileAddressModel(_menuPane, folder, InNewTab: true));
        }
    }

    private void CutItem_Click(object? sender, EventArgs e) => CutRequested?.Invoke(this, MenuSelection);

    private void CopyItem_Click(object? sender, EventArgs e) => CopyRequested?.Invoke(this, MenuSelection);

    private void RenameItem_Click(object? sender, EventArgs e) => PaneOf(_menuPane).StartRenameFocused();

    private void DeleteItem_Click(object? sender, EventArgs e) =>
        DeleteRequested?.Invoke(this, new FileDeleteModel(_menuPane, _menuPaths));

    private void ItemSizesItem_Click(object? sender, EventArgs e) =>
        FolderSizesRequested?.Invoke(this, _menuPaths[0]);

    private void FolderSizesItem_Click(object? sender, EventArgs e) =>
        FolderSizesRequested?.Invoke(this, ActivePane.Folder);

    private void CopyPathsItem_Click(object? sender, EventArgs e) => CopyPathRequested?.Invoke(this, MenuSelection);

    private void AddFavoriteItemsItem_Click(object? sender, EventArgs e) => FavoriteAdded?.Invoke(this, _menuPaths[0]);

    private void ShowItemsInExplorerItem_Click(object? sender, EventArgs e) =>
        ShowInExplorerRequested?.Invoke(this, MenuSelection);

    private void PropertiesItem_Click(object? sender, EventArgs e) =>
        ShellContextMenu.Run(this, _menuPaths, PropertiesVerb);

    // Once this menu has closed, or Windows' would open over it
    private void MoreOptionsItem_Click(object? sender, EventArgs e) => BeginInvoke(ShowShellMenu);

    private void PasteItem_Click(object? sender, EventArgs e) => PasteRequested?.Invoke(this, _activePane);

    // The folder's path: nothing is selected when this menu shows
    private void CopyPathItem_Click(object? sender, EventArgs e) =>
        CopyPathRequested?.Invoke(this, new FilePathsModel(_activePane, []));

    private void ShowInExplorerItem_Click(object? sender, EventArgs e) =>
        ShowInExplorerRequested?.Invoke(this, new FilePathsModel(_activePane, []));

    private void OpenFolderInCodeItem_Click(object? sender, EventArgs e) =>
        OpenInCodeRequested?.Invoke(this, new FilePathsModel(_activePane, []));

    private void OpenInCodeItem_Click(object? sender, EventArgs e) => OpenInCodeRequested?.Invoke(this, MenuSelection);

    private void OpenInPowerShellItem_Click(object? sender, EventArgs e) =>
        TerminalRequested?.Invoke(this, new FileTerminalRequestModel(_menuPane, _menuPaths, FileTerminal.PowerShell));

    private void OpenInGitBashItem_Click(object? sender, EventArgs e) =>
        TerminalRequested?.Invoke(this, new FileTerminalRequestModel(_menuPane, _menuPaths, FileTerminal.GitBash));

    private void OpenFolderInPowerShellItem_Click(object? sender, EventArgs e) =>
        TerminalRequested?.Invoke(this, new FileTerminalRequestModel(_activePane, [], FileTerminal.PowerShell));

    private void OpenFolderInGitBashItem_Click(object? sender, EventArgs e) =>
        TerminalRequested?.Invoke(this, new FileTerminalRequestModel(_activePane, [], FileTerminal.GitBash));

    private void WinMergeCompareItem_Click(object? sender, EventArgs e) =>
        WinMergeCompareRequested?.Invoke(this, MenuSelection);

    private void WinMergeLeftItem_Click(object? sender, EventArgs e) => WinMergeLeftChosen?.Invoke(this, MenuSelection);

    private void SevenZipItem_DropDownOpening(object? sender, EventArgs e) => FillSevenZipMenu();

    // Once the menu has closed, so a window 7-Zip opens comes in front
    private void SevenZipCommand_Click(object? sender, EventArgs e)
    {
        if (sender is ToolStripMenuItem { Tag: uint offset } && _sevenZipMenu is { } menu)
        {
            BeginInvoke(() => menu.Run(this, offset));
        }
    }

    private void BackgroundMenu_Opening(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        PasteItem.Enabled = Clipboard.ContainsFileDropList();
        OpenFolderInCodeItem.Visible = _hasCode;
        OpenFolderInGitBashItem.Visible = _hasGitBash;
    }

    // A theme's folders have an open icon
    private void NavTree_AfterExpandOrCollapse(object? sender, TreeViewEventArgs e)
    {
        if (_icons.Theme is not null && e.Node is TreeNode node)
        {
            ShowIconOf(node);
        }
    }

    private void NavTree_BeforeExpand(object? sender, TreeViewCancelEventArgs e)
    {
        if (e.Node?.Tag is string folder && IsWaiting(e.Node, folder))
        {
            SubfoldersRequested?.Invoke(this, folder);
        }
    }

    // Left goes there, middle opens a tab, right shows the item menu (with Shift, Windows Explorer's)
    private void NavTree_NodeMouseClick(object? sender, TreeNodeMouseClickEventArgs e)
    {
        if (e.Node is not TreeNode node || node.Tag is not string folder)
        {
            return;
        }

        if (e.Button == MouseButtons.Left)
        {
            NavigateRequested?.Invoke(this, new FileAddressModel(_activePane, folder));
        }
        else if (e.Button == MouseButtons.Middle)
        {
            NavigateRequested?.Invoke(this, new FileAddressModel(_activePane, folder, InNewTab: true));
        }
        else if (e.Button == MouseButtons.Right)
        {
            ShowItemMenu([folder], _activePane, areFolders: true, isFromTree: true, NavTree.PointToScreen(e.Location));
        }
    }

    private void NavTree_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && NavTree.SelectedNode?.Tag is string folder)
        {
            e.SuppressKeyPress = true;
            NavigateRequested?.Invoke(this, new FileAddressModel(_activePane, folder, e.Control));
        }
    }

    private void NavTree_DragOver(object? sender, DragEventArgs e)
    {
        e.Effect = DragDropEffects.None;

        if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths
            && TreeFolderAt(new Point(e.X, e.Y)) is string folder)
        {
            FileDropEffect effect = FileDrops.EffectOf(paths, folder, (e.KeyState & 8) != 0, (e.KeyState & 4) != 0);

            if (FileDrops.CanDrop(paths, folder, effect))
            {
                e.Effect = effect == FileDropEffect.Move ? DragDropEffects.Move : DragDropEffects.Copy;
            }
        }
    }

    private void NavTree_DragDrop(object? sender, DragEventArgs e)
    {
        if (e.Effect != DragDropEffects.None
            && e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths
            && TreeFolderAt(new Point(e.X, e.Y)) is string folder)
        {
            var drop = new FileDropModel(_activePane, paths, folder, (e.KeyState & 8) != 0, (e.KeyState & 4) != 0);
            BeginInvoke(() => FilesDropped?.Invoke(this, drop));
        }
    }
}
