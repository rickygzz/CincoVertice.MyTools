namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

partial class VideoSaveForm
{
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        AboutLabel = new Label();
        FormatLabel = new Label();
        Mp4Radio = new RadioButton();
        GifRadio = new RadioButton();
        SizeLabel = new Label();
        SizeBox = new ComboBox();
        RateLabel = new Label();
        RateBox = new ComboBox();
        QualityLabel = new Label();
        QualityBox = new ComboBox();
        TargetLabel = new Label();
        TargetBox = new NumericUpDown();
        TargetUnitLabel = new Label();
        EstimateLabel = new Label();
        SaveButton = new Button();
        CancelDialogButton = new Button();
        MeasureTimer = new System.Windows.Forms.Timer(components);
        ((System.ComponentModel.ISupportInitialize)TargetBox).BeginInit();
        SuspendLayout();
        //
        // AboutLabel
        //
        AboutLabel.Location = new Point(12, 12);
        AboutLabel.Name = "AboutLabel";
        AboutLabel.Size = new Size(436, 40);
        AboutLabel.TabIndex = 0;
        //
        // FormatLabel
        //
        FormatLabel.AutoSize = true;
        FormatLabel.Location = new Point(12, 62);
        FormatLabel.Name = "FormatLabel";
        FormatLabel.Size = new Size(59, 20);
        FormatLabel.TabIndex = 1;
        FormatLabel.Text = "Format:";
        //
        // Mp4Radio
        //
        Mp4Radio.AutoSize = true;
        Mp4Radio.Checked = true;
        Mp4Radio.Location = new Point(140, 60);
        Mp4Radio.Name = "Mp4Radio";
        Mp4Radio.Size = new Size(102, 24);
        Mp4Radio.TabIndex = 2;
        Mp4Radio.TabStop = true;
        Mp4Radio.Text = "&MP4 video";
        Mp4Radio.UseVisualStyleBackColor = true;
        Mp4Radio.CheckedChanged += Format_Changed;
        //
        // GifRadio
        //
        GifRadio.AutoSize = true;
        GifRadio.Location = new Point(260, 60);
        GifRadio.Name = "GifRadio";
        GifRadio.Size = new Size(126, 24);
        GifRadio.TabIndex = 3;
        GifRadio.Text = "&GIF animation";
        GifRadio.UseVisualStyleBackColor = true;
        GifRadio.CheckedChanged += Format_Changed;
        //
        // SizeLabel
        //
        SizeLabel.AutoSize = true;
        SizeLabel.Location = new Point(12, 96);
        SizeLabel.Name = "SizeLabel";
        SizeLabel.Size = new Size(92, 20);
        SizeLabel.TabIndex = 4;
        SizeLabel.Text = "Picture &size:";
        //
        // SizeBox
        //
        SizeBox.DropDownStyle = ComboBoxStyle.DropDownList;
        SizeBox.FlatStyle = FlatStyle.System;
        SizeBox.Location = new Point(140, 92);
        SizeBox.Name = "SizeBox";
        SizeBox.Size = new Size(220, 28);
        SizeBox.TabIndex = 5;
        SizeBox.SelectedIndexChanged += Choice_Changed;
        //
        // RateLabel
        //
        RateLabel.AutoSize = true;
        RateLabel.Location = new Point(12, 130);
        RateLabel.Name = "RateLabel";
        RateLabel.Size = new Size(84, 20);
        RateLabel.TabIndex = 6;
        RateLabel.Text = "&Frame rate:";
        //
        // RateBox
        //
        RateBox.DropDownStyle = ComboBoxStyle.DropDownList;
        RateBox.FlatStyle = FlatStyle.System;
        RateBox.Location = new Point(140, 126);
        RateBox.Name = "RateBox";
        RateBox.Size = new Size(220, 28);
        RateBox.TabIndex = 7;
        RateBox.SelectedIndexChanged += Choice_Changed;
        //
        // QualityLabel
        //
        QualityLabel.AutoSize = true;
        QualityLabel.Location = new Point(12, 164);
        QualityLabel.Name = "QualityLabel";
        QualityLabel.Size = new Size(60, 20);
        QualityLabel.TabIndex = 8;
        QualityLabel.Text = "&Quality:";
        //
        // QualityBox
        //
        QualityBox.DropDownStyle = ComboBoxStyle.DropDownList;
        QualityBox.FlatStyle = FlatStyle.System;
        QualityBox.Location = new Point(140, 160);
        QualityBox.Name = "QualityBox";
        QualityBox.Size = new Size(220, 28);
        QualityBox.TabIndex = 9;
        QualityBox.SelectedIndexChanged += Choice_Changed;
        //
        // TargetLabel
        //
        TargetLabel.AutoSize = true;
        TargetLabel.Location = new Point(12, 198);
        TargetLabel.Name = "TargetLabel";
        TargetLabel.Size = new Size(48, 20);
        TargetLabel.TabIndex = 10;
        TargetLabel.Text = "Fi&t in:";
        //
        // TargetBox
        //
        TargetBox.DecimalPlaces = 1;
        TargetBox.Location = new Point(140, 196);
        TargetBox.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
        TargetBox.Minimum = new decimal(new int[] { 1, 0, 0, 65536 });
        TargetBox.Name = "TargetBox";
        TargetBox.Size = new Size(100, 27);
        TargetBox.TabIndex = 11;
        TargetBox.Value = new decimal(new int[] { 25, 0, 0, 0 });
        TargetBox.ValueChanged += Choice_Changed;
        //
        // TargetUnitLabel
        //
        TargetUnitLabel.AutoSize = true;
        TargetUnitLabel.Location = new Point(246, 198);
        TargetUnitLabel.Name = "TargetUnitLabel";
        TargetUnitLabel.Size = new Size(31, 20);
        TargetUnitLabel.TabIndex = 12;
        TargetUnitLabel.Text = "MB";
        //
        // EstimateLabel
        //
        EstimateLabel.Location = new Point(12, 236);
        EstimateLabel.Name = "EstimateLabel";
        EstimateLabel.Size = new Size(436, 44);
        EstimateLabel.TabIndex = 13;
        //
        // SaveButton
        //
        SaveButton.DialogResult = DialogResult.OK;
        SaveButton.Location = new Point(262, 288);
        SaveButton.Name = "SaveButton";
        SaveButton.Size = new Size(90, 32);
        SaveButton.TabIndex = 14;
        SaveButton.Text = "Save as...";
        SaveButton.UseVisualStyleBackColor = true;
        //
        // CancelDialogButton
        //
        CancelDialogButton.DialogResult = DialogResult.Cancel;
        CancelDialogButton.Location = new Point(358, 288);
        CancelDialogButton.Name = "CancelDialogButton";
        CancelDialogButton.Size = new Size(90, 32);
        CancelDialogButton.TabIndex = 15;
        CancelDialogButton.Text = "Cancel";
        CancelDialogButton.UseVisualStyleBackColor = true;
        //
        // MeasureTimer
        //
        MeasureTimer.Interval = 400;
        MeasureTimer.Tick += MeasureTimer_Tick;
        //
        // VideoSaveForm
        //
        AcceptButton = SaveButton;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = CancelDialogButton;
        ClientSize = new Size(460, 332);
        Controls.Add(AboutLabel);
        Controls.Add(FormatLabel);
        Controls.Add(Mp4Radio);
        Controls.Add(GifRadio);
        Controls.Add(SizeLabel);
        Controls.Add(SizeBox);
        Controls.Add(RateLabel);
        Controls.Add(RateBox);
        Controls.Add(QualityLabel);
        Controls.Add(QualityBox);
        Controls.Add(TargetLabel);
        Controls.Add(TargetBox);
        Controls.Add(TargetUnitLabel);
        Controls.Add(EstimateLabel);
        Controls.Add(SaveButton);
        Controls.Add(CancelDialogButton);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "VideoSaveForm";
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Save the video";
        FormClosed += VideoSaveForm_FormClosed;
        ((System.ComponentModel.ISupportInitialize)TargetBox).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label AboutLabel;
    private Label FormatLabel;
    private RadioButton Mp4Radio;
    private RadioButton GifRadio;
    private Label SizeLabel;
    private ComboBox SizeBox;
    private Label RateLabel;
    private ComboBox RateBox;
    private Label QualityLabel;
    private ComboBox QualityBox;
    private Label TargetLabel;
    private NumericUpDown TargetBox;
    private Label TargetUnitLabel;
    private Label EstimateLabel;
    private Button SaveButton;
    private Button CancelDialogButton;
    private System.Windows.Forms.Timer MeasureTimer;
}
