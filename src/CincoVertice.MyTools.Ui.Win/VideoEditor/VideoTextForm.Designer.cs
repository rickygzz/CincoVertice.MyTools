namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

partial class VideoTextForm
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
        LayoutTable = new TableLayoutPanel();
        TextLabel = new Label();
        WordsBox = new TextBox();
        StylePanel = new FlowLayoutPanel();
        SizeLabel = new Label();
        SizeBox = new NumericUpDown();
        SizeUnitLabel = new Label();
        ColorButton = new Button();
        BackgroundBox = new CheckBox();
        ButtonsPanel = new FlowLayoutPanel();
        CancelTextButton = new Button();
        OkButton = new Button();
        LayoutTable.SuspendLayout();
        StylePanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)SizeBox).BeginInit();
        ButtonsPanel.SuspendLayout();
        SuspendLayout();
        //
        // LayoutTable: one row each, every row as high as what it holds but the text box's, which takes the rest
        //
        LayoutTable.ColumnCount = 1;
        LayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        LayoutTable.Controls.Add(TextLabel, 0, 0);
        LayoutTable.Controls.Add(WordsBox, 0, 1);
        LayoutTable.Controls.Add(StylePanel, 0, 2);
        LayoutTable.Controls.Add(BackgroundBox, 0, 3);
        LayoutTable.Controls.Add(ButtonsPanel, 0, 4);
        LayoutTable.Dock = DockStyle.Fill;
        LayoutTable.Name = "LayoutTable";
        LayoutTable.Padding = new Padding(9);
        LayoutTable.RowCount = 5;
        LayoutTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        LayoutTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        LayoutTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        LayoutTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        LayoutTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        LayoutTable.TabIndex = 0;
        //
        // TextLabel
        //
        TextLabel.AutoSize = true;
        TextLabel.Name = "TextLabel";
        TextLabel.Text = "&What it says (Enter for a new line, Ctrl+Enter for OK):";
        //
        // WordsBox
        //
        WordsBox.AcceptsReturn = true;
        WordsBox.Dock = DockStyle.Fill;
        WordsBox.Font = new Font("Segoe UI", 11F);
        WordsBox.MinimumSize = new Size(0, 60);
        WordsBox.Multiline = true;
        WordsBox.Name = "WordsBox";
        WordsBox.ScrollBars = ScrollBars.Vertical;
        WordsBox.TabIndex = 0;
        //
        // StylePanel: size and color on one line
        //
        StylePanel.AutoSize = true;
        StylePanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        StylePanel.Controls.Add(SizeLabel);
        StylePanel.Controls.Add(SizeBox);
        StylePanel.Controls.Add(SizeUnitLabel);
        StylePanel.Controls.Add(ColorButton);
        StylePanel.Dock = DockStyle.Fill;
        StylePanel.Margin = new Padding(0, 6, 0, 0);
        StylePanel.Name = "StylePanel";
        StylePanel.TabIndex = 1;
        StylePanel.WrapContents = false;
        //
        // SizeLabel (anchored left only, so the row centers it)
        //
        SizeLabel.Anchor = AnchorStyles.Left;
        SizeLabel.AutoSize = true;
        SizeLabel.Name = "SizeLabel";
        SizeLabel.Text = "&Size:";
        //
        // SizeBox
        //
        SizeBox.Anchor = AnchorStyles.Left;
        SizeBox.Maximum = new decimal(new int[] { 50, 0, 0, 0 });
        SizeBox.Minimum = new decimal(new int[] { 2, 0, 0, 0 });
        SizeBox.Name = "SizeBox";
        SizeBox.Size = new Size(56, 23);
        SizeBox.TabIndex = 0;
        SizeBox.Value = new decimal(new int[] { 7, 0, 0, 0 });
        //
        // SizeUnitLabel
        //
        SizeUnitLabel.Anchor = AnchorStyles.Left;
        SizeUnitLabel.AutoSize = true;
        SizeUnitLabel.Margin = new Padding(3, 0, 18, 0);
        SizeUnitLabel.Name = "SizeUnitLabel";
        SizeUnitLabel.Text = "% of the picture's height";
        //
        // ColorButton
        //
        ColorButton.Anchor = AnchorStyles.Left;
        ColorButton.AutoSize = true;
        ColorButton.MinimumSize = new Size(90, 27);
        ColorButton.Name = "ColorButton";
        ColorButton.TabIndex = 1;
        ColorButton.Text = "&Color...";
        ColorButton.TextImageRelation = TextImageRelation.ImageBeforeText;
        ColorButton.UseVisualStyleBackColor = true;
        ColorButton.Click += ColorButton_Click;
        //
        // BackgroundBox
        //
        BackgroundBox.AutoSize = true;
        BackgroundBox.Margin = new Padding(3, 8, 3, 3);
        BackgroundBox.Name = "BackgroundBox";
        BackgroundBox.TabIndex = 2;
        BackgroundBox.Text = "&Dark box behind it, so it reads over any picture";
        BackgroundBox.UseVisualStyleBackColor = true;
        //
        // ButtonsPanel: OK and Cancel at the right
        //
        ButtonsPanel.AutoSize = true;
        ButtonsPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ButtonsPanel.Controls.Add(CancelTextButton);
        ButtonsPanel.Controls.Add(OkButton);
        ButtonsPanel.Dock = DockStyle.Fill;
        ButtonsPanel.FlowDirection = FlowDirection.RightToLeft;
        ButtonsPanel.Margin = new Padding(0, 6, 0, 0);
        ButtonsPanel.Name = "ButtonsPanel";
        ButtonsPanel.TabIndex = 3;
        ButtonsPanel.WrapContents = false;
        //
        // CancelTextButton
        //
        CancelTextButton.AutoSize = true;
        CancelTextButton.DialogResult = DialogResult.Cancel;
        CancelTextButton.MinimumSize = new Size(75, 27);
        CancelTextButton.Name = "CancelTextButton";
        CancelTextButton.TabIndex = 1;
        CancelTextButton.Text = "Cancel";
        CancelTextButton.UseVisualStyleBackColor = true;
        //
        // OkButton
        //
        OkButton.AutoSize = true;
        OkButton.DialogResult = DialogResult.OK;
        OkButton.MinimumSize = new Size(75, 27);
        OkButton.Name = "OkButton";
        OkButton.TabIndex = 0;
        OkButton.Text = "OK";
        OkButton.UseVisualStyleBackColor = true;
        //
        // VideoTextForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = CancelTextButton;
        ClientSize = new Size(480, 260);
        Controls.Add(LayoutTable);
        MaximizeBox = false;
        MinimizeBox = false;
        MinimumSize = new Size(440, 260);
        Name = "VideoTextForm";
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Text";
        LayoutTable.ResumeLayout(false);
        LayoutTable.PerformLayout();
        StylePanel.ResumeLayout(false);
        StylePanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)SizeBox).EndInit();
        ButtonsPanel.ResumeLayout(false);
        ButtonsPanel.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private TableLayoutPanel LayoutTable;
    private Label TextLabel;
    private TextBox WordsBox;
    private FlowLayoutPanel StylePanel;
    private Label SizeLabel;
    private NumericUpDown SizeBox;
    private Label SizeUnitLabel;
    private Button ColorButton;
    private CheckBox BackgroundBox;
    private FlowLayoutPanel ButtonsPanel;
    private Button CancelTextButton;
    private Button OkButton;
}
