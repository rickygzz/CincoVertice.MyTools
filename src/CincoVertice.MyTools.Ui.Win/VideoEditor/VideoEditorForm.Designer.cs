namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

partial class VideoEditorForm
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
        OpenButton = new ToolStripButton();
        OpenSeparator = new ToolStripSeparator();
        PlayButton = new ToolStripButton();
        PlaySeparator = new ToolStripSeparator();
        SplitButton = new ToolStripButton();
        DeleteButton = new ToolStripButton();
        SpeedButton = new ToolStripDropDownButton();
        AddVideoButton = new ToolStripButton();
        FindWaitsButton = new ToolStripButton();
        DrawButton = new ToolStripButton();
        AddSoundButton = new ToolStripButton();
        RecordVoiceButton = new ToolStripButton();
        VolumeButton = new ToolStripDropDownButton();
        EditSeparator = new ToolStripSeparator();
        UndoButton = new ToolStripButton();
        RedoButton = new ToolStripButton();
        UndoSeparator = new ToolStripSeparator();
        ExportButton = new ToolStripButton();
        ExportProgress = new ToolStripProgressBar();
        CancelExportButton = new ToolStripButton();
        FrameBox = new PictureBox();
        Timeline = new VideoTimelineControl();
        StatusBar = new StatusStrip();
        StatusLabel = new ToolStripStatusLabel();
        NoticeLabel = new ToolStripStatusLabel();
        PlaybackTimer = new System.Windows.Forms.Timer(components);
        NoticeTimer = new System.Windows.Forms.Timer(components);
        MainMenu = new MenuStrip();
        ViewMenu = new ToolStripMenuItem();
        TimeBarItem = new ToolStripMenuItem();
        ViewSeparator = new ToolStripSeparator();
        ZoomInItem = new ToolStripMenuItem();
        ZoomOutItem = new ToolStripMenuItem();
        ZoomToFitItem = new ToolStripMenuItem();
        SnapItem = new ToolStripMenuItem();
        TimeBar = new FlowLayoutPanel();
        StartLabel = new Label();
        StartBox = new VideoTimeBox();
        PlayheadLabel = new Label();
        PlayheadBox = new VideoTimeBox();
        EndLabel = new Label();
        EndBox = new VideoTimeBox();
        SelectionLengthLabel = new Label();
        ItemTimesPanel = new FlowLayoutPanel();
        ItemLabel = new Label();
        ItemStartBox = new VideoTimeBox();
        ItemToLabel = new Label();
        ItemEndBox = new VideoTimeBox();
        MainMenu.SuspendLayout();
        TimeBar.SuspendLayout();
        ItemTimesPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)StartBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)PlayheadBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)EndBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)ItemStartBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)ItemEndBox).BeginInit();
        Tools.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)FrameBox).BeginInit();
        StatusBar.SuspendLayout();
        SuspendLayout();
        //
        // MainMenu
        //
        MainMenu.Items.AddRange(new ToolStripItem[] { ViewMenu });
        MainMenu.Name = "MainMenu";
        MainMenu.TabIndex = 5;
        //
        // ViewMenu
        //
        ViewMenu.DropDownItems.AddRange(new ToolStripItem[] { TimeBarItem, ViewSeparator, ZoomInItem, ZoomOutItem, ZoomToFitItem, SnapItem });
        ViewMenu.Name = "ViewMenu";
        ViewMenu.Text = "&View";
        //
        // TimeBarItem
        //
        TimeBarItem.Checked = true;
        TimeBarItem.CheckOnClick = true;
        TimeBarItem.CheckState = CheckState.Checked;
        TimeBarItem.Name = "TimeBarItem";
        TimeBarItem.Text = "&Time bar (start, playhead and end)";
        TimeBarItem.CheckedChanged += TimeBarItem_CheckedChanged;
        //
        // ZoomInItem
        //
        ZoomInItem.Name = "ZoomInItem";
        ZoomInItem.ShortcutKeyDisplayString = "Ctrl++";
        ZoomInItem.Text = "Zoom &in (Ctrl+wheel)";
        ZoomInItem.Click += ZoomInItem_Click;
        //
        // ZoomOutItem
        //
        ZoomOutItem.Name = "ZoomOutItem";
        ZoomOutItem.ShortcutKeyDisplayString = "Ctrl+-";
        ZoomOutItem.Text = "Zoom &out";
        ZoomOutItem.Click += ZoomOutItem_Click;
        //
        // ZoomToFitItem
        //
        ZoomToFitItem.Name = "ZoomToFitItem";
        ZoomToFitItem.ShortcutKeyDisplayString = "Ctrl+0";
        ZoomToFitItem.Text = "&Whole video";
        ZoomToFitItem.Click += ZoomToFitItem_Click;
        //
        // SnapItem
        //
        SnapItem.Checked = true;
        SnapItem.CheckOnClick = true;
        SnapItem.CheckState = CheckState.Checked;
        SnapItem.Name = "SnapItem";
        SnapItem.Text = "&Snap to edges, markers and the playhead (Shift while dragging: not)";
        SnapItem.CheckedChanged += SnapItem_CheckedChanged;
        //
        // TimeBar: the markers and the playhead as times, above the timeline
        //
        TimeBar.AutoSize = true;
        TimeBar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        TimeBar.BackColor = Color.FromArgb(32, 32, 32);
        TimeBar.Controls.Add(StartLabel);
        TimeBar.Controls.Add(StartBox);
        TimeBar.Controls.Add(PlayheadLabel);
        TimeBar.Controls.Add(PlayheadBox);
        TimeBar.Controls.Add(EndLabel);
        TimeBar.Controls.Add(EndBox);
        TimeBar.Controls.Add(SelectionLengthLabel);
        TimeBar.Controls.Add(ItemTimesPanel);
        TimeBar.Dock = DockStyle.Bottom;
        TimeBar.ForeColor = Color.Gainsboro;
        TimeBar.Name = "TimeBar";
        TimeBar.Padding = new Padding(9, 4, 9, 2);
        TimeBar.TabIndex = 4;
        TimeBar.WrapContents = false;
        //
        // StartLabel (anchored left only, so the row centers it)
        //
        StartLabel.Anchor = AnchorStyles.Left;
        StartLabel.AutoSize = true;
        StartLabel.Name = "StartLabel";
        StartLabel.Text = "St&art:";
        //
        // StartBox
        //
        StartBox.Anchor = AnchorStyles.Left;
        StartBox.Margin = new Padding(3, 3, 18, 3);
        StartBox.Name = "StartBox";
        StartBox.Size = new Size(96, 23);
        StartBox.TabIndex = 0;
        StartBox.TimeEntered += StartBox_TimeEntered;
        //
        // PlayheadLabel
        //
        PlayheadLabel.Anchor = AnchorStyles.Left;
        PlayheadLabel.AutoSize = true;
        PlayheadLabel.Name = "PlayheadLabel";
        PlayheadLabel.Text = "&Playhead:";
        //
        // PlayheadBox
        //
        PlayheadBox.Anchor = AnchorStyles.Left;
        PlayheadBox.Margin = new Padding(3, 3, 18, 3);
        PlayheadBox.Name = "PlayheadBox";
        PlayheadBox.Size = new Size(96, 23);
        PlayheadBox.TabIndex = 1;
        PlayheadBox.TimeEntered += PlayheadBox_TimeEntered;
        //
        // EndLabel
        //
        EndLabel.Anchor = AnchorStyles.Left;
        EndLabel.AutoSize = true;
        EndLabel.Name = "EndLabel";
        EndLabel.Text = "&End:";
        //
        // EndBox
        //
        EndBox.Anchor = AnchorStyles.Left;
        EndBox.Name = "EndBox";
        EndBox.Size = new Size(96, 23);
        EndBox.TabIndex = 2;
        EndBox.TimeEntered += EndBox_TimeEntered;
        //
        // SelectionLengthLabel: how long what the markers keep plays
        //
        SelectionLengthLabel.Anchor = AnchorStyles.Left;
        SelectionLengthLabel.AutoSize = true;
        SelectionLengthLabel.Name = "SelectionLengthLabel";
        SelectionLengthLabel.Text = "Length: 0.00 s";
        //
        // ItemTimesPanel: shown only while a drawing, text or sound is selected. Shown and hidden as a whole:
        // controls of the time bar made visible one by one changed places (the labels swapped).
        //
        ItemTimesPanel.Anchor = AnchorStyles.Left;
        ItemTimesPanel.AutoSize = true;
        ItemTimesPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ItemTimesPanel.Controls.Add(ItemLabel);
        ItemTimesPanel.Controls.Add(ItemStartBox);
        ItemTimesPanel.Controls.Add(ItemToLabel);
        ItemTimesPanel.Controls.Add(ItemEndBox);
        ItemTimesPanel.Margin = new Padding(27, 0, 0, 0);
        ItemTimesPanel.Name = "ItemTimesPanel";
        ItemTimesPanel.TabIndex = 3;
        ItemTimesPanel.Visible = false;
        ItemTimesPanel.WrapContents = false;
        //
        // ItemLabel
        //
        ItemLabel.Anchor = AnchorStyles.Left;
        ItemLabel.AutoSize = true;
        ItemLabel.ForeColor = Color.FromArgb(255, 196, 0);
        ItemLabel.Name = "ItemLabel";
        ItemLabel.Text = "Drawing fro&m:";
        //
        // ItemStartBox
        //
        ItemStartBox.Anchor = AnchorStyles.Left;
        ItemStartBox.Name = "ItemStartBox";
        ItemStartBox.Size = new Size(96, 23);
        ItemStartBox.TabIndex = 0;
        ItemStartBox.TimeEntered += ItemStartBox_TimeEntered;
        //
        // ItemToLabel
        //
        ItemToLabel.Anchor = AnchorStyles.Left;
        ItemToLabel.AutoSize = true;
        ItemToLabel.Name = "ItemToLabel";
        ItemToLabel.Text = "&to:";
        //
        // ItemEndBox
        //
        ItemEndBox.Anchor = AnchorStyles.Left;
        ItemEndBox.Name = "ItemEndBox";
        ItemEndBox.Size = new Size(96, 23);
        ItemEndBox.TabIndex = 1;
        ItemEndBox.TimeEntered += ItemEndBox_TimeEntered;
        //
        // Tools
        //
        Tools.GripStyle = ToolStripGripStyle.Hidden;
        Tools.Items.AddRange(new ToolStripItem[] { OpenButton, OpenSeparator, PlayButton, PlaySeparator, SplitButton, DeleteButton, SpeedButton, FindWaitsButton, AddVideoButton, DrawButton, AddSoundButton, RecordVoiceButton, VolumeButton, EditSeparator, UndoButton, RedoButton, UndoSeparator, ExportButton, ExportProgress, CancelExportButton });
        Tools.Location = new Point(0, 0);
        Tools.Name = "Tools";
        Tools.Padding = new Padding(6, 2, 6, 2);
        Tools.Size = new Size(1000, 29);
        Tools.TabIndex = 0;
        //
        // OpenButton
        //
        OpenButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        OpenButton.Name = "OpenButton";
        OpenButton.Text = "Open...";
        OpenButton.ToolTipText = "Open a video (Ctrl+O). You can also drop one on the window";
        OpenButton.Click += OpenButton_Click;
        //
        // OpenSeparator
        //
        OpenSeparator.Name = "OpenSeparator";
        //
        // PlayButton
        //
        PlayButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        PlayButton.Name = "PlayButton";
        PlayButton.Text = "Play";
        PlayButton.ToolTipText = "Play or pause from the playhead (Space)";
        PlayButton.Click += PlayButton_Click;
        //
        // PlaySeparator
        //
        PlaySeparator.Name = "PlaySeparator";
        //
        // SplitButton
        //
        SplitButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        SplitButton.Name = "SplitButton";
        SplitButton.Text = "Split";
        SplitButton.ToolTipText = "Split the part at the playhead in two (S)";
        SplitButton.Click += SplitButton_Click;
        //
        // DeleteButton
        //
        DeleteButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        DeleteButton.Name = "DeleteButton";
        DeleteButton.Text = "Delete";
        DeleteButton.ToolTipText = "Delete the text or the part selected, or else the part at the playhead (Delete)";
        DeleteButton.Click += DeleteButton_Click;
        //
        // SpeedButton
        //
        SpeedButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        SpeedButton.Name = "SpeedButton";
        SpeedButton.Text = "Speed";
        SpeedButton.ToolTipText = "Play the part selected, or else the part at the playhead, faster or slower";
        SpeedButton.DropDownItemClicked += SpeedButton_DropDownItemClicked;
        //
        // FindWaitsButton
        //
        FindWaitsButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        FindWaitsButton.Name = "FindWaitsButton";
        FindWaitsButton.Text = "Find waits...";
        FindWaitsButton.ToolTipText = "Find where the picture doesn't change, as while waiting for a download, to speed it up or cut it (W)";
        FindWaitsButton.Click += FindWaitsButton_Click;
        //
        // AddVideoButton
        //
        AddVideoButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        AddVideoButton.Name = "AddVideoButton";
        AddVideoButton.Text = "Add video...";
        AddVideoButton.ToolTipText = "Put another video on the second track at the playhead: while it plays, it's what is seen and heard";
        AddVideoButton.Click += AddVideoButton_Click;
        //
        // DrawButton
        //
        DrawButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        DrawButton.Name = "DrawButton";
        DrawButton.Text = "Draw...";
        DrawButton.ToolTipText = "Draw over the frame at the playhead with the snip editor's tools: text, arrows, boxes, pens, steps, emoji, blur (D)";
        DrawButton.Click += DrawButton_Click;
        //
        // AddSoundButton
        //
        AddSoundButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        AddSoundButton.Name = "AddSoundButton";
        AddSoundButton.Text = "Add sound...";
        AddSoundButton.ToolTipText = "Add music or a voice from a sound file at the playhead; drag it on the timeline";
        AddSoundButton.Click += AddSoundButton_Click;
        //
        // RecordVoiceButton
        //
        RecordVoiceButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        RecordVoiceButton.Name = "RecordVoiceButton";
        RecordVoiceButton.Text = "Record voice";
        RecordVoiceButton.ToolTipText = "Record your voice from the microphone while the video plays without sound, from the playhead; press again to stop (R)";
        RecordVoiceButton.Click += RecordVoiceButton_Click;
        //
        // VolumeButton
        //
        VolumeButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        VolumeButton.Name = "VolumeButton";
        VolumeButton.Text = "Volume";
        VolumeButton.ToolTipText = "How loud the sound selected is, or else the video's own sound";
        VolumeButton.DropDownItemClicked += VolumeButton_DropDownItemClicked;
        //
        // EditSeparator
        //
        EditSeparator.Name = "EditSeparator";
        //
        // UndoButton
        //
        UndoButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        UndoButton.Name = "UndoButton";
        UndoButton.Text = "Undo";
        UndoButton.ToolTipText = "Undo (Ctrl+Z)";
        UndoButton.Click += UndoButton_Click;
        //
        // RedoButton
        //
        RedoButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        RedoButton.Name = "RedoButton";
        RedoButton.Text = "Redo";
        RedoButton.ToolTipText = "Redo (Ctrl+Y)";
        RedoButton.Click += RedoButton_Click;
        //
        // UndoSeparator
        //
        UndoSeparator.Name = "UndoSeparator";
        //
        // ExportButton
        //
        ExportButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ExportButton.Name = "ExportButton";
        ExportButton.Text = "Save as...";
        ExportButton.ToolTipText = "Save the parts kept as a new MP4 or GIF (Ctrl+S); the video opened stays as it was";
        ExportButton.Click += ExportButton_Click;
        //
        // ExportProgress
        //
        ExportProgress.Name = "ExportProgress";
        ExportProgress.Size = new Size(160, 22);
        ExportProgress.Visible = false;
        //
        // CancelExportButton
        //
        CancelExportButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        CancelExportButton.Name = "CancelExportButton";
        CancelExportButton.Text = "Cancel";
        CancelExportButton.ToolTipText = "Stop saving (Esc)";
        CancelExportButton.Visible = false;
        CancelExportButton.Click += CancelExportButton_Click;
        //
        // FrameBox
        //
        FrameBox.BackColor = Color.Black;
        FrameBox.Dock = DockStyle.Fill;
        FrameBox.Location = new Point(0, 29);
        FrameBox.Name = "FrameBox";
        FrameBox.Size = new Size(1000, 359);
        FrameBox.SizeMode = PictureBoxSizeMode.Zoom;
        FrameBox.TabIndex = 1;
        FrameBox.TabStop = false;
        FrameBox.Paint += FrameBox_Paint;
        FrameBox.MouseCaptureChanged += FrameBox_MouseCaptureChanged;
        FrameBox.MouseDoubleClick += FrameBox_MouseDoubleClick;
        FrameBox.MouseDown += FrameBox_MouseDown;
        FrameBox.MouseMove += FrameBox_MouseMove;
        FrameBox.MouseUp += FrameBox_MouseUp;
        //
        // Timeline
        //
        Timeline.Dock = DockStyle.Bottom;
        Timeline.Location = new Point(0, 338);
        Timeline.Name = "Timeline";
        Timeline.Size = new Size(1000, 260);
        Timeline.TabIndex = 2;
        Timeline.PlayheadMoved += Timeline_PlayheadMoved;
        Timeline.SegmentSelected += Timeline_SegmentSelected;
        Timeline.TrimRequested += Timeline_TrimRequested;
        Timeline.MarkerMoved += Timeline_MarkerMoved;
        Timeline.SplitAtMarkerRequested += Timeline_SplitAtMarkerRequested;
        Timeline.CutShadedRequested += Timeline_CutShadedRequested;
        Timeline.MarkersReset += Timeline_MarkersReset;
        Timeline.SectionDragged += Timeline_SectionDragged;
        Timeline.SplitSectionRequested += Timeline_SplitSectionRequested;
        Timeline.SegmentDeleteRequested += Timeline_SegmentDeleteRequested;
        Timeline.SplitRequested += Timeline_SplitRequested;
        Timeline.DrawingSelected += Timeline_DrawingSelected;
        Timeline.DrawingEditRequested += Timeline_DrawingEditRequested;
        Timeline.DrawingDragged += Timeline_DrawingDragged;
        Timeline.SoundSelected += Timeline_SoundSelected;
        Timeline.SoundDragged += Timeline_SoundDragged;
        Timeline.OverlaySelected += Timeline_OverlaySelected;
        Timeline.PartMoved += Timeline_PartMoved;
        Timeline.OverlayLookChanged += Timeline_OverlayLookChanged;
        Timeline.FadeRequested += Timeline_FadeRequested;
        //
        // StatusBar
        //
        StatusBar.Items.AddRange(new ToolStripItem[] { StatusLabel, NoticeLabel });
        StatusBar.Location = new Point(0, 598);
        StatusBar.Name = "StatusBar";
        StatusBar.Size = new Size(1000, 22);
        StatusBar.TabIndex = 3;
        //
        // StatusLabel
        //
        StatusLabel.Name = "StatusLabel";
        StatusLabel.Spring = true;
        StatusLabel.TextAlign = ContentAlignment.MiddleLeft;
        //
        // NoticeLabel
        //
        NoticeLabel.Name = "NoticeLabel";
        //
        // PlaybackTimer
        //
        PlaybackTimer.Interval = 15;
        PlaybackTimer.Tick += PlaybackTimer_Tick;
        //
        // NoticeTimer
        //
        NoticeTimer.Tick += NoticeTimer_Tick;
        //
        // VideoEditorForm
        //
        AllowDrop = true;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1000, 680);
        Controls.Add(FrameBox);
        Controls.Add(TimeBar);
        Controls.Add(Timeline);
        Controls.Add(StatusBar);
        Controls.Add(Tools);
        Controls.Add(MainMenu);
        KeyPreview = true;
        MainMenuStrip = MainMenu;
        MinimumSize = new Size(560, 400);
        Name = "VideoEditorForm";
        StartPosition = FormStartPosition.Manual;
        Text = "Video editor";
        DragDrop += VideoEditorForm_DragDrop;
        DragEnter += VideoEditorForm_DragEnter;
        FormClosing += VideoEditorForm_FormClosing;
        FormClosed += VideoEditorForm_FormClosed;
        MainMenu.ResumeLayout(false);
        MainMenu.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)StartBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)PlayheadBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)EndBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)ItemStartBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)ItemEndBox).EndInit();
        ItemTimesPanel.ResumeLayout(false);
        ItemTimesPanel.PerformLayout();
        TimeBar.ResumeLayout(false);
        TimeBar.PerformLayout();
        Tools.ResumeLayout(false);
        Tools.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)FrameBox).EndInit();
        StatusBar.ResumeLayout(false);
        StatusBar.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ToolStrip Tools;
    private ToolStripButton OpenButton;
    private ToolStripSeparator OpenSeparator;
    private ToolStripButton PlayButton;
    private ToolStripSeparator PlaySeparator;
    private ToolStripButton SplitButton;
    private ToolStripButton DeleteButton;
    private ToolStripDropDownButton SpeedButton;
    private ToolStripButton AddVideoButton;
    private ToolStripButton FindWaitsButton;
    private ToolStripButton DrawButton;
    private ToolStripButton AddSoundButton;
    private ToolStripButton RecordVoiceButton;
    private ToolStripDropDownButton VolumeButton;
    private ToolStripSeparator EditSeparator;
    private ToolStripButton UndoButton;
    private ToolStripButton RedoButton;
    private ToolStripSeparator UndoSeparator;
    private ToolStripButton ExportButton;
    private ToolStripProgressBar ExportProgress;
    private ToolStripButton CancelExportButton;
    private PictureBox FrameBox;
    private VideoTimelineControl Timeline;
    private StatusStrip StatusBar;
    private ToolStripStatusLabel StatusLabel;
    private ToolStripStatusLabel NoticeLabel;
    private System.Windows.Forms.Timer PlaybackTimer;
    private System.Windows.Forms.Timer NoticeTimer;
    private MenuStrip MainMenu;
    private ToolStripMenuItem ViewMenu;
    private ToolStripMenuItem TimeBarItem;
    private ToolStripSeparator ViewSeparator;
    private ToolStripMenuItem ZoomInItem;
    private ToolStripMenuItem ZoomOutItem;
    private ToolStripMenuItem ZoomToFitItem;
    private ToolStripMenuItem SnapItem;
    private FlowLayoutPanel TimeBar;
    private Label StartLabel;
    private VideoTimeBox StartBox;
    private Label PlayheadLabel;
    private VideoTimeBox PlayheadBox;
    private Label EndLabel;
    private VideoTimeBox EndBox;
    private Label SelectionLengthLabel;
    private FlowLayoutPanel ItemTimesPanel;
    private Label ItemLabel;
    private VideoTimeBox ItemStartBox;
    private Label ItemToLabel;
    private VideoTimeBox ItemEndBox;
}
