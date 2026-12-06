using System.ComponentModel;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Presenters;
using CincoVertice.MyTools.Ui.VideoEditor.Views;
using CincoVertice.MyTools.Ui.Win.Behaviors;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

/// <summary>
///     The video editor's window: the frame at the playhead, the timeline under it and the commands above. A new one
///     each time; it disposes itself when closed. Passive (<see cref="IVideoEditorView"/>).
/// </summary>
public partial class VideoEditorForm : Form, IVideoEditorView
{
    private const int NoticeMilliseconds = 6000;
    private const string Hint = "Open a video (Ctrl+O), or drop one here";

    private bool _hasVideo;
    private bool _canPlay;
    private bool _isExporting;

    public VideoEditorForm()
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        DpiFollower.Attach(this, _ => { });
    }

    public event EventHandler? OpenRequested;

    public event EventHandler<string>? FileDropped;

    public event EventHandler<TimeSpan>? PlayheadMoved;

    public event EventHandler<VideoStep>? StepRequested;

    public event EventHandler<int?>? SegmentSelected;

    public event EventHandler<VideoTrimModel>? TrimRequested;

    public event EventHandler? SplitRequested;

    public event EventHandler? DeleteRequested;

    public event EventHandler? UndoRequested;

    public event EventHandler? RedoRequested;

    public event EventHandler? PlayToggled;

    public event EventHandler? PlaybackTicked;

    public event EventHandler? ExportRequested;

    public event EventHandler? ExportCancelled;

    public event EventHandler<CancelEventArgs>? CloseRequested;

    /// <summary>The timeline; for the tests.</summary>
    internal VideoTimelineControl TimelineControl => Timeline;

    /// <summary>The frame shown; for the tests.</summary>
    internal Image? Frame => FrameBox.Image;

    /// <summary>What the status bar says; for the tests.</summary>
    internal string StatusText => StatusLabel.Text ?? string.Empty;

    /// <summary>A key pressed, as the window gets it; for the tests.</summary>
    internal bool Press(Keys keyData)
    {
        Message message = default;

        return ProcessCmdKey(ref message, keyData);
    }

    public void ShowTitle(string title) => Text = title;

    public void ShowVideo(VideoInfoModel? video)
    {
        _hasVideo = video is not null;
        Timeline.Aspect = video is null ? 16f / 9 : (float)video.Width / Math.Max(1, video.Height);

        if (video is null)
        {
            ShowFrame(null);
        }

        FrameBox.Invalidate();
    }

    public void ShowSegments(IReadOnlyList<VideoSegmentModel> segments, int? selected) =>
        Timeline.ShowSegments(segments, selected);

    public void ShowPlayhead(TimeSpan time) => Timeline.ShowPlayhead(time);

    public void ShowFrame(byte[]? image)
    {
        Image? old = FrameBox.Image;
        FrameBox.Image = image is null ? null : ImageOf(image);
        old?.Dispose();
    }

    public void ShowThumbnails(IReadOnlyList<VideoThumbnailModel> thumbnails) =>
        Timeline.ShowThumbnails([.. thumbnails.Select(thumbnail => (thumbnail.Time, ImageOf(thumbnail.Image)))]);

    public void ShowCommands(VideoCommandsModel commands)
    {
        _canPlay = commands.CanPlay;
        PlayButton.Enabled = commands.CanPlay;
        SplitButton.Enabled = commands.CanSplit;
        DeleteButton.Enabled = commands.CanDelete;
        UndoButton.Enabled = commands.CanUndo;
        RedoButton.Enabled = commands.CanRedo;
        ExportButton.Enabled = commands.CanExport;
    }

    public void ShowPlaying(bool isPlaying)
    {
        PlayButton.Text = isPlaying ? "Pause" : "Play";
        PlaybackTimer.Enabled = isPlaying;
    }

    public void ShowStatus(string status) => StatusLabel.Text = status;

    public void ShowExporting(double? percent)
    {
        bool isExporting = percent is not null;
        _isExporting = isExporting;
        ExportProgress.Visible = isExporting;
        CancelExportButton.Visible = isExporting;
        OpenButton.Enabled = !isExporting;
        Timeline.Enabled = !isExporting;
        ExportProgress.Value = (int)Math.Clamp(percent ?? 0, 0, 100);
    }

    public void ShowNotice(string message)
    {
        NoticeLabel.Text = message;
        NoticeTimer.Stop();
        NoticeTimer.Interval = NoticeMilliseconds;
        NoticeTimer.Start();
    }

    public void ShowProblem(string message) =>
        MessageBox.Show(this, message, VideoEditorPresenter.Title, MessageBoxButtons.OK,
            MessageBoxIcon.Warning);

    public bool Confirm(string question) =>
        MessageBox.Show(this, question, VideoEditorPresenter.Title, MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    public string? AskOpenPath(string folder)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Videos (*.mp4;*.mov;*.m4v;*.wmv;*.avi;*.mkv)|*.mp4;*.mov;*.m4v;*.wmv;*.avi;*.mkv|All files (*.*)|*.*",
            InitialDirectory = folder.Length > 0 && Directory.Exists(folder)
                ? folder
                : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            Title = "Open a video",
        };

        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    public string? AskExportPath(string suggestedFileName, string folder)
    {
        using var dialog = new SaveFileDialog
        {
            FileName = suggestedFileName,
            Filter = "MP4 video (*.mp4)|*.mp4|GIF animation (*.gif)|*.gif",
            FilterIndex = suggestedFileName.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) ? 2 : 1,
            InitialDirectory = folder.Length > 0 && Directory.Exists(folder)
                ? folder
                : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            Title = "Save the video as",
        };

        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.O:
                OpenRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.S:
                ExportRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.Z:
                UndoRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.Y:
            case Keys.Control | Keys.Shift | Keys.Z:
                RedoRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Escape when _isExporting:
                ExportCancelled?.Invoke(this, EventArgs.Empty);
                return true;
        }

        if (!_hasVideo)
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        switch (keyData)
        {
            case Keys.Space when _canPlay:
                PlayToggled?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.S:
                SplitRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Delete:
                DeleteRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Left:
                StepRequested?.Invoke(this, VideoStep.PreviousFrame);
                return true;
            case Keys.Right:
                StepRequested?.Invoke(this, VideoStep.NextFrame);
                return true;
            case Keys.Shift | Keys.Left:
                StepRequested?.Invoke(this, VideoStep.SecondBack);
                return true;
            case Keys.Shift | Keys.Right:
                StepRequested?.Invoke(this, VideoStep.SecondForward);
                return true;
            case Keys.Home:
                StepRequested?.Invoke(this, VideoStep.Start);
                return true;
            case Keys.End:
                StepRequested?.Invoke(this, VideoStep.End);
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    // A copy: GDI+ reads from the stream an image was made from, which closes here
    private static Bitmap ImageOf(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var decoded = Image.FromStream(stream);

        return new Bitmap(decoded);
    }

    private void OpenButton_Click(object? sender, EventArgs e) => OpenRequested?.Invoke(this, EventArgs.Empty);

    private void PlayButton_Click(object? sender, EventArgs e) => PlayToggled?.Invoke(this, EventArgs.Empty);

    private void SplitButton_Click(object? sender, EventArgs e) => SplitRequested?.Invoke(this, EventArgs.Empty);

    private void DeleteButton_Click(object? sender, EventArgs e) => DeleteRequested?.Invoke(this, EventArgs.Empty);

    private void UndoButton_Click(object? sender, EventArgs e) => UndoRequested?.Invoke(this, EventArgs.Empty);

    private void RedoButton_Click(object? sender, EventArgs e) => RedoRequested?.Invoke(this, EventArgs.Empty);

    private void ExportButton_Click(object? sender, EventArgs e) => ExportRequested?.Invoke(this, EventArgs.Empty);

    private void CancelExportButton_Click(object? sender, EventArgs e) =>
        ExportCancelled?.Invoke(this, EventArgs.Empty);

    private void Timeline_PlayheadMoved(object? sender, TimeSpan time) => PlayheadMoved?.Invoke(this, time);

    private void Timeline_SegmentSelected(object? sender, int? index) => SegmentSelected?.Invoke(this, index);

    private void Timeline_TrimRequested(object? sender, VideoTrimModel trim) => TrimRequested?.Invoke(this, trim);

    private void PlaybackTimer_Tick(object? sender, EventArgs e) => PlaybackTicked?.Invoke(this, EventArgs.Empty);

    private void NoticeTimer_Tick(object? sender, EventArgs e)
    {
        NoticeTimer.Stop();
        NoticeLabel.Text = string.Empty;
    }

    private void FrameBox_Paint(object? sender, PaintEventArgs e)
    {
        if (_hasVideo || FrameBox.Image is not null)
        {
            return;
        }

        TextRenderer.DrawText(e.Graphics, Hint, Font, FrameBox.ClientRectangle, Color.Gray,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    private void VideoEditorForm_DragEnter(object? sender, DragEventArgs e)
    {
        e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private void VideoEditorForm_DragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
        {
            FileDropped?.Invoke(this, files[0]);
        }
    }

    private void VideoEditorForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (e.CloseReason != CloseReason.UserClosing)
        {
            return;
        }

        var args = new CancelEventArgs();
        CloseRequested?.Invoke(this, args);
        e.Cancel = args.Cancel;
    }

    private void VideoEditorForm_FormClosed(object? sender, FormClosedEventArgs e)
    {
        PlaybackTimer.Stop();
        NoticeTimer.Stop();
        FrameBox.Image?.Dispose();
        FrameBox.Image = null;
    }
}
