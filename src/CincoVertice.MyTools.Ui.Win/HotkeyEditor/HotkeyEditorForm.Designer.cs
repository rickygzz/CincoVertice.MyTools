namespace CincoVertice.MyTools.Ui.Win.HotkeyEditor;

partial class HotkeyEditorForm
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
            _titleFont?.Dispose();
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
        Tools = new ToolStrip();
        AssignButton = new ToolStripButton();
        RemoveButton = new ToolStripButton();
        ToolsSeparator = new ToolStripSeparator();
        EditAsTextButton = new ToolStripButton();
        ThemeButton = new ToolStripButton();
        CaptureLabel = new Label();
        ActionsList = new Diagramming.BufferedListView();
        ActionColumn = new ColumnHeader();
        ShortcutColumn = new ColumnHeader();
        ValueColumn = new ColumnHeader();
        DescriptionColumn = new ColumnHeader();
        DefaultColumn = new ColumnHeader();
        Status = new StatusStrip();
        StatusLabel = new ToolStripStatusLabel();
        Tools.SuspendLayout();
        Status.SuspendLayout();
        SuspendLayout();
        //
        // Tools
        //
        Tools.GripStyle = ToolStripGripStyle.Hidden;
        Tools.Items.AddRange(
            new ToolStripItem[] { AssignButton, RemoveButton, ToolsSeparator, EditAsTextButton, ThemeButton });
        Tools.Location = new Point(0, 0);
        Tools.Name = "Tools";
        Tools.Size = new Size(1000, 25);
        Tools.TabIndex = 0;
        //
        // AssignButton
        //
        AssignButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        AssignButton.Name = "AssignButton";
        AssignButton.Text = "&Assign shortcut...";
        AssignButton.ToolTipText = "Press the new shortcut for the action selected (Enter, or double-click it)";
        AssignButton.Click += AssignButton_Click;
        //
        // RemoveButton
        //
        RemoveButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        RemoveButton.Name = "RemoveButton";
        RemoveButton.Text = "&Remove shortcut";
        RemoveButton.ToolTipText = "Turn the action's hotkey off: its line in hotkeys.cfg starts with # (Delete)";
        RemoveButton.Click += RemoveButton_Click;
        //
        // ToolsSeparator
        //
        ToolsSeparator.Name = "ToolsSeparator";
        //
        // EditAsTextButton
        //
        EditAsTextButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        EditAsTextButton.Name = "EditAsTextButton";
        EditAsTextButton.Text = "Edit as &text...";
        EditAsTextButton.ToolTipText = "Open hotkeys.cfg in the config editor, for comments or a script's values";
        EditAsTextButton.Click += EditAsTextButton_Click;
        //
        // ThemeButton
        //
        ThemeButton.Alignment = ToolStripItemAlignment.Right;
        ThemeButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ThemeButton.Name = "ThemeButton";
        ThemeButton.Overflow = ToolStripItemOverflow.Never;
        ThemeButton.Text = "&Dark";
        ThemeButton.ToolTipText = "Show the window in dark colors";
        ThemeButton.Click += ThemeButton_Click;
        //
        // CaptureLabel
        //
        CaptureLabel.BackColor = Color.FromArgb(0, 120, 212);
        CaptureLabel.Dock = DockStyle.Top;
        CaptureLabel.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        CaptureLabel.ForeColor = Color.White;
        CaptureLabel.Location = new Point(0, 25);
        CaptureLabel.Name = "CaptureLabel";
        CaptureLabel.Padding = new Padding(8, 0, 8, 0);
        CaptureLabel.Size = new Size(1000, 44);
        CaptureLabel.TabIndex = 1;
        CaptureLabel.TextAlign = ContentAlignment.MiddleLeft;
        CaptureLabel.Visible = false;
        //
        // ActionsList
        //
        ActionsList.Columns.AddRange(new ColumnHeader[] { ActionColumn, ShortcutColumn, ValueColumn, DescriptionColumn, DefaultColumn });
        ActionsList.Dock = DockStyle.Fill;
        ActionsList.FullRowSelect = true;
        ActionsList.HideSelection = false;
        ActionsList.Location = new Point(0, 69);
        ActionsList.MultiSelect = false;
        ActionsList.Name = "ActionsList";
        ActionsList.ShowItemToolTips = true;
        ActionsList.Size = new Size(1000, 459);
        ActionsList.TabIndex = 2;
        ActionsList.UseCompatibleStateImageBehavior = false;
        ActionsList.OwnerDraw = true;
        ActionsList.View = View.Details;
        ActionsList.ClientSizeChanged += ActionsList_ClientSizeChanged;
        ActionsList.ColumnWidthChanged += ActionsList_ColumnWidthChanged;
        ActionsList.DrawColumnHeader += ActionsList_DrawColumnHeader;
        ActionsList.DrawItem += ActionsList_DrawItem;
        ActionsList.DrawSubItem += ActionsList_DrawSubItem;
        ActionsList.SelectedIndexChanged += ActionsList_SelectedIndexChanged;
        ActionsList.DoubleClick += ActionsList_DoubleClick;
        ActionsList.KeyDown += ActionsList_KeyDown;
        ActionsList.MouseDown += ActionsList_MouseDown;
        //
        // ActionColumn
        //
        ActionColumn.Text = "Action";
        ActionColumn.Width = 190;
        //
        // ShortcutColumn
        //
        ShortcutColumn.Text = "Shortcut";
        ShortcutColumn.Width = 150;
        //
        // ValueColumn
        //
        ValueColumn.Text = "Value";
        ValueColumn.Width = 80;
        //
        // DescriptionColumn
        //
        DescriptionColumn.Text = "What it does";
        DescriptionColumn.Width = 440;
        //
        // DefaultColumn
        //
        DefaultColumn.Text = "Default";
        DefaultColumn.Width = 120;
        //
        // Status
        //
        Status.Items.AddRange(new ToolStripItem[] { StatusLabel });
        Status.Location = new Point(0, 528);
        Status.Name = "Status";
        Status.Size = new Size(1000, 22);
        Status.SizingGrip = false;
        Status.TabIndex = 3;
        //
        // StatusLabel
        //
        StatusLabel.Name = "StatusLabel";
        StatusLabel.Spring = true;
        StatusLabel.TextAlign = ContentAlignment.MiddleLeft;
        //
        // HotkeyEditorForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1000, 550);
        Controls.Add(ActionsList);
        Controls.Add(CaptureLabel);
        Controls.Add(Tools);
        Controls.Add(Status);
        MinimumSize = new Size(560, 300);
        Name = "HotkeyEditorForm";
        StartPosition = FormStartPosition.Manual;
        Text = "Hotkeys";
        Activated += HotkeyEditorForm_Activated;
        Deactivate += HotkeyEditorForm_Deactivate;
        FormClosing += HotkeyEditorForm_FormClosing;
        Tools.ResumeLayout(false);
        Tools.PerformLayout();
        Status.ResumeLayout(false);
        Status.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ToolStrip Tools;
    private ToolStripButton AssignButton;
    private ToolStripButton RemoveButton;
    private ToolStripSeparator ToolsSeparator;
    private ToolStripButton EditAsTextButton;
    private ToolStripButton ThemeButton;
    private Label CaptureLabel;
    private Diagramming.BufferedListView ActionsList;
    private ColumnHeader ActionColumn;
    private ColumnHeader ShortcutColumn;
    private ColumnHeader ValueColumn;
    private ColumnHeader DescriptionColumn;
    private ColumnHeader DefaultColumn;
    private StatusStrip Status;
    private ToolStripStatusLabel StatusLabel;
}
