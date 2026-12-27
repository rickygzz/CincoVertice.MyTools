namespace CincoVertice.MyTools.Ui.Win.FileExplorer;

partial class FileExplorerForm
{
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        if (disposing)
        {
            PreviewImage.Image?.Dispose();
            _icons.Dispose();
            _sevenZipMenu?.Dispose();
            _treeFont?.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        Tools = new ToolStrip();
        BackButton = new ToolStripButton();
        ForwardButton = new ToolStripButton();
        UpButton = new ToolStripButton();
        RecentMenu = new ToolStripDropDownButton();
        RecentSeparator = new ToolStripSeparator();
        RecentClearItem = new ToolStripMenuItem();
        RefreshButton = new ToolStripButton();
        NavigationSeparator = new ToolStripSeparator();
        NewFolderButton = new ToolStripButton();
        FilesSeparator = new ToolStripSeparator();
        CopyToOtherButton = new ToolStripButton();
        MoveToOtherButton = new ToolStripButton();
        ViewMenu = new ToolStripDropDownButton();
        TwoPanesItem = new ToolStripMenuItem();
        PreviewItem = new ToolStripMenuItem();
        HiddenItem = new ToolStripMenuItem();
        TreeItem = new ToolStripMenuItem();
        ViewSeparator = new ToolStripSeparator();
        IconsSeparator = new ToolStripSeparator();
        WindowsIconsItem = new ToolStripMenuItem();
        MaterialIconsItem = new ToolStripMenuItem();
        ZoomSeparator = new ToolStripSeparator();
        ZoomInItem = new ToolStripMenuItem();
        ZoomOutItem = new ToolStripMenuItem();
        ResetZoomItem = new ToolStripMenuItem();
        AddFavoriteItem = new ToolStripMenuItem();
        ThemeButton = new ToolStripButton();
        MainSplit = new SplitContainer();
        NavTree = new TreeView();
        ContentSplit = new SplitContainer();
        PanesSplit = new SplitContainer();
        LeftPane = new FilePaneControl();
        RightPane = new FilePaneControl();
        PreviewPanel = new Panel();
        PreviewCode = new CincoVertice.Common.Ui.Win.Controls.Rtf.CodeTextControl();
        PreviewPage = new Help.MarkdownPreviewControl();
        PreviewImage = new PictureBox();
        PreviewSummary = new Label();
        StatusBar = new StatusStrip();
        StatusLabel = new ToolStripStatusLabel();
        BackgroundMenu = new ContextMenuStrip(components);
        NewFolderItem = new ToolStripMenuItem();
        PasteItem = new ToolStripMenuItem();
        BackgroundSeparator = new ToolStripSeparator();
        RefreshItem = new ToolStripMenuItem();
        CopyPathItem = new ToolStripMenuItem();
        ShowInExplorerItem = new ToolStripMenuItem();
        AddFavoriteMenuItem = new ToolStripMenuItem();
        ItemMenu = new ContextMenuStrip(components);
        RemoveFavoriteItem = new ToolStripMenuItem();
        OpenItem = new ToolStripMenuItem();
        OpenInTabItem = new ToolStripMenuItem();
        ItemSeparator = new ToolStripSeparator();
        CutItem = new ToolStripMenuItem();
        CopyItem = new ToolStripMenuItem();
        RenameItem = new ToolStripMenuItem();
        DeleteItem = new ToolStripMenuItem();
        ItemPlacesSeparator = new ToolStripSeparator();
        CopyPathsItem = new ToolStripMenuItem();
        FolderSizesItem = new ToolStripMenuItem();
        ItemSizesItem = new ToolStripMenuItem();
        ViewSizesItem = new ToolStripMenuItem();
        AddFavoriteItemsItem = new ToolStripMenuItem();
        ShowItemsInExplorerItem = new ToolStripMenuItem();
        OpenInCodeItem = new ToolStripMenuItem();
        OpenInPowerShellItem = new ToolStripMenuItem();
        OpenInGitBashItem = new ToolStripMenuItem();
        SevenZipItem = new ToolStripMenuItem();
        SevenZipWaitItem = new ToolStripMenuItem();
        WinMergeItem = new ToolStripMenuItem();
        WinMergeCompareItem = new ToolStripMenuItem();
        WinMergeLeftItem = new ToolStripMenuItem();
        OpenFolderInCodeItem = new ToolStripMenuItem();
        OpenFolderInPowerShellItem = new ToolStripMenuItem();
        OpenFolderInGitBashItem = new ToolStripMenuItem();
        PropertiesItem = new ToolStripMenuItem();
        MoreOptionsSeparator = new ToolStripSeparator();
        MoreOptionsItem = new ToolStripMenuItem();
        Tools.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)MainSplit).BeginInit();
        MainSplit.Panel1.SuspendLayout();
        MainSplit.Panel2.SuspendLayout();
        MainSplit.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)ContentSplit).BeginInit();
        ContentSplit.Panel1.SuspendLayout();
        ContentSplit.Panel2.SuspendLayout();
        ContentSplit.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)PanesSplit).BeginInit();
        PanesSplit.Panel1.SuspendLayout();
        PanesSplit.Panel2.SuspendLayout();
        PanesSplit.SuspendLayout();
        PreviewPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)PreviewImage).BeginInit();
        StatusBar.SuspendLayout();
        BackgroundMenu.SuspendLayout();
        ItemMenu.SuspendLayout();
        SuspendLayout();
        //
        // Tools
        //
        Tools.GripStyle = ToolStripGripStyle.Hidden;
        Tools.Items.AddRange(new ToolStripItem[] { BackButton, ForwardButton, UpButton, RecentMenu, RefreshButton, NavigationSeparator, NewFolderButton, FilesSeparator, CopyToOtherButton, MoveToOtherButton, ViewMenu, ThemeButton });
        Tools.Location = new Point(0, 0);
        Tools.Name = "Tools";
        Tools.Size = new Size(1000, 25);
        Tools.TabIndex = 0;
        //
        // BackButton
        //
        BackButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        BackButton.Name = "BackButton";
        BackButton.Text = "← Back";
        BackButton.ToolTipText = "Back (Alt+Left)";
        BackButton.Click += BackButton_Click;
        //
        // ForwardButton
        //
        ForwardButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ForwardButton.Name = "ForwardButton";
        ForwardButton.Text = "Forward →";
        ForwardButton.ToolTipText = "Forward (Alt+Right)";
        ForwardButton.Click += ForwardButton_Click;
        //
        // UpButton
        //
        UpButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        UpButton.Name = "UpButton";
        UpButton.Text = "↑ Up";
        UpButton.ToolTipText = "The folder above (Alt+Up or Backspace)";
        UpButton.Click += UpButton_Click;
        //
        // RecentMenu
        //
        RecentMenu.DisplayStyle = ToolStripItemDisplayStyle.Text;
        RecentMenu.DropDownItems.AddRange(new ToolStripItem[] { RecentSeparator, RecentClearItem });
        RecentMenu.Name = "RecentMenu";
        RecentMenu.Text = "Recent";
        RecentMenu.ToolTipText = "The folders shown lately";
        //
        // RecentSeparator
        //
        RecentSeparator.Name = "RecentSeparator";
        //
        // RecentClearItem
        //
        RecentClearItem.Name = "RecentClearItem";
        RecentClearItem.Text = "&Clear the list";
        RecentClearItem.Click += RecentClearItem_Click;
        //
        // RefreshButton
        //
        RefreshButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        RefreshButton.Name = "RefreshButton";
        RefreshButton.Text = "Refresh";
        RefreshButton.ToolTipText = "Read the folder again (F5)";
        RefreshButton.Click += RefreshButton_Click;
        //
        // NavigationSeparator
        //
        NavigationSeparator.Name = "NavigationSeparator";
        //
        // NewFolderButton
        //
        NewFolderButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        NewFolderButton.Name = "NewFolderButton";
        NewFolderButton.Text = "New folder";
        NewFolderButton.ToolTipText = "A new folder here, named as you type (Ctrl+Shift+N)";
        NewFolderButton.Click += NewFolderButton_Click;
        //
        // FilesSeparator
        //
        FilesSeparator.Name = "FilesSeparator";
        //
        // CopyToOtherButton
        //
        CopyToOtherButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        CopyToOtherButton.Name = "CopyToOtherButton";
        CopyToOtherButton.Text = "Copy to other pane";
        CopyToOtherButton.ToolTipText = "Copy what's selected to the folder the other pane shows (F7)";
        CopyToOtherButton.Click += CopyToOtherButton_Click;
        //
        // MoveToOtherButton
        //
        MoveToOtherButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        MoveToOtherButton.Name = "MoveToOtherButton";
        MoveToOtherButton.Text = "Move to other pane";
        MoveToOtherButton.ToolTipText = "Move what's selected to the folder the other pane shows (F8)";
        MoveToOtherButton.Click += MoveToOtherButton_Click;
        //
        // ViewMenu
        //
        ViewMenu.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ViewMenu.DropDownItems.AddRange(new ToolStripItem[] { TwoPanesItem, PreviewItem, HiddenItem, TreeItem, IconsSeparator, WindowsIconsItem, MaterialIconsItem, ZoomSeparator, ZoomInItem, ZoomOutItem, ResetZoomItem, ViewSeparator, ViewSizesItem, AddFavoriteItem });
        ViewMenu.Name = "ViewMenu";
        ViewMenu.Text = "&View";
        //
        // TwoPanesItem
        //
        TwoPanesItem.Name = "TwoPanesItem";
        TwoPanesItem.ShortcutKeyDisplayString = "F6";
        TwoPanesItem.Text = "&Two panes";
        TwoPanesItem.Click += TwoPanesItem_Click;
        //
        // PreviewItem
        //
        PreviewItem.Name = "PreviewItem";
        PreviewItem.ShortcutKeyDisplayString = "Alt+P";
        PreviewItem.Text = "&Preview";
        PreviewItem.Click += PreviewItem_Click;
        //
        // HiddenItem
        //
        HiddenItem.Name = "HiddenItem";
        HiddenItem.ShortcutKeyDisplayString = "Ctrl+H";
        HiddenItem.Text = "&Hidden files";
        HiddenItem.Click += HiddenItem_Click;
        //
        // TreeItem
        //
        TreeItem.Name = "TreeItem";
        TreeItem.ShortcutKeyDisplayString = "Ctrl+B";
        TreeItem.Text = "Folder &tree";
        TreeItem.Click += TreeItem_Click;
        //
        // IconsSeparator
        //
        IconsSeparator.Name = "IconsSeparator";
        //
        // WindowsIconsItem
        //
        WindowsIconsItem.Checked = true;
        WindowsIconsItem.Name = "WindowsIconsItem";
        WindowsIconsItem.Text = "&Windows icons";
        WindowsIconsItem.ToolTipText = "Each file's icon as Windows Explorer shows it";
        WindowsIconsItem.Click += WindowsIconsItem_Click;
        //
        // MaterialIconsItem
        //
        MaterialIconsItem.Name = "MaterialIconsItem";
        MaterialIconsItem.Text = "&Material icons";
        MaterialIconsItem.ToolTipText = "Icons by name, folders too, as VS Code's Material Icon Theme shows them";
        MaterialIconsItem.Click += MaterialIconsItem_Click;
        //
        // ZoomSeparator
        //
        ZoomSeparator.Name = "ZoomSeparator";
        //
        // ZoomInItem
        //
        ZoomInItem.Name = "ZoomInItem";
        ZoomInItem.ShortcutKeyDisplayString = "Ctrl++";
        ZoomInItem.Text = "Zoom &in";
        ZoomInItem.Click += ZoomInItem_Click;
        //
        // ZoomOutItem
        //
        ZoomOutItem.Name = "ZoomOutItem";
        ZoomOutItem.ShortcutKeyDisplayString = "Ctrl+-";
        ZoomOutItem.Text = "Zoom &out";
        ZoomOutItem.Click += ZoomOutItem_Click;
        //
        // ResetZoomItem
        //
        ResetZoomItem.Enabled = false;
        ResetZoomItem.Name = "ResetZoomItem";
        ResetZoomItem.Text = "&Reset zoom (100%)";
        ResetZoomItem.Click += ResetZoomItem_Click;
        //
        // ViewSeparator
        //
        ViewSeparator.Name = "ViewSeparator";
        //
        // AddFavoriteItem
        //
        AddFavoriteItem.Name = "AddFavoriteItem";
        AddFavoriteItem.ShortcutKeyDisplayString = "Ctrl+D";
        AddFavoriteItem.Text = "&Add this folder to favorites";
        AddFavoriteItem.Click += AddFavoriteItem_Click;
        //
        // ThemeButton
        //
        ThemeButton.Alignment = ToolStripItemAlignment.Right;
        ThemeButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ThemeButton.Name = "ThemeButton";
        ThemeButton.Text = "&Dark";
        ThemeButton.Click += ThemeButton_Click;
        //
        // MainSplit
        //
        MainSplit.Dock = DockStyle.Fill;
        MainSplit.FixedPanel = FixedPanel.Panel1;
        MainSplit.Location = new Point(0, 25);
        MainSplit.Name = "MainSplit";
        //
        // MainSplit.Panel1
        //
        MainSplit.Panel1.Controls.Add(NavTree);
        //
        // MainSplit.Panel2
        //
        MainSplit.Panel2.Controls.Add(ContentSplit);
        MainSplit.Size = new Size(1000, 553);
        MainSplit.SplitterDistance = 220;
        MainSplit.TabIndex = 1;
        //
        // NavTree
        //
        NavTree.AllowDrop = true;
        NavTree.BorderStyle = BorderStyle.None;
        NavTree.Dock = DockStyle.Fill;
        NavTree.FullRowSelect = true;
        NavTree.HideSelection = false;
        NavTree.Location = new Point(0, 0);
        NavTree.Name = "NavTree";
        NavTree.MouseWheel += NavTree_MouseWheel;
        NavTree.ShowLines = false;
        NavTree.Size = new Size(220, 553);
        NavTree.TabIndex = 0;
        NavTree.BeforeExpand += NavTree_BeforeExpand;
        NavTree.AfterExpand += NavTree_AfterExpandOrCollapse;
        NavTree.AfterCollapse += NavTree_AfterExpandOrCollapse;
        NavTree.NodeMouseClick += NavTree_NodeMouseClick;
        NavTree.DragDrop += NavTree_DragDrop;
        NavTree.DragOver += NavTree_DragOver;
        NavTree.KeyDown += NavTree_KeyDown;
        //
        // ContentSplit
        //
        ContentSplit.Dock = DockStyle.Fill;
        ContentSplit.FixedPanel = FixedPanel.Panel2;
        ContentSplit.Location = new Point(0, 0);
        ContentSplit.Name = "ContentSplit";
        //
        // ContentSplit.Panel1
        //
        ContentSplit.Panel1.Controls.Add(PanesSplit);
        //
        // ContentSplit.Panel2
        //
        ContentSplit.Panel2.Controls.Add(PreviewPanel);
        ContentSplit.Panel2Collapsed = true;
        ContentSplit.Size = new Size(776, 553);
        ContentSplit.SplitterDistance = 500;
        ContentSplit.TabIndex = 0;
        //
        // PanesSplit
        //
        PanesSplit.Dock = DockStyle.Fill;
        PanesSplit.Location = new Point(0, 0);
        PanesSplit.Name = "PanesSplit";
        //
        // PanesSplit.Panel1
        //
        PanesSplit.Panel1.Controls.Add(LeftPane);
        //
        // PanesSplit.Panel2
        //
        PanesSplit.Panel2.Controls.Add(RightPane);
        PanesSplit.Panel2Collapsed = true;
        PanesSplit.Size = new Size(776, 553);
        PanesSplit.SplitterDistance = 388;
        PanesSplit.TabIndex = 0;
        PanesSplit.SizeChanged += PanesSplit_SizeChanged;
        //
        // LeftPane
        //
        LeftPane.Dock = DockStyle.Fill;
        LeftPane.Location = new Point(0, 0);
        LeftPane.Name = "LeftPane";
        LeftPane.Pane = 0;
        LeftPane.Size = new Size(776, 553);
        LeftPane.TabIndex = 0;
        LeftPane.PaneEntered += Pane_PaneEntered;
        LeftPane.NavigateRequested += Pane_NavigateRequested;
        LeftPane.OpenRequested += Pane_OpenRequested;
        LeftPane.SelectionChanged += Pane_SelectionChanged;
        LeftPane.SortRequested += Pane_SortRequested;
        LeftPane.RenameRequested += Pane_RenameRequested;
        LeftPane.FilesDropped += Pane_FilesDropped;
        LeftPane.TabChosen += Pane_TabChosen;
        LeftPane.TabCloseRequested += Pane_TabCloseRequested;
        LeftPane.TabDuplicateRequested += Pane_TabDuplicateRequested;
        LeftPane.CopyPathRequested += Pane_CopyPathRequested;
        LeftPane.FavoriteAdded += Pane_FavoriteAdded;
        LeftPane.FavoriteRemoved += Pane_FavoriteRemoved;
        LeftPane.TabMoved += Pane_TabMoved;
        LeftPane.ZoomWheeled += Pane_ZoomWheeled;
        LeftPane.NewTabRequested += Pane_NewTabRequested;
        LeftPane.ContextMenuRequested += Pane_ContextMenuRequested;
        LeftPane.SubfoldersRequested += Pane_SubfoldersRequested;
        //
        // RightPane
        //
        RightPane.Dock = DockStyle.Fill;
        RightPane.Location = new Point(0, 0);
        RightPane.Name = "RightPane";
        RightPane.Pane = 1;
        RightPane.Size = new Size(384, 553);
        RightPane.TabIndex = 0;
        RightPane.PaneEntered += Pane_PaneEntered;
        RightPane.NavigateRequested += Pane_NavigateRequested;
        RightPane.OpenRequested += Pane_OpenRequested;
        RightPane.SelectionChanged += Pane_SelectionChanged;
        RightPane.SortRequested += Pane_SortRequested;
        RightPane.RenameRequested += Pane_RenameRequested;
        RightPane.FilesDropped += Pane_FilesDropped;
        RightPane.TabChosen += Pane_TabChosen;
        RightPane.TabCloseRequested += Pane_TabCloseRequested;
        RightPane.TabDuplicateRequested += Pane_TabDuplicateRequested;
        RightPane.CopyPathRequested += Pane_CopyPathRequested;
        RightPane.FavoriteAdded += Pane_FavoriteAdded;
        RightPane.FavoriteRemoved += Pane_FavoriteRemoved;
        RightPane.TabMoved += Pane_TabMoved;
        RightPane.ZoomWheeled += Pane_ZoomWheeled;
        RightPane.NewTabRequested += Pane_NewTabRequested;
        RightPane.ContextMenuRequested += Pane_ContextMenuRequested;
        RightPane.SubfoldersRequested += Pane_SubfoldersRequested;
        //
        // PreviewPanel
        //
        PreviewPanel.Controls.Add(PreviewCode);
        PreviewPanel.Controls.Add(PreviewPage);
        PreviewPanel.Controls.Add(PreviewImage);
        PreviewPanel.Controls.Add(PreviewSummary);
        PreviewPanel.Dock = DockStyle.Fill;
        PreviewPanel.Location = new Point(0, 0);
        PreviewPanel.Name = "PreviewPanel";
        PreviewPanel.Padding = new Padding(4);
        PreviewPanel.Size = new Size(272, 553);
        PreviewPanel.TabIndex = 0;
        //
        // PreviewCode
        //
        PreviewCode.Dock = DockStyle.Fill;
        PreviewCode.Location = new Point(4, 44);
        PreviewCode.Name = "PreviewCode";
        PreviewCode.ReadOnly = true;
        PreviewCode.Size = new Size(264, 505);
        PreviewCode.TabIndex = 1;
        PreviewCode.Text = "";
        PreviewCode.Visible = false;
        PreviewCode.WordWrap = false;
        //
        // PreviewPage
        //
        PreviewPage.Dock = DockStyle.Fill;
        PreviewPage.Location = new Point(4, 44);
        PreviewPage.Name = "PreviewPage";
        PreviewPage.Size = new Size(264, 505);
        PreviewPage.TabIndex = 2;
        PreviewPage.Text = "";
        PreviewPage.Visible = false;
        //
        // PreviewImage
        //
        PreviewImage.Dock = DockStyle.Fill;
        PreviewImage.Location = new Point(4, 44);
        PreviewImage.Name = "PreviewImage";
        PreviewImage.Size = new Size(264, 505);
        PreviewImage.SizeMode = PictureBoxSizeMode.Zoom;
        PreviewImage.TabIndex = 3;
        PreviewImage.TabStop = false;
        PreviewImage.Visible = false;
        //
        // PreviewSummary
        //
        PreviewSummary.AutoEllipsis = true;
        PreviewSummary.Dock = DockStyle.Top;
        PreviewSummary.Location = new Point(4, 4);
        PreviewSummary.Name = "PreviewSummary";
        PreviewSummary.Padding = new Padding(2, 4, 2, 4);
        PreviewSummary.Size = new Size(264, 40);
        PreviewSummary.TabIndex = 0;
        PreviewSummary.Text = "Select a file to see it here.";
        //
        // StatusBar
        //
        StatusBar.Items.AddRange(new ToolStripItem[] { StatusLabel });
        StatusBar.Location = new Point(0, 578);
        StatusBar.Name = "StatusBar";
        StatusBar.Size = new Size(1000, 22);
        StatusBar.TabIndex = 2;
        //
        // StatusLabel
        //
        StatusLabel.Name = "StatusLabel";
        StatusLabel.Spring = true;
        StatusLabel.TextAlign = ContentAlignment.MiddleLeft;
        //
        // BackgroundMenu
        //
        BackgroundMenu.Items.AddRange(new ToolStripItem[] { NewFolderItem, PasteItem, BackgroundSeparator, RefreshItem, FolderSizesItem, CopyPathItem, ShowInExplorerItem, OpenFolderInCodeItem, OpenFolderInPowerShellItem, OpenFolderInGitBashItem, AddFavoriteMenuItem });
        BackgroundMenu.Name = "BackgroundMenu";
        BackgroundMenu.Opening += BackgroundMenu_Opening;
        //
        // NewFolderItem
        //
        NewFolderItem.Name = "NewFolderItem";
        NewFolderItem.ShortcutKeyDisplayString = "Ctrl+Shift+N";
        NewFolderItem.Text = "New &folder";
        NewFolderItem.Click += NewFolderButton_Click;
        //
        // PasteItem
        //
        PasteItem.Name = "PasteItem";
        PasteItem.ShortcutKeyDisplayString = "Ctrl+V";
        PasteItem.Text = "&Paste";
        PasteItem.Click += PasteItem_Click;
        //
        // BackgroundSeparator
        //
        BackgroundSeparator.Name = "BackgroundSeparator";
        //
        // RefreshItem
        //
        RefreshItem.Name = "RefreshItem";
        RefreshItem.ShortcutKeyDisplayString = "F5";
        RefreshItem.Text = "&Refresh";
        RefreshItem.Click += RefreshButton_Click;
        //
        // FolderSizesItem
        //
        FolderSizesItem.Name = "FolderSizesItem";
        FolderSizesItem.ShortcutKeyDisplayString = "Ctrl+Shift+S";
        FolderSizesItem.Text = "Folder si&zes...";
        FolderSizesItem.Click += FolderSizesItem_Click;
        //
        // ItemSizesItem
        //
        ItemSizesItem.Name = "ItemSizesItem";
        ItemSizesItem.Text = "Folder si&zes...";
        ItemSizesItem.Click += ItemSizesItem_Click;
        //
        // ViewSizesItem
        //
        ViewSizesItem.Name = "ViewSizesItem";
        ViewSizesItem.ShortcutKeyDisplayString = "Ctrl+Shift+S";
        ViewSizesItem.Text = "Folder si&zes...";
        ViewSizesItem.Click += FolderSizesItem_Click;
        //
        // CopyPathItem
        //
        CopyPathItem.Name = "CopyPathItem";
        CopyPathItem.ShortcutKeyDisplayString = "Ctrl+Shift+C";
        CopyPathItem.Text = "Copy folder's &path";
        CopyPathItem.Click += CopyPathItem_Click;
        //
        // ShowInExplorerItem
        //
        ShowInExplorerItem.Name = "ShowInExplorerItem";
        ShowInExplorerItem.Text = "Open in &Windows Explorer";
        ShowInExplorerItem.Click += ShowInExplorerItem_Click;
        //
        // OpenFolderInCodeItem
        //
        OpenFolderInCodeItem.Name = "OpenFolderInCodeItem";
        OpenFolderInCodeItem.Text = "Open in Cod&e";
        OpenFolderInCodeItem.Click += OpenFolderInCodeItem_Click;
        //
        // OpenFolderInPowerShellItem
        //
        OpenFolderInPowerShellItem.Name = "OpenFolderInPowerShellItem";
        OpenFolderInPowerShellItem.Text = "Open in Power&Shell";
        OpenFolderInPowerShellItem.Click += OpenFolderInPowerShellItem_Click;
        //
        // OpenFolderInGitBashItem
        //
        OpenFolderInGitBashItem.Name = "OpenFolderInGitBashItem";
        OpenFolderInGitBashItem.Text = "Open in &Git Bash";
        OpenFolderInGitBashItem.Click += OpenFolderInGitBashItem_Click;
        //
        // AddFavoriteMenuItem
        //
        AddFavoriteMenuItem.Name = "AddFavoriteMenuItem";
        AddFavoriteMenuItem.Text = "&Add to favorites";
        AddFavoriteMenuItem.Click += AddFavoriteItem_Click;
        //
        // ItemMenu
        //
        ItemMenu.Items.AddRange(new ToolStripItem[] { OpenItem, OpenInTabItem, OpenInCodeItem, OpenInPowerShellItem, OpenInGitBashItem, ItemSeparator, CutItem, CopyItem, RenameItem, DeleteItem, ItemPlacesSeparator, ItemSizesItem, CopyPathsItem, AddFavoriteItemsItem, RemoveFavoriteItem, ShowItemsInExplorerItem, SevenZipItem, WinMergeItem, PropertiesItem, MoreOptionsSeparator, MoreOptionsItem });
        ItemMenu.Name = "ItemMenu";
        //
        // RemoveFavoriteItem
        //
        RemoveFavoriteItem.Name = "RemoveFavoriteItem";
        RemoveFavoriteItem.Text = "Remo&ve from favorites";
        RemoveFavoriteItem.Click += RemoveFavoriteItem_Click;
        //
        // OpenItem
        //
        OpenItem.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        OpenItem.Name = "OpenItem";
        OpenItem.ShortcutKeyDisplayString = "Enter";
        OpenItem.Text = "&Open";
        OpenItem.Click += OpenItem_Click;
        //
        // OpenInTabItem
        //
        OpenInTabItem.Name = "OpenInTabItem";
        OpenInTabItem.Text = "Open in new t&ab";
        OpenInTabItem.Click += OpenInTabItem_Click;
        //
        // ItemSeparator
        //
        ItemSeparator.Name = "ItemSeparator";
        //
        // CutItem
        //
        CutItem.Name = "CutItem";
        CutItem.ShortcutKeyDisplayString = "Ctrl+X";
        CutItem.Text = "Cu&t";
        CutItem.Click += CutItem_Click;
        //
        // CopyItem
        //
        CopyItem.Name = "CopyItem";
        CopyItem.ShortcutKeyDisplayString = "Ctrl+C";
        CopyItem.Text = "&Copy";
        CopyItem.Click += CopyItem_Click;
        //
        // RenameItem
        //
        RenameItem.Name = "RenameItem";
        RenameItem.ShortcutKeyDisplayString = "F2";
        RenameItem.Text = "Re&name";
        RenameItem.Click += RenameItem_Click;
        //
        // DeleteItem
        //
        DeleteItem.Name = "DeleteItem";
        DeleteItem.ShortcutKeyDisplayString = "Del";
        DeleteItem.Text = "&Delete";
        DeleteItem.Click += DeleteItem_Click;
        //
        // ItemPlacesSeparator
        //
        ItemPlacesSeparator.Name = "ItemPlacesSeparator";
        //
        // CopyPathsItem
        //
        CopyPathsItem.Name = "CopyPathsItem";
        CopyPathsItem.ShortcutKeyDisplayString = "Ctrl+Shift+C";
        CopyPathsItem.Text = "Copy as &path";
        CopyPathsItem.Click += CopyPathsItem_Click;
        //
        // AddFavoriteItemsItem
        //
        AddFavoriteItemsItem.Name = "AddFavoriteItemsItem";
        AddFavoriteItemsItem.Text = "Add to &favorites";
        AddFavoriteItemsItem.Click += AddFavoriteItemsItem_Click;
        //
        // ShowItemsInExplorerItem
        //
        ShowItemsInExplorerItem.Name = "ShowItemsInExplorerItem";
        ShowItemsInExplorerItem.Text = "Show in &Windows Explorer";
        ShowItemsInExplorerItem.Click += ShowItemsInExplorerItem_Click;
        //
        // OpenInCodeItem
        //
        OpenInCodeItem.Name = "OpenInCodeItem";
        OpenInCodeItem.Text = "Open in Cod&e";
        OpenInCodeItem.Click += OpenInCodeItem_Click;
        //
        // OpenInPowerShellItem
        //
        OpenInPowerShellItem.Name = "OpenInPowerShellItem";
        OpenInPowerShellItem.Text = "Open in Power&Shell";
        OpenInPowerShellItem.Click += OpenInPowerShellItem_Click;
        //
        // OpenInGitBashItem
        //
        OpenInGitBashItem.Name = "OpenInGitBashItem";
        OpenInGitBashItem.Text = "Open in &Git Bash";
        OpenInGitBashItem.Click += OpenInGitBashItem_Click;
        //
        // SevenZipItem
        //
        SevenZipItem.DropDownItems.AddRange(new ToolStripItem[] { SevenZipWaitItem });
        SevenZipItem.Name = "SevenZipItem";
        SevenZipItem.Text = "&7-Zip";
        SevenZipItem.DropDownOpening += SevenZipItem_DropDownOpening;
        //
        // SevenZipWaitItem
        //
        SevenZipWaitItem.Enabled = false;
        SevenZipWaitItem.Name = "SevenZipWaitItem";
        SevenZipWaitItem.Text = "...";
        //
        // WinMergeItem
        //
        WinMergeItem.DropDownItems.AddRange(new ToolStripItem[] { WinMergeCompareItem, WinMergeLeftItem });
        WinMergeItem.Name = "WinMergeItem";
        WinMergeItem.Text = "W&inMerge";
        //
        // WinMergeCompareItem
        //
        WinMergeCompareItem.Name = "WinMergeCompareItem";
        WinMergeCompareItem.Text = "&Compare";
        WinMergeCompareItem.Click += WinMergeCompareItem_Click;
        //
        // WinMergeLeftItem
        //
        WinMergeLeftItem.Name = "WinMergeLeftItem";
        WinMergeLeftItem.Text = "Select &left side";
        WinMergeLeftItem.Click += WinMergeLeftItem_Click;
        //
        // PropertiesItem
        //
        PropertiesItem.Name = "PropertiesItem";
        PropertiesItem.ShortcutKeyDisplayString = "Alt+Enter";
        PropertiesItem.Text = "P&roperties";
        PropertiesItem.Click += PropertiesItem_Click;
        //
        // MoreOptionsSeparator
        //
        MoreOptionsSeparator.Name = "MoreOptionsSeparator";
        //
        // MoreOptionsItem
        //
        MoreOptionsItem.Name = "MoreOptionsItem";
        MoreOptionsItem.ShortcutKeyDisplayString = "Shift+F10";
        MoreOptionsItem.Text = "Show &more options";
        MoreOptionsItem.Click += MoreOptionsItem_Click;
        //
        // FileExplorerForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1000, 600);
        Controls.Add(MainSplit);
        Controls.Add(StatusBar);
        Controls.Add(Tools);
        KeyPreview = true;
        MinimumSize = new Size(500, 300);
        Name = "FileExplorerForm";
        StartPosition = FormStartPosition.Manual;
        Text = "File explorer";
        FormClosing += FileExplorerForm_FormClosing;
        Load += FileExplorerForm_Load;
        Tools.ResumeLayout(false);
        Tools.PerformLayout();
        MainSplit.Panel1.ResumeLayout(false);
        MainSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)MainSplit).EndInit();
        MainSplit.ResumeLayout(false);
        ContentSplit.Panel1.ResumeLayout(false);
        ContentSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)ContentSplit).EndInit();
        ContentSplit.ResumeLayout(false);
        PanesSplit.Panel1.ResumeLayout(false);
        PanesSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)PanesSplit).EndInit();
        PanesSplit.ResumeLayout(false);
        PreviewPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)PreviewImage).EndInit();
        StatusBar.ResumeLayout(false);
        StatusBar.PerformLayout();
        BackgroundMenu.ResumeLayout(false);
        ItemMenu.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ToolStrip Tools;
    private ToolStripButton BackButton;
    private ToolStripButton ForwardButton;
    private ToolStripButton UpButton;
    private ToolStripDropDownButton RecentMenu;
    private ToolStripSeparator RecentSeparator;
    private ToolStripMenuItem RecentClearItem;
    private ToolStripButton RefreshButton;
    private ToolStripSeparator NavigationSeparator;
    private ToolStripButton NewFolderButton;
    private ToolStripSeparator FilesSeparator;
    private ToolStripButton CopyToOtherButton;
    private ToolStripButton MoveToOtherButton;
    private ToolStripDropDownButton ViewMenu;
    private ToolStripMenuItem TwoPanesItem;
    private ToolStripMenuItem PreviewItem;
    private ToolStripMenuItem HiddenItem;
    private ToolStripMenuItem TreeItem;
    private ToolStripSeparator ViewSeparator;
    private ToolStripSeparator IconsSeparator;
    private ToolStripMenuItem WindowsIconsItem;
    private ToolStripMenuItem MaterialIconsItem;
    private ToolStripSeparator ZoomSeparator;
    private ToolStripMenuItem ZoomInItem;
    private ToolStripMenuItem ZoomOutItem;
    private ToolStripMenuItem ResetZoomItem;
    private ToolStripMenuItem AddFavoriteItem;
    private ToolStripButton ThemeButton;
    private SplitContainer MainSplit;
    private TreeView NavTree;
    private SplitContainer ContentSplit;
    private SplitContainer PanesSplit;
    private FilePaneControl LeftPane;
    private FilePaneControl RightPane;
    private Panel PreviewPanel;
    private CincoVertice.Common.Ui.Win.Controls.Rtf.CodeTextControl PreviewCode;
    private Help.MarkdownPreviewControl PreviewPage;
    private PictureBox PreviewImage;
    private Label PreviewSummary;
    private StatusStrip StatusBar;
    private ToolStripStatusLabel StatusLabel;
    private ContextMenuStrip BackgroundMenu;
    private ToolStripMenuItem NewFolderItem;
    private ToolStripMenuItem PasteItem;
    private ToolStripSeparator BackgroundSeparator;
    private ToolStripMenuItem RefreshItem;
    private ToolStripMenuItem CopyPathItem;
    private ToolStripMenuItem ShowInExplorerItem;
    private ToolStripMenuItem AddFavoriteMenuItem;
    private ContextMenuStrip ItemMenu;
    private ToolStripMenuItem RemoveFavoriteItem;
    private ToolStripMenuItem OpenItem;
    private ToolStripMenuItem OpenInTabItem;
    private ToolStripSeparator ItemSeparator;
    private ToolStripMenuItem CutItem;
    private ToolStripMenuItem CopyItem;
    private ToolStripMenuItem RenameItem;
    private ToolStripMenuItem DeleteItem;
    private ToolStripSeparator ItemPlacesSeparator;
    private ToolStripMenuItem CopyPathsItem;
    private ToolStripMenuItem FolderSizesItem;
    private ToolStripMenuItem ItemSizesItem;
    private ToolStripMenuItem ViewSizesItem;
    private ToolStripMenuItem AddFavoriteItemsItem;
    private ToolStripMenuItem ShowItemsInExplorerItem;
    private ToolStripMenuItem OpenInCodeItem;
    private ToolStripMenuItem OpenInPowerShellItem;
    private ToolStripMenuItem OpenInGitBashItem;
    private ToolStripMenuItem SevenZipItem;
    private ToolStripMenuItem WinMergeItem;
    private ToolStripMenuItem WinMergeCompareItem;
    private ToolStripMenuItem WinMergeLeftItem;
    private ToolStripMenuItem SevenZipWaitItem;
    private ToolStripMenuItem OpenFolderInCodeItem;
    private ToolStripMenuItem OpenFolderInPowerShellItem;
    private ToolStripMenuItem OpenFolderInGitBashItem;
    private ToolStripMenuItem PropertiesItem;
    private ToolStripSeparator MoreOptionsSeparator;
    private ToolStripMenuItem MoreOptionsItem;
}
