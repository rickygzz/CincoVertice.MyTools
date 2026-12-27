namespace CincoVertice.MyTools.Ui.Win.FileExplorer;

partial class FolderSizeForm
{
    /// <summary>
    /// Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    /// Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        Tools = new ToolStrip();
        UpButton = new ToolStripButton();
        RefreshButton = new ToolStripButton();
        StopButton = new ToolStripButton();
        LargestButton = new ToolStripButton();
        ToolsSeparator = new ToolStripSeparator();
        PathLabel = new ToolStripLabel();
        SizesList = new CincoVertice.MyTools.Ui.Win.Diagramming.BufferedListView();
        NameColumn = new ColumnHeader();
        SizeColumn = new ColumnHeader();
        PartColumn = new ColumnHeader();
        FilesColumn = new ColumnHeader();
        RowMenu = new ContextMenuStrip(components);
        OpenItem = new ToolStripMenuItem();
        ShowItem = new ToolStripMenuItem();
        StatusBar = new StatusStrip();
        StatusLabel = new ToolStripStatusLabel();
        Tools.SuspendLayout();
        RowMenu.SuspendLayout();
        StatusBar.SuspendLayout();
        SuspendLayout();
        //
        // Tools
        //
        Tools.GripStyle = ToolStripGripStyle.Hidden;
        Tools.Items.AddRange(new ToolStripItem[] { UpButton, RefreshButton, StopButton, LargestButton, ToolsSeparator, PathLabel });
        Tools.Location = new Point(0, 0);
        Tools.Name = "Tools";
        Tools.Size = new Size(860, 25);
        Tools.TabIndex = 1;
        //
        // UpButton
        //
        UpButton.Enabled = false;
        UpButton.Name = "UpButton";
        UpButton.Text = "&Up";
        UpButton.ToolTipText = "Back to the folder above (Backspace)";
        UpButton.Click += UpButton_Click;
        //
        // RefreshButton
        //
        RefreshButton.Name = "RefreshButton";
        RefreshButton.Text = "&Measure again";
        RefreshButton.ToolTipText = "Measure again (F5)";
        RefreshButton.Click += RefreshButton_Click;
        //
        // StopButton
        //
        StopButton.Enabled = false;
        StopButton.Name = "StopButton";
        StopButton.Text = "&Stop";
        StopButton.ToolTipText = "Stop measuring, and show what was measured so far (Esc)";
        StopButton.Click += StopButton_Click;
        //
        // LargestButton
        //
        LargestButton.CheckOnClick = true;
        LargestButton.Name = "LargestButton";
        LargestButton.Text = "&Largest files";
        LargestButton.ToolTipText = "List the largest files in this folder and all those inside it";
        LargestButton.Click += LargestButton_Click;
        //
        // ToolsSeparator
        //
        ToolsSeparator.Name = "ToolsSeparator";
        //
        // PathLabel
        //
        PathLabel.Name = "PathLabel";
        //
        // SizesList
        //
        SizesList.Columns.AddRange(new ColumnHeader[] { NameColumn, SizeColumn, PartColumn, FilesColumn });
        SizesList.ContextMenuStrip = RowMenu;
        SizesList.Dock = DockStyle.Fill;
        SizesList.FullRowSelect = true;
        SizesList.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        SizesList.HideSelection = false;
        SizesList.MultiSelect = false;
        SizesList.Name = "SizesList";
        SizesList.OwnerDraw = true;
        SizesList.TabIndex = 0;
        SizesList.UseCompatibleStateImageBehavior = false;
        SizesList.View = View.Details;
        SizesList.DoubleClick += SizesList_DoubleClick;
        SizesList.DrawColumnHeader += SizesList_DrawColumnHeader;
        SizesList.DrawSubItem += SizesList_DrawSubItem;
        //
        // NameColumn
        //
        NameColumn.Text = "Name";
        NameColumn.Width = 380;
        //
        // SizeColumn
        //
        SizeColumn.Text = "Size";
        SizeColumn.TextAlign = HorizontalAlignment.Right;
        SizeColumn.Width = 90;
        //
        // PartColumn
        //
        PartColumn.Text = "Part of this folder";
        PartColumn.Width = 260;
        //
        // FilesColumn
        //
        FilesColumn.Text = "Files";
        FilesColumn.TextAlign = HorizontalAlignment.Right;
        FilesColumn.Width = 90;
        //
        // RowMenu
        //
        RowMenu.Items.AddRange(new ToolStripItem[] { OpenItem, ShowItem });
        RowMenu.Name = "RowMenu";
        RowMenu.Opening += RowMenu_Opening;
        //
        // OpenItem
        //
        OpenItem.Name = "OpenItem";
        OpenItem.ShortcutKeyDisplayString = "Enter";
        OpenItem.Text = "&Open";
        OpenItem.Click += OpenItem_Click;
        //
        // ShowItem
        //
        ShowItem.Name = "ShowItem";
        ShowItem.Text = "Show in the &file explorer";
        ShowItem.Click += ShowItem_Click;
        //
        // StatusBar
        //
        StatusBar.Items.AddRange(new ToolStripItem[] { StatusLabel });
        StatusBar.Name = "StatusBar";
        StatusBar.Size = new Size(860, 22);
        StatusBar.TabIndex = 2;
        //
        // StatusLabel
        //
        StatusLabel.Name = "StatusLabel";
        StatusLabel.Spring = true;
        StatusLabel.TextAlign = ContentAlignment.MiddleLeft;
        //
        // FolderSizeForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(860, 520);
        Controls.Add(SizesList);
        Controls.Add(Tools);
        Controls.Add(StatusBar);
        MinimumSize = new Size(480, 300);
        Name = "FolderSizeForm";
        StartPosition = FormStartPosition.Manual;
        Text = "Folder sizes";
        Tools.ResumeLayout(false);
        Tools.PerformLayout();
        RowMenu.ResumeLayout(false);
        StatusBar.ResumeLayout(false);
        StatusBar.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ToolStrip Tools;
    private ToolStripButton UpButton;
    private ToolStripButton RefreshButton;
    private ToolStripButton StopButton;
    private ToolStripButton LargestButton;
    private ToolStripSeparator ToolsSeparator;
    private ToolStripLabel PathLabel;
    private CincoVertice.MyTools.Ui.Win.Diagramming.BufferedListView SizesList;
    private ColumnHeader NameColumn;
    private ColumnHeader SizeColumn;
    private ColumnHeader PartColumn;
    private ColumnHeader FilesColumn;
    private ContextMenuStrip RowMenu;
    private ToolStripMenuItem OpenItem;
    private ToolStripMenuItem ShowItem;
    private StatusStrip StatusBar;
    private ToolStripStatusLabel StatusLabel;
}
