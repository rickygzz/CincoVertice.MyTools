namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

partial class VideoWaitsForm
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
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        HintLabel = new Label();
        SpeedUpRadio = new RadioButton();
        SpeedBox = new ComboBox();
        CutRadio = new RadioButton();
        KeepLabel = new Label();
        KeepBox = new NumericUpDown();
        KeepUnitLabel = new Label();
        MinLabel = new Label();
        MinBox = new NumericUpDown();
        MinUnitLabel = new Label();
        DescriptionLabel = new Label();
        OkButton = new Button();
        CancelDialogButton = new Button();
        ((System.ComponentModel.ISupportInitialize)KeepBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)MinBox).BeginInit();
        SuspendLayout();
        //
        // HintLabel
        //
        HintLabel.Location = new Point(12, 12);
        HintLabel.Name = "HintLabel";
        HintLabel.Size = new Size(436, 38);
        HintLabel.TabIndex = 0;
        HintLabel.Text = "Where the picture doesn't change, as while waiting for a download. They're marked on the timeline.";
        //
        // SpeedUpRadio
        //
        SpeedUpRadio.AutoSize = true;
        SpeedUpRadio.Checked = true;
        SpeedUpRadio.Location = new Point(12, 58);
        SpeedUpRadio.Name = "SpeedUpRadio";
        SpeedUpRadio.Size = new Size(130, 24);
        SpeedUpRadio.TabIndex = 1;
        SpeedUpRadio.TabStop = true;
        SpeedUpRadio.Text = "&Speed them up to";
        SpeedUpRadio.UseVisualStyleBackColor = true;
        SpeedUpRadio.CheckedChanged += Choice_Changed;
        //
        // SpeedBox
        //
        SpeedBox.DropDownStyle = ComboBoxStyle.DropDownList;
        SpeedBox.FlatStyle = FlatStyle.System;
        SpeedBox.Location = new Point(168, 56);
        SpeedBox.Name = "SpeedBox";
        SpeedBox.Size = new Size(80, 28);
        SpeedBox.TabIndex = 2;
        SpeedBox.SelectedIndexChanged += Choice_Changed;
        //
        // CutRadio
        //
        CutRadio.AutoSize = true;
        CutRadio.Location = new Point(12, 90);
        CutRadio.Name = "CutRadio";
        CutRadio.Size = new Size(116, 24);
        CutRadio.TabIndex = 3;
        CutRadio.Text = "&Cut them out";
        CutRadio.UseVisualStyleBackColor = true;
        CutRadio.CheckedChanged += Choice_Changed;
        //
        // KeepLabel
        //
        KeepLabel.AutoSize = true;
        KeepLabel.Location = new Point(12, 130);
        KeepLabel.Name = "KeepLabel";
        KeepLabel.Size = new Size(140, 20);
        KeepLabel.TabIndex = 4;
        KeepLabel.Text = "&Keep at each end:";
        //
        // KeepBox
        //
        KeepBox.DecimalPlaces = 1;
        KeepBox.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
        KeepBox.Location = new Point(168, 128);
        KeepBox.Maximum = new decimal(new int[] { 5, 0, 0, 0 });
        KeepBox.Name = "KeepBox";
        KeepBox.Size = new Size(80, 27);
        KeepBox.TabIndex = 5;
        KeepBox.ValueChanged += Choice_Changed;
        //
        // KeepUnitLabel
        //
        KeepUnitLabel.AutoSize = true;
        KeepUnitLabel.Location = new Point(254, 130);
        KeepUnitLabel.Name = "KeepUnitLabel";
        KeepUnitLabel.Size = new Size(15, 20);
        KeepUnitLabel.TabIndex = 6;
        KeepUnitLabel.Text = "s";
        //
        // MinLabel
        //
        MinLabel.AutoSize = true;
        MinLabel.Location = new Point(12, 164);
        MinLabel.Name = "MinLabel";
        MinLabel.Size = new Size(150, 20);
        MinLabel.TabIndex = 7;
        MinLabel.Text = "&Only waits of at least:";
        //
        // MinBox
        //
        MinBox.DecimalPlaces = 1;
        MinBox.Increment = new decimal(new int[] { 5, 0, 0, 65536 });
        MinBox.Location = new Point(168, 162);
        MinBox.Maximum = new decimal(new int[] { 600, 0, 0, 0 });
        MinBox.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        MinBox.Name = "MinBox";
        MinBox.Size = new Size(80, 27);
        MinBox.TabIndex = 8;
        MinBox.Value = new decimal(new int[] { 2, 0, 0, 0 });
        MinBox.ValueChanged += Choice_Changed;
        //
        // MinUnitLabel
        //
        MinUnitLabel.AutoSize = true;
        MinUnitLabel.Location = new Point(254, 164);
        MinUnitLabel.Name = "MinUnitLabel";
        MinUnitLabel.Size = new Size(15, 20);
        MinUnitLabel.TabIndex = 9;
        MinUnitLabel.Text = "s";
        //
        // DescriptionLabel
        //
        DescriptionLabel.Location = new Point(12, 202);
        DescriptionLabel.Name = "DescriptionLabel";
        DescriptionLabel.Size = new Size(436, 44);
        DescriptionLabel.TabIndex = 10;
        //
        // OkButton
        //
        OkButton.DialogResult = DialogResult.OK;
        OkButton.Location = new Point(262, 254);
        OkButton.Name = "OkButton";
        OkButton.Size = new Size(90, 32);
        OkButton.TabIndex = 11;
        OkButton.Text = "OK";
        OkButton.UseVisualStyleBackColor = true;
        //
        // CancelDialogButton
        //
        CancelDialogButton.DialogResult = DialogResult.Cancel;
        CancelDialogButton.Location = new Point(358, 254);
        CancelDialogButton.Name = "CancelDialogButton";
        CancelDialogButton.Size = new Size(90, 32);
        CancelDialogButton.TabIndex = 12;
        CancelDialogButton.Text = "Cancel";
        CancelDialogButton.UseVisualStyleBackColor = true;
        //
        // VideoWaitsForm
        //
        AcceptButton = OkButton;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = CancelDialogButton;
        ClientSize = new Size(460, 298);
        Controls.Add(HintLabel);
        Controls.Add(SpeedUpRadio);
        Controls.Add(SpeedBox);
        Controls.Add(CutRadio);
        Controls.Add(KeepLabel);
        Controls.Add(KeepBox);
        Controls.Add(KeepUnitLabel);
        Controls.Add(MinLabel);
        Controls.Add(MinBox);
        Controls.Add(MinUnitLabel);
        Controls.Add(DescriptionLabel);
        Controls.Add(OkButton);
        Controls.Add(CancelDialogButton);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "VideoWaitsForm";
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Waits";
        ((System.ComponentModel.ISupportInitialize)KeepBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)MinBox).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label HintLabel;
    private RadioButton SpeedUpRadio;
    private ComboBox SpeedBox;
    private RadioButton CutRadio;
    private Label KeepLabel;
    private NumericUpDown KeepBox;
    private Label KeepUnitLabel;
    private Label MinLabel;
    private NumericUpDown MinBox;
    private Label MinUnitLabel;
    private Label DescriptionLabel;
    private Button OkButton;
    private Button CancelDialogButton;
}
