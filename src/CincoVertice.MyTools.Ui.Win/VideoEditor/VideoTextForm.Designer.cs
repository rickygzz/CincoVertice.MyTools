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
        TextLabel = new Label();
        WordsBox = new TextBox();
        SizeLabel = new Label();
        SizeBox = new NumericUpDown();
        SizeUnitLabel = new Label();
        ColorButton = new Button();
        BackgroundBox = new CheckBox();
        OkButton = new Button();
        CancelTextButton = new Button();
        ((System.ComponentModel.ISupportInitialize)SizeBox).BeginInit();
        SuspendLayout();
        //
        // TextLabel
        //
        TextLabel.AutoSize = true;
        TextLabel.Location = new Point(12, 12);
        TextLabel.Name = "TextLabel";
        TextLabel.Text = "&What it says (Enter for a new line, Ctrl+Enter for OK):";
        //
        // WordsBox
        //
        WordsBox.AcceptsReturn = true;
        WordsBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        WordsBox.Font = new Font("Segoe UI", 11F);
        WordsBox.Location = new Point(12, 34);
        WordsBox.Multiline = true;
        WordsBox.Name = "WordsBox";
        WordsBox.ScrollBars = ScrollBars.Vertical;
        WordsBox.Size = new Size(456, 96);
        WordsBox.TabIndex = 0;
        //
        // SizeLabel
        //
        SizeLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        SizeLabel.AutoSize = true;
        SizeLabel.Location = new Point(12, 147);
        SizeLabel.Name = "SizeLabel";
        SizeLabel.Text = "&Size:";
        //
        // SizeBox
        //
        SizeBox.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        SizeBox.Location = new Point(56, 144);
        SizeBox.Maximum = new decimal(new int[] { 50, 0, 0, 0 });
        SizeBox.Minimum = new decimal(new int[] { 2, 0, 0, 0 });
        SizeBox.Name = "SizeBox";
        SizeBox.Size = new Size(56, 23);
        SizeBox.TabIndex = 1;
        SizeBox.Value = new decimal(new int[] { 7, 0, 0, 0 });
        //
        // SizeUnitLabel
        //
        SizeUnitLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        SizeUnitLabel.AutoSize = true;
        SizeUnitLabel.Location = new Point(116, 147);
        SizeUnitLabel.Name = "SizeUnitLabel";
        SizeUnitLabel.Text = "% of the picture's height";
        //
        // ColorButton
        //
        ColorButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        ColorButton.Location = new Point(270, 142);
        ColorButton.Name = "ColorButton";
        ColorButton.Size = new Size(90, 27);
        ColorButton.TabIndex = 2;
        ColorButton.Text = "&Color...";
        ColorButton.TextImageRelation = TextImageRelation.ImageBeforeText;
        ColorButton.UseVisualStyleBackColor = true;
        ColorButton.Click += ColorButton_Click;
        //
        // BackgroundBox
        //
        BackgroundBox.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        BackgroundBox.AutoSize = true;
        BackgroundBox.Location = new Point(12, 180);
        BackgroundBox.Name = "BackgroundBox";
        BackgroundBox.TabIndex = 3;
        BackgroundBox.Text = "&Dark box behind it, so it reads over any picture";
        BackgroundBox.UseVisualStyleBackColor = true;
        //
        // OkButton
        //
        OkButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        OkButton.DialogResult = DialogResult.OK;
        OkButton.Location = new Point(312, 212);
        OkButton.Name = "OkButton";
        OkButton.Size = new Size(75, 27);
        OkButton.TabIndex = 4;
        OkButton.Text = "OK";
        OkButton.UseVisualStyleBackColor = true;
        //
        // CancelTextButton
        //
        CancelTextButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        CancelTextButton.DialogResult = DialogResult.Cancel;
        CancelTextButton.Location = new Point(393, 212);
        CancelTextButton.Name = "CancelTextButton";
        CancelTextButton.Size = new Size(75, 27);
        CancelTextButton.TabIndex = 5;
        CancelTextButton.Text = "Cancel";
        CancelTextButton.UseVisualStyleBackColor = true;
        //
        // VideoTextForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = CancelTextButton;
        ClientSize = new Size(480, 251);
        Controls.Add(TextLabel);
        Controls.Add(WordsBox);
        Controls.Add(SizeLabel);
        Controls.Add(SizeBox);
        Controls.Add(SizeUnitLabel);
        Controls.Add(ColorButton);
        Controls.Add(BackgroundBox);
        Controls.Add(OkButton);
        Controls.Add(CancelTextButton);
        MaximizeBox = false;
        MinimizeBox = false;
        MinimumSize = new Size(440, 260);
        Name = "VideoTextForm";
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Text";
        ((System.ComponentModel.ISupportInitialize)SizeBox).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label TextLabel;
    private TextBox WordsBox;
    private Label SizeLabel;
    private NumericUpDown SizeBox;
    private Label SizeUnitLabel;
    private Button ColorButton;
    private CheckBox BackgroundBox;
    private Button OkButton;
    private Button CancelTextButton;
}
