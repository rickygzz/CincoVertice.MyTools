namespace CincoVertice.MyTools.Ui.Win.Diagramming;

partial class DiagramTableForm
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
            _headerFont?.Dispose();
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
        RowAboveButton = new ToolStripButton();
        RowBelowButton = new ToolStripButton();
        ColumnLeftButton = new ToolStripButton();
        ColumnRightButton = new ToolStripButton();
        ToolsSeparator = new ToolStripSeparator();
        DeleteRowButton = new ToolStripButton();
        DeleteColumnButton = new ToolStripButton();
        HeaderSeparator = new ToolStripSeparator();
        HeaderButton = new ToolStripButton();
        Grid = new DataGridView();
        HintLabel = new Label();
        BottomPanel = new Panel();
        OkButton = new Button();
        CancelDialogButton = new Button();
        ApplyButton = new Button();
        Tools.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)Grid).BeginInit();
        BottomPanel.SuspendLayout();
        SuspendLayout();
        //
        // Tools
        //
        Tools.GripStyle = ToolStripGripStyle.Hidden;
        Tools.Items.AddRange(new ToolStripItem[] { RowAboveButton, RowBelowButton, ColumnLeftButton, ColumnRightButton, ToolsSeparator, DeleteRowButton, DeleteColumnButton, HeaderSeparator, HeaderButton });
        Tools.Location = new Point(0, 0);
        Tools.Name = "Tools";
        Tools.Size = new Size(720, 25);
        Tools.TabIndex = 0;
        //
        // RowAboveButton
        //
        RowAboveButton.Name = "RowAboveButton";
        RowAboveButton.Text = "Row above";
        RowAboveButton.ToolTipText = "Insert an empty row above the one chosen";
        RowAboveButton.Click += RowAboveButton_Click;
        //
        // RowBelowButton
        //
        RowBelowButton.Name = "RowBelowButton";
        RowBelowButton.Text = "Row below";
        RowBelowButton.ToolTipText = "Insert an empty row below the one chosen (Tab in the last cell does too)";
        RowBelowButton.Click += RowBelowButton_Click;
        //
        // ColumnLeftButton
        //
        ColumnLeftButton.Name = "ColumnLeftButton";
        ColumnLeftButton.Text = "Column left";
        ColumnLeftButton.ToolTipText = "Insert an empty column left of the one chosen";
        ColumnLeftButton.Click += ColumnLeftButton_Click;
        //
        // ColumnRightButton
        //
        ColumnRightButton.Name = "ColumnRightButton";
        ColumnRightButton.Text = "Column right";
        ColumnRightButton.ToolTipText = "Insert an empty column right of the one chosen";
        ColumnRightButton.Click += ColumnRightButton_Click;
        //
        // ToolsSeparator
        //
        ToolsSeparator.Name = "ToolsSeparator";
        //
        // DeleteRowButton
        //
        DeleteRowButton.Name = "DeleteRowButton";
        DeleteRowButton.Text = "Delete row";
        DeleteRowButton.ToolTipText = "Delete the row chosen; the last row stays";
        DeleteRowButton.Click += DeleteRowButton_Click;
        //
        // DeleteColumnButton
        //
        DeleteColumnButton.Name = "DeleteColumnButton";
        DeleteColumnButton.Text = "Delete column";
        DeleteColumnButton.ToolTipText = "Delete the column chosen; the last column stays";
        DeleteColumnButton.Click += DeleteColumnButton_Click;
        //
        // HeaderSeparator
        //
        HeaderSeparator.Name = "HeaderSeparator";
        //
        // HeaderButton
        //
        HeaderButton.CheckOnClick = true;
        HeaderButton.Name = "HeaderButton";
        HeaderButton.Text = "Header row";
        HeaderButton.ToolTipText = "The first row in bold, on the header fill";
        HeaderButton.CheckedChanged += HeaderButton_CheckedChanged;
        //
        // Grid
        //
        Grid.AllowUserToAddRows = false;
        Grid.AllowUserToDeleteRows = false;
        Grid.AllowUserToResizeRows = false;
        Grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        Grid.BackgroundColor = SystemColors.Window;
        Grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        Grid.Dock = DockStyle.Fill;
        Grid.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
        Grid.Location = new Point(0, 25);
        Grid.Name = "Grid";
        Grid.RowHeadersWidth = 44;
        Grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        Grid.Size = new Size(720, 326);
        Grid.TabIndex = 1;
        Grid.CellValueChanged += Grid_CellValueChanged;
        Grid.EditingControlShowing += Grid_EditingControlShowing;
        //
        // HintLabel
        //
        HintLabel.Dock = DockStyle.Bottom;
        HintLabel.Location = new Point(0, 351);
        HintLabel.Name = "HintLabel";
        HintLabel.Padding = new Padding(6, 4, 6, 0);
        HintLabel.Size = new Size(720, 24);
        HintLabel.TabIndex = 2;
        HintLabel.Text = "Type in a cell, or F2. Tab: the next cell, a new row after the last. Shift+Enter: a new line in the cell. Ctrl+Enter: OK.";
        //
        // BottomPanel
        //
        BottomPanel.Controls.Add(OkButton);
        BottomPanel.Controls.Add(CancelDialogButton);
        BottomPanel.Controls.Add(ApplyButton);
        BottomPanel.Dock = DockStyle.Bottom;
        BottomPanel.Location = new Point(0, 375);
        BottomPanel.Name = "BottomPanel";
        BottomPanel.Padding = new Padding(6);
        BottomPanel.Size = new Size(720, 44);
        BottomPanel.TabIndex = 3;
        //
        // OkButton
        //
        OkButton.DialogResult = DialogResult.OK;
        OkButton.Dock = DockStyle.Right;
        OkButton.Location = new Point(444, 6);
        OkButton.Name = "OkButton";
        OkButton.Size = new Size(90, 32);
        OkButton.TabIndex = 0;
        OkButton.Text = "OK";
        OkButton.UseVisualStyleBackColor = true;
        //
        // CancelDialogButton
        //
        CancelDialogButton.DialogResult = DialogResult.Cancel;
        CancelDialogButton.Dock = DockStyle.Right;
        CancelDialogButton.Location = new Point(534, 6);
        CancelDialogButton.Name = "CancelDialogButton";
        CancelDialogButton.Size = new Size(90, 32);
        CancelDialogButton.TabIndex = 1;
        CancelDialogButton.Text = "Cancel";
        CancelDialogButton.UseVisualStyleBackColor = true;
        //
        // ApplyButton
        //
        ApplyButton.Dock = DockStyle.Right;
        ApplyButton.Location = new Point(624, 6);
        ApplyButton.Name = "ApplyButton";
        ApplyButton.Size = new Size(90, 32);
        ApplyButton.TabIndex = 2;
        ApplyButton.Text = "&Apply";
        ApplyButton.UseVisualStyleBackColor = true;
        ApplyButton.Click += ApplyButton_Click;
        //
        // DiagramTableForm
        //
        AcceptButton = null;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = CancelDialogButton;
        ClientSize = new Size(720, 419);
        Controls.Add(Grid);
        Controls.Add(HintLabel);
        Controls.Add(BottomPanel);
        Controls.Add(Tools);
        MinimizeBox = false;
        MinimumSize = new Size(560, 300);
        Name = "DiagramTableForm";
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Table";
        FormClosing += DiagramTableForm_FormClosing;
        Tools.ResumeLayout(false);
        Tools.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)Grid).EndInit();
        BottomPanel.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ToolStrip Tools;
    private ToolStripButton RowAboveButton;
    private ToolStripButton RowBelowButton;
    private ToolStripButton ColumnLeftButton;
    private ToolStripButton ColumnRightButton;
    private ToolStripSeparator ToolsSeparator;
    private ToolStripButton DeleteRowButton;
    private ToolStripButton DeleteColumnButton;
    private ToolStripSeparator HeaderSeparator;
    private ToolStripButton HeaderButton;
    private DataGridView Grid;
    private Label HintLabel;
    private Panel BottomPanel;
    private Button OkButton;
    private Button CancelDialogButton;
    private Button ApplyButton;
}
