namespace CincoVertice.MyTools.Ui.Win.FileExplorer;

partial class FilePaneControl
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
        base.Dispose(disposing);

        if (disposing)
        {
            _zoomFont?.Dispose();
        }
    }

    #region Component Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        ActiveMark = new Panel();
        TabStrip = new ToolStrip();
        NewTabButton = new ToolStripButton();
        AddressBox = new TextBox();
        PathBar = new PathBarControl();
        List = new CincoVertice.MyTools.Ui.Win.Diagramming.BufferedListView();
        NameColumn = new ColumnHeader();
        ModifiedColumn = new ColumnHeader();
        TypeColumn = new ColumnHeader();
        SizeColumn = new ColumnHeader();
        SelectionTimer = new System.Windows.Forms.Timer(components);
        TabMenu = new ContextMenuStrip(components);
        NewTabItem = new ToolStripMenuItem();
        DuplicateTabItem = new ToolStripMenuItem();
        CopyTabPathItem = new ToolStripMenuItem();
        AddTabFavoriteItem = new ToolStripMenuItem();
        RemoveTabFavoriteItem = new ToolStripMenuItem();
        CloseTabItem = new ToolStripMenuItem();
        TabStrip.SuspendLayout();
        TabMenu.SuspendLayout();
        SuspendLayout();
        //
        // ActiveMark
        //
        ActiveMark.Dock = DockStyle.Top;
        ActiveMark.Location = new Point(0, 0);
        ActiveMark.Name = "ActiveMark";
        ActiveMark.Size = new Size(400, 2);
        ActiveMark.TabIndex = 0;
        //
        // TabStrip
        //
        TabStrip.GripStyle = ToolStripGripStyle.Hidden;
        TabStrip.Items.AddRange(new ToolStripItem[] { NewTabButton });
        TabStrip.Location = new Point(0, 2);
        TabStrip.Name = "TabStrip";
        TabStrip.ShowItemToolTips = true;
        TabStrip.Size = new Size(400, 25);
        TabStrip.TabIndex = 1;
        TabStrip.MouseMove += TabStrip_MouseMove;
        TabStrip.MouseUp += TabStrip_MouseUp;
        //
        // NewTabButton
        //
        NewTabButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        NewTabButton.Name = "NewTabButton";
        NewTabButton.Text = "+";
        NewTabButton.ToolTipText = "New tab (Ctrl+T)";
        NewTabButton.Click += NewTabButton_Click;
        //
        // AddressBox
        //
        AddressBox.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        AddressBox.AutoCompleteSource = AutoCompleteSource.FileSystemDirectories;
        AddressBox.Dock = DockStyle.Top;
        AddressBox.Location = new Point(0, 27);
        AddressBox.Name = "AddressBox";
        AddressBox.Size = new Size(400, 23);
        AddressBox.TabIndex = 2;
        AddressBox.Visible = false;
        AddressBox.Enter += AddressBox_Enter;
        AddressBox.KeyDown += AddressBox_KeyDown;
        AddressBox.Leave += AddressBox_Leave;
        //
        // PathBar
        //
        PathBar.Cursor = Cursors.Default;
        PathBar.Dock = DockStyle.Top;
        PathBar.Location = new Point(0, 27);
        PathBar.Name = "PathBar";
        PathBar.Size = new Size(400, 23);
        PathBar.TabIndex = 3;
        PathBar.FolderChosen += PathBar_FolderChosen;
        PathBar.EditRequested += PathBar_EditRequested;
        PathBar.SubfoldersRequested += PathBar_SubfoldersRequested;
        //
        // List
        //
        List.AllowDrop = true;
        List.Columns.AddRange(new ColumnHeader[] { NameColumn, ModifiedColumn, TypeColumn, SizeColumn });
        List.Dock = DockStyle.Fill;
        List.FullRowSelect = true;
        List.HideSelection = false;
        List.LabelEdit = true;
        List.Location = new Point(0, 50);
        List.Name = "List";
        List.OwnerDraw = true;
        List.Size = new Size(400, 250);
        List.TabIndex = 3;
        List.UseCompatibleStateImageBehavior = false;
        List.View = View.Details;
        List.VirtualMode = true;
        List.AfterLabelEdit += List_AfterLabelEdit;
        List.BeforeLabelEdit += List_BeforeLabelEdit;
        List.ColumnClick += List_ColumnClick;
        List.DrawColumnHeader += List_DrawColumnHeader;
        List.DrawItem += List_DrawItem;
        List.DrawSubItem += List_DrawSubItem;
        List.ItemActivate += List_ItemActivate;
        List.ItemDrag += List_ItemDrag;
        List.MouseWheel += List_MouseWheel;
        List.RetrieveVirtualItem += List_RetrieveVirtualItem;
        List.SearchForVirtualItem += List_SearchForVirtualItem;
        List.SelectedIndexChanged += List_SelectedIndexChanged;
        List.VirtualItemsSelectionRangeChanged += List_VirtualItemsSelectionRangeChanged;
        List.DragDrop += List_DragDrop;
        List.DragOver += List_DragOver;
        List.Enter += List_Enter;
        List.MouseDown += List_MouseDown;
        List.MouseUp += List_MouseUp;
        //
        // NameColumn
        //
        NameColumn.Text = "Name";
        NameColumn.Width = 220;
        //
        // ModifiedColumn
        //
        ModifiedColumn.Text = "Date modified";
        ModifiedColumn.Width = 130;
        //
        // TypeColumn
        //
        TypeColumn.Text = "Type";
        TypeColumn.Width = 120;
        //
        // SizeColumn
        //
        SizeColumn.Text = "Size";
        SizeColumn.TextAlign = HorizontalAlignment.Right;
        SizeColumn.Width = 80;
        //
        // SelectionTimer
        //
        SelectionTimer.Interval = 30;
        SelectionTimer.Tick += SelectionTimer_Tick;
        //
        // TabMenu
        //
        TabMenu.Items.AddRange(new ToolStripItem[] { NewTabItem, DuplicateTabItem, CopyTabPathItem, AddTabFavoriteItem, RemoveTabFavoriteItem, CloseTabItem });
        TabMenu.Name = "TabMenu";
        //
        // NewTabItem
        //
        NewTabItem.Name = "NewTabItem";
        NewTabItem.ShortcutKeyDisplayString = "Ctrl+T";
        NewTabItem.Text = "&New tab";
        NewTabItem.Click += NewTabButton_Click;
        //
        // DuplicateTabItem
        //
        DuplicateTabItem.Name = "DuplicateTabItem";
        DuplicateTabItem.Text = "&Duplicate tab";
        DuplicateTabItem.Click += DuplicateTabItem_Click;
        //
        // CopyTabPathItem
        //
        CopyTabPathItem.Name = "CopyTabPathItem";
        CopyTabPathItem.Text = "Copy folder's &path";
        CopyTabPathItem.Click += CopyTabPathItem_Click;
        //
        // AddTabFavoriteItem
        //
        AddTabFavoriteItem.Name = "AddTabFavoriteItem";
        AddTabFavoriteItem.Text = "Add to &favorites";
        AddTabFavoriteItem.Click += AddTabFavoriteItem_Click;
        //
        // RemoveTabFavoriteItem
        //
        RemoveTabFavoriteItem.Name = "RemoveTabFavoriteItem";
        RemoveTabFavoriteItem.Text = "Remo&ve from favorites";
        RemoveTabFavoriteItem.Click += RemoveTabFavoriteItem_Click;
        //
        // CloseTabItem
        //
        CloseTabItem.Name = "CloseTabItem";
        CloseTabItem.ShortcutKeyDisplayString = "Ctrl+W";
        CloseTabItem.Text = "&Close tab";
        CloseTabItem.Click += CloseTabItem_Click;
        //
        // FilePaneControl
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Controls.Add(List);
        Controls.Add(PathBar);
        Controls.Add(AddressBox);
        Controls.Add(TabStrip);
        Controls.Add(ActiveMark);
        Name = "FilePaneControl";
        Size = new Size(400, 300);
        TabStrip.ResumeLayout(false);
        TabStrip.PerformLayout();
        TabMenu.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel ActiveMark;
    private ToolStrip TabStrip;
    private ToolStripButton NewTabButton;
    private TextBox AddressBox;
    private PathBarControl PathBar;
    private CincoVertice.MyTools.Ui.Win.Diagramming.BufferedListView List;
    private ColumnHeader NameColumn;
    private ColumnHeader ModifiedColumn;
    private ColumnHeader TypeColumn;
    private ColumnHeader SizeColumn;
    private System.Windows.Forms.Timer SelectionTimer;
    private ContextMenuStrip TabMenu;
    private ToolStripMenuItem NewTabItem;
    private ToolStripMenuItem DuplicateTabItem;
    private ToolStripMenuItem CopyTabPathItem;
    private ToolStripMenuItem AddTabFavoriteItem;
    private ToolStripMenuItem RemoveTabFavoriteItem;
    private ToolStripMenuItem CloseTabItem;
}
