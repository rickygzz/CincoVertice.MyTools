using System.ComponentModel;
using System.Globalization;
using CincoVertice.MyTools.Ui.Snipping.Models;
using CincoVertice.MyTools.Ui.Snipping.Services;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Presenters;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using CincoVertice.MyTools.Ui.VideoEditor.Views;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Snipping.Services;
using CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

/// <summary>
///     The video editor's window: the frame at the playhead with the drawings showing then, the timeline under it and the
///     commands above. A drawing over the picture is selected by a click, moved by a drag and changed by a
///     double-click. A new window each time; it disposes itself when closed. Passive (<see cref="IVideoEditorView"/>).
/// </summary>
public partial class VideoEditorForm : Form, IVideoEditorView
{
    private const int NoticeMilliseconds = 6000;

    // The longest side of a still, as the presenter asks frames for
    private const int MaxStillSize = 1280;

    private const string Hint = "Open a video (Ctrl+O), or drop one here";

    // Marks the picture frames are copied into while playing
    private static readonly object _playbackTag = new();

    private bool _hasVideo;
    private double _framesPerSecond = 30;
    private VideoMarkersModel _markers = new(TimeSpan.Zero, TimeSpan.Zero);
    private VideoItemTimesModel? _itemTimes;
    private bool _canPlay;
    private bool _isExporting;
    private Size _videoSize;
    private TimeSpan _playhead;


    private readonly ToolbarIcons _toolbarIcons;

    // Draws over a frame with the snip editor; null without one, as in tests, where Draw does nothing
    private readonly VideoDrawingEditor? _drawingEditor;
    private bool _canAddDrawing;
    private bool _canFindWaits;
    private bool _canRecord;
    private IReadOnlyList<VideoDrawingModel> _drawings = [];
    private int? _selectedDrawing;

    // Each drawing as drawn over the picture, at the picture's size: drawing it each paint is too slow while playing
    private readonly Dictionary<VideoDrawingModel, Bitmap> _drawingImages = new(ReferenceEqualityComparer.Instance);

    // A drawing dragged over the picture: which, as it was, and where the mouse went down
    private (int Index, VideoDrawingModel Drawing, Point From)? _drawingDrag;

    /// <param name="drawingEditor">Draws over a frame, for Draw; null leaves Draw off.</param>
    public VideoEditorForm(VideoDrawingEditor? drawingEditor = null)
    {
        _drawingEditor = drawingEditor;
        InitializeComponent();
        VersionInTitle.Attach(this);
        _toolbarIcons = new ToolbarIcons
        {
            { OpenButton, ToolbarGlyphs.Open },
            { PlayButton, ToolbarGlyphs.Play },
            { SplitButton, ToolbarGlyphs.Cut },
            { DeleteButton, ToolbarGlyphs.Delete },
            { FindWaitsButton, ToolbarGlyphs.Clock },
            { AddVideoButton, ToolbarGlyphs.Video },
            { DrawButton, ToolbarGlyphs.Pen },
            { AddSoundButton, ToolbarGlyphs.Music },
            { RecordVoiceButton, ToolbarGlyphs.Microphone },
            { UndoButton, ToolbarGlyphs.Undo },
            { RedoButton, ToolbarGlyphs.Redo },
            { ExportButton, ToolbarGlyphs.SaveAs },
            { CancelExportButton, ToolbarGlyphs.Close },
        };
        _toolbarIcons.Add(SpeedButton, ToolbarGlyphs.Stopwatch, keepsText: true);
        _toolbarIcons.Add(VolumeButton, ToolbarGlyphs.Volume, keepsText: true);
        _toolbarIcons.Attach(this);
        DpiFollower.Attach(this, _ => { });

        // A choice per speed offered; their clicks come through the button's DropDownItemClicked
        foreach (double speed in VideoCuts.Speeds)
        {
            SpeedButton.DropDownItems.Add(new ToolStripMenuItem(VideoCuts.FormatSpeed(speed)) { Tag = speed });
        }

        foreach (double volume in VideoSounds.Volumes)
        {
            VolumeButton.DropDownItems.Add(new ToolStripMenuItem(VideoSounds.FormatVolume(volume)) { Tag = volume });
        }
    }

    public event EventHandler<int?>? OverlaySelected;

    public event EventHandler<VideoPartMoveModel>? PartMoved;

    public event EventHandler<VideoOverlayLookModel>? OverlayLookChanged;

    public event EventHandler<VideoFadeRequestModel>? FadeRequested;

    public event EventHandler? AddVideoRequested;

    public event EventHandler? FindWaitsRequested;

    public event EventHandler? AddDrawingRequested;

    public event EventHandler<int?>? DrawingSelected;

    public event EventHandler<int>? DrawingEditRequested;

    public event EventHandler<VideoDrawingDragModel>? DrawingDragged;

    public event EventHandler? AddSoundRequested;

    public event EventHandler? RecordVoiceToggled;

    public event EventHandler<int?>? SoundSelected;

    public event EventHandler<VideoSoundDragModel>? SoundDragged;

    public event EventHandler<double>? VolumeRequested;

    public event EventHandler? OpenRequested;

    public event EventHandler<string>? FileDropped;

    public event EventHandler<TimeSpan>? PlayheadMoved;

    public event EventHandler<VideoStep>? StepRequested;

    public event EventHandler<int?>? SegmentSelected;

    public event EventHandler<VideoTrimModel>? TrimRequested;

    public event EventHandler<VideoMarkerDragModel>? MarkerMoved;

    public event EventHandler<bool>? SplitAtMarkerRequested;

    public event EventHandler? CutShadedRequested;

    public event EventHandler? MarkersReset;

    public event EventHandler<VideoSectionDragModel>? SectionDragged;

    public event EventHandler? SplitSectionRequested;

    public event EventHandler<VideoTimeEntryModel>? TimeEntered;

    public event EventHandler<double>? SpeedRequested;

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

    /// <summary>The time bar's boxes and its View menu item; for the tests.</summary>
    internal VideoTimeBox StartTimeBox => StartBox;

    internal VideoTimeBox PlayheadTimeBox => PlayheadBox;

    internal VideoTimeBox EndTimeBox => EndBox;

    internal ToolStripMenuItem TimeBarMenuItem => TimeBarItem;

    internal VideoTimeBox ItemStartTimeBox => ItemStartBox;

    internal VideoTimeBox ItemEndTimeBox => ItemEndBox;

    internal Label ItemTimesLabel => ItemLabel;

    internal Label ItemToTimesLabel => ItemToLabel;

    /// <summary>A drag with the left button over the picture; for the tests.</summary>
    internal void DragOnPicture(Point from, Point to)
    {
        FrameBox_MouseDown(FrameBox, new MouseEventArgs(MouseButtons.Left, 1, from.X, from.Y, 0));
        FrameBox_MouseMove(FrameBox, new MouseEventArgs(MouseButtons.Left, 0, to.X, to.Y, 0));
        FrameBox_MouseUp(FrameBox, new MouseEventArgs(MouseButtons.Left, 1, to.X, to.Y, 0));
    }

    public void ShowTitle(string title) => Text = title;

    public void ShowVideo(VideoInfoModel? video)
    {
        _hasVideo = video is not null;
        _videoSize = video is null ? Size.Empty : new Size(video.Width, video.Height);
        _framesPerSecond = video?.FramesPerSecond ?? 30;
        StartBox.Enabled = PlayheadBox.Enabled = EndBox.Enabled = video is not null;
        Timeline.Aspect = video is null ? 16f / 9 : (float)video.Width / Math.Max(1, video.Height);

        if (video is null)
        {
            ShowFrame(null, null, 0);
        }

        FrameBox.Invalidate();
    }

    public void ShowOverlays(IReadOnlyList<VideoOverlayModel> overlays, int? selected) =>
        Timeline.ShowOverlays(overlays, selected);

    public void ShowWaits(IReadOnlyList<(TimeSpan Start, TimeSpan End)> waits) => Timeline.ShowWaits(waits);

    public VideoWaitOptionsModel? AskWaits(VideoWaitOptionsModel options, Func<VideoWaitOptionsModel, string> describe)
    {
        using var dialog = new VideoWaitsForm(options, describe);

        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.Options : null;
    }

    public VideoSaveChoicesModel? AskSaveOptions(
        VideoSaveDialogModel dialog,
        Func<VideoSaveChoicesModel, string> describe,
        Func<VideoSaveChoicesModel, CancellationToken, Task<string>> measure)
    {
        using var form = new VideoSaveForm(dialog, describe, measure);

        return form.ShowDialog(this) == DialogResult.OK ? form.Choices : null;
    }

    public void ShowSegments(IReadOnlyList<VideoSegmentModel> segments, int? selected)
    {
        Timeline.ShowSegments(segments, selected);

        // The time boxes go up to the end, a frame per step
        TimeSpan length = VideoCuts.LengthOf(segments);

        foreach (VideoTimeBox box in (VideoTimeBox[])[StartBox, PlayheadBox, EndBox, ItemStartBox, ItemEndBox])
        {
            box.ShowLimits(length, _framesPerSecond);
        }

        // Shown again within the new limits: the markers may have come first
        StartBox.ShowTime(_markers.Start);
        PlayheadBox.ShowTime(_playhead);
        EndBox.ShowTime(_markers.End);
        ShowSelectedTimes(_itemTimes);
    }

    public void ShowSelectedTimes(VideoItemTimesModel? times)
    {
        _itemTimes = times;
        ItemTimesPanel.Visible = times is not null;

        if (times is not null)
        {
            ItemLabel.Text = $"{times.Kind} fro&m:";
            ItemStartBox.ShowTime(times.Start);
            ItemEndBox.ShowTime(times.End);
        }
    }

    public void ShowPlayhead(TimeSpan time)
    {
        // The picture again only when other drawings show then
        bool isOther = !VideoDrawings.VisibleAt(_drawings, time).SequenceEqual(VideoDrawings.VisibleAt(_drawings, _playhead));
        _playhead = time;
        Timeline.ShowPlayhead(time);
        PlayheadBox.ShowTime(time);

        if (isOther)
        {
            FrameBox.Invalidate();
        }
    }

    public void ShowFrame(byte[]? image, VideoInsetFrameModel? inset, double darkness)
    {
        Image? old = FrameBox.Image;
        FrameBox.Image = image is null && inset is null ? null
            : _videoSize.IsEmpty && image is not null ? ImageOf(image)
            : PictureOf(image, inset, StillSize, darkness);
        old?.Dispose();
    }

    // The size a still is shown at: the video's, at most as large as the presenter asks frames for
    private Size StillSize
    {
        get
        {
            if (_videoSize.Width <= 0 || _videoSize.Height <= 0)
            {
                return new Size(1, 1);
            }

            double scale = Math.Min(1, (double)MaxStillSize / Math.Max(_videoSize.Width, _videoSize.Height));

            return new Size(Math.Max(1, (int)(_videoSize.Width * scale)), Math.Max(1, (int)(_videoSize.Height * scale)));
        }
    }

    /// <summary>
    ///     A frame as the video shows it, this large: black, the frame in the middle as large as fits in its own
    ///     proportions (black bars, as a save gives a video added of another shape, measured), and the part shown small
    ///     over it in its box; then black over all, from 0 (none) to 1 (all black), for a fade.
    /// </summary>
    internal static Bitmap PictureOf(byte[]? image, VideoInsetFrameModel? inset, Size size, double darkness = 0)
    {
        var picture = new Bitmap(size.Width, size.Height);
        using Graphics graphics = Graphics.FromImage(picture);
        graphics.Clear(Color.Black);
        graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;

        if (image is not null)
        {
            using Bitmap frame = ImageOf(image);
            double scale = Math.Min((double)size.Width / frame.Width, (double)size.Height / frame.Height);
            float width = (float)(frame.Width * scale);
            float height = (float)(frame.Height * scale);
            graphics.DrawImage(frame, (size.Width - width) / 2, (size.Height - height) / 2, width, height);
        }

        if (inset is not null)
        {
            using Bitmap small = ImageOf(inset.Image);
            graphics.DrawImage(small, new RectangleF(
                (float)(inset.X * size.Width),
                (float)(inset.Y * size.Height),
                (float)(inset.Width * size.Width),
                (float)(inset.Height * size.Height)));
        }

        if (darkness > 0)
        {
            using var black = new SolidBrush(Color.FromArgb((int)Math.Round(Math.Clamp(darkness, 0, 1) * 255), Color.Black));
            graphics.FillRectangle(black, 0, 0, size.Width, size.Height);
        }

        return picture;
    }

    public void ShowPlaybackFrame(VideoFrameModel frame)
    {
        // Into the picture shown when it's one of these frames, as large: a new bitmap 30 times a second is a lot to
        // collect
        if (FrameBox.Image is not Bitmap bitmap || !ReferenceEquals(bitmap.Tag, _playbackTag)
            || bitmap.Width != frame.Width || bitmap.Height != frame.Height)
        {
            bitmap = new Bitmap(frame.Width, frame.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb) { Tag = _playbackTag };
            Image? old = FrameBox.Image;
            FrameBox.Image = bitmap;
            old?.Dispose();
        }

        System.Drawing.Imaging.BitmapData data = bitmap.LockBits(
            new Rectangle(0, 0, frame.Width, frame.Height),
            System.Drawing.Imaging.ImageLockMode.WriteOnly,
            System.Drawing.Imaging.PixelFormat.Format32bppRgb);

        try
        {
            int stride = frame.Width * 4;

            for (int y = 0; y < frame.Height; y++)
            {
                System.Runtime.InteropServices.Marshal.Copy(frame.Pixels, y * stride, data.Scan0 + y * data.Stride, stride);
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        FrameBox.Invalidate();
    }

    public void ShowThumbnails(IReadOnlyList<VideoThumbnailModel> thumbnails) =>
        Timeline.ShowThumbnails([.. thumbnails.Select(thumbnail => (thumbnail.File, thumbnail.Time, ImageOf(thumbnail.Image)))]);

    public void ShowWaveform(string? file, VideoWaveformModel waveform) => Timeline.ShowWaveform(file, waveform);

    public void ShowCommands(VideoCommandsModel commands)
    {
        _canPlay = commands.CanPlay;
        PlayButton.Enabled = commands.CanPlay;
        SplitButton.Enabled = commands.CanSplit;
        DeleteButton.Enabled = commands.CanDelete;
        SpeedButton.Enabled = commands.Speed is not null;
        SpeedButton.Text = commands.Speed is double speed && speed != 1
            ? $"Speed {VideoCuts.FormatSpeed(speed)}"
            : "Speed";

        foreach (ToolStripMenuItem item in SpeedButton.DropDownItems.OfType<ToolStripMenuItem>())
        {
            item.Checked = Equals(item.Tag, commands.Speed);
        }

        AddSoundButton.Enabled = commands.CanAddSound;
        _canRecord = commands.CanRecord;
        RecordVoiceButton.Enabled = commands.CanRecord;
        RecordVoiceButton.Checked = commands.IsRecording;
        RecordVoiceButton.Text = commands.IsRecording ? "Stop recording" : "Record voice";
        _toolbarIcons.Set(RecordVoiceButton, commands.IsRecording ? ToolbarGlyphs.Stop : ToolbarGlyphs.Microphone);
        _canAddDrawing = commands.CanAddDrawing && _drawingEditor is not null;
        DrawButton.Enabled = _canAddDrawing;
        AddVideoButton.Enabled = commands.CanAddVideo;
        FindWaitsButton.Enabled = commands.CanFindWaits;
        _canFindWaits = commands.CanFindWaits;
        VolumeButton.Enabled = commands.Volume is not null;
        string whose = commands.IsSoundVolume ? "Sound" : "Video sound";
        VolumeButton.Text = commands.Volume is double volume ? $"{whose} {VideoSounds.FormatVolume(volume)}" : "Volume";

        foreach (ToolStripMenuItem item in VolumeButton.DropDownItems.OfType<ToolStripMenuItem>())
        {
            item.Checked = Equals(item.Tag, commands.Volume);
        }

        UndoButton.Enabled = commands.CanUndo;
        RedoButton.Enabled = commands.CanRedo;
        ExportButton.Enabled = commands.CanExport;
    }

    public void ShowSounds(IReadOnlyList<VideoSoundModel> sounds, int? selected) => Timeline.ShowSounds(sounds, selected);

    public void ShowRecording(TimeSpan? start) => Timeline.ShowRecording(start);

    public void ShowGaps(IReadOnlyList<VideoGapModel> gaps) => Timeline.ShowGaps(gaps);

    public void ShowMarkers(VideoMarkersModel markers)
    {
        Timeline.ShowMarkers(markers);
        _markers = markers;
        StartBox.ShowTime(markers.Start);
        EndBox.ShowTime(markers.End);

        // In seconds, however long, with minutes beside from one
        TimeSpan length = markers.End - markers.Start;
        string seconds = Math.Round(Math.Max(0, length.TotalSeconds), 2).ToString("0.00", CultureInfo.InvariantCulture);
        SelectionLengthLabel.Text = length >= TimeSpan.FromMinutes(1)
            ? $"Length: {seconds} s ({VideoCuts.FormatPrecise(length)})"
            : $"Length: {seconds} s";
    }

    internal Label SelectionLength => SelectionLengthLabel;

    public void ShowDrawings(IReadOnlyList<VideoDrawingModel> drawings, int? selected)
    {
        _drawings = drawings;
        _selectedDrawing = selected;
        ForgetDrawingImages(keep: drawings);
        Timeline.ShowDrawings(drawings, selected);
        FrameBox.Invalidate();
    }

    // At the video's size, black over a blank, as the video shows it
    public IReadOnlyList<AnnotationModel> AskDrawing(
        byte[]? frame,
        VideoInsetFrameModel? inset,
        IReadOnlyList<AnnotationModel> annotations) =>
        _drawingEditor?.Edit(
            this,
            PictureOf(frame, inset, new Size(Math.Max(1, _videoSize.Width), Math.Max(1, _videoSize.Height))),
            annotations) ?? annotations;

    /// <summary>The drawing showing at this point of the picture, the one on top; for the tests too.</summary>
    internal int? DrawingAt(Point point)
    {
        RectangleF picture = PictureArea;

        if (picture.Width <= 0 || _videoSize.Width <= 0)
        {
            return null;
        }

        // In the video's pixels, as what's drawn is
        double scale = _videoSize.Width / picture.Width;
        var inVideo = new Point((int)((point.X - picture.X) * scale), (int)((point.Y - picture.Y) * scale));

        return VideoDrawings.VisibleAt(_drawings, _playhead)
            .Reverse()
            .Select(index => (int?)index)
            .FirstOrDefault(index => _drawings[index!.Value].Annotations.Any(annotation =>
                AnnotationGeometry.Hits(annotation, inVideo, AnnotationRenderer.MeasureText, 1 / scale)));
    }

    /// <summary>A drag with the left button over the picture, of a drawing; for the tests.</summary>
    internal Size DrawingDelta(Point from, Point to)
    {
        RectangleF picture = PictureArea;
        double scale = _videoSize.Width / Math.Max(1, picture.Width);

        return new Size((int)Math.Round((to.X - from.X) * scale), (int)Math.Round((to.Y - from.Y) * scale));
    }

    // The pictures of drawings no longer shown are freed
    private void ForgetDrawingImages(IReadOnlyList<VideoDrawingModel> keep)
    {
        foreach (VideoDrawingModel drawing in _drawingImages.Keys.Where(drawing => !keep.Contains(drawing, ReferenceEqualityComparer.Instance)).ToList())
        {
            _drawingImages[drawing].Dispose();
            _drawingImages.Remove(drawing);
        }
    }

    // A drawing as drawn over the picture, at its size; drawn again when the picture's size changes. A blur takes its
    // color from the frame shown when it's drawn
    private Bitmap DrawingImageOf(VideoDrawingModel drawing, RectangleF picture)
    {
        var size = new Size(Math.Max(1, (int)Math.Round(picture.Width)), Math.Max(1, (int)Math.Round(picture.Height)));

        if (_drawingImages.TryGetValue(drawing, out Bitmap? image) && image.Size == size)
        {
            return image;
        }

        image?.Dispose();
        image = new Bitmap(size.Width, size.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);

        using (var graphics = Graphics.FromImage(image))
        using (Bitmap under = UnderDrawing(drawing))
        {
            graphics.ScaleTransform(size.Width / (float)Math.Max(1, _videoSize.Width), size.Height / (float)Math.Max(1, _videoSize.Height));
            AnnotationRenderer.Draw(graphics, drawing.Annotations, under);
        }

        _drawingImages[drawing] = image;

        return image;
    }

    // The frame shown at the video's size, for blurs to take their color from; without blurs, nothing reads it
    private Bitmap UnderDrawing(VideoDrawingModel drawing)
    {
        if (!drawing.Annotations.OfType<BlurAnnotationModel>().Any())
        {
            return new Bitmap(1, 1);
        }

        var size = new Size(Math.Max(1, _videoSize.Width), Math.Max(1, _videoSize.Height));

        return FrameBox.Image is Image frame ? new Bitmap(frame, size) : new Bitmap(size.Width, size.Height);
    }

    public string? AskSoundPath(string folder)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Sounds (*.mp3;*.wav;*.m4a;*.wma;*.aac;*.flac)|*.mp3;*.wav;*.m4a;*.wma;*.aac;*.flac|All files (*.*)|*.*",
            InitialDirectory = folder.Length > 0 && Directory.Exists(folder)
                ? folder
                : Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
            Title = "Add a sound",
        };

        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    public void ShowPlaying(bool isPlaying)
    {
        PlayButton.Text = isPlaying ? "Pause" : "Play";
        _toolbarIcons.Set(PlayButton, isPlaying ? ToolbarGlyphs.Pause : ToolbarGlyphs.Play);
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
            // Only the format chosen before (AskSaveOptions)
            Filter = suggestedFileName.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)
                ? "GIF animation (*.gif)|*.gif"
                : "MP4 video (*.mp4)|*.mp4",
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
            case Keys.Control | Keys.Oemplus:
            case Keys.Control | Keys.Shift | Keys.Oemplus:
            case Keys.Control | Keys.Add:
                Timeline.ZoomIn();
                return true;
            case Keys.Control | Keys.OemMinus:
            case Keys.Control | Keys.Subtract:
                Timeline.ZoomOut();
                return true;
            case Keys.Control | Keys.D0:
            case Keys.Control | Keys.NumPad0:
                Timeline.ZoomToFit();
                return true;
            case Keys.Escape when _isExporting:
                ExportCancelled?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Escape when RecordVoiceButton.Checked:
                RecordVoiceToggled?.Invoke(this, EventArgs.Empty);
                return true;
        }

        // Typing in a time box: its keys are its own, Ctrl's still the window's
        if (!_hasVideo || TimeBar.ContainsFocus || (ActiveControl is Control active && TimeBar.Contains(active)))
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
            case Keys.R when _canRecord:
                RecordVoiceToggled?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.W when _canFindWaits:
                FindWaitsRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.D when _canAddDrawing:
                AddDrawingRequested?.Invoke(this, EventArgs.Empty);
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

    private void AddSoundButton_Click(object? sender, EventArgs e) => AddSoundRequested?.Invoke(this, EventArgs.Empty);

    private void RecordVoiceButton_Click(object? sender, EventArgs e) => RecordVoiceToggled?.Invoke(this, EventArgs.Empty);

    private void VolumeButton_DropDownItemClicked(object? sender, ToolStripItemClickedEventArgs e)
    {
        if (e.ClickedItem?.Tag is double volume)
        {
            VolumeRequested?.Invoke(this, volume);
        }
    }

    /// <summary>A volume chosen in the Volume menu; for the tests.</summary>
    internal void ChooseVolume(double volume) =>
        VolumeButton_DropDownItemClicked(
            VolumeButton,
            new ToolStripItemClickedEventArgs(VolumeButton.DropDownItems.Cast<ToolStripItem>().First(item => Equals(item.Tag, volume))));

    /// <summary>The Volume button's text; for the tests.</summary>
    internal string VolumeShown => VolumeButton.Text ?? string.Empty;

    private void SpeedButton_DropDownItemClicked(object? sender, ToolStripItemClickedEventArgs e)
    {
        if (e.ClickedItem?.Tag is double speed)
        {
            SpeedRequested?.Invoke(this, speed);
        }
    }

    /// <summary>A speed chosen in the Speed menu; for the tests.</summary>
    internal void ChooseSpeed(double speed) =>
        SpeedButton_DropDownItemClicked(
            SpeedButton,
            new ToolStripItemClickedEventArgs(SpeedButton.DropDownItems.Cast<ToolStripItem>().First(item => Equals(item.Tag, speed))));

    /// <summary>The Speed button's text and the speed ticked in its menu; for the tests.</summary>
    internal (string Text, double? Ticked) SpeedShown =>
        (SpeedButton.Text ?? string.Empty,
            SpeedButton.DropDownItems.OfType<ToolStripMenuItem>().FirstOrDefault(item => item.Checked)?.Tag as double?);

    private void DeleteButton_Click(object? sender, EventArgs e) => DeleteRequested?.Invoke(this, EventArgs.Empty);

    private void UndoButton_Click(object? sender, EventArgs e) => UndoRequested?.Invoke(this, EventArgs.Empty);

    private void RedoButton_Click(object? sender, EventArgs e) => RedoRequested?.Invoke(this, EventArgs.Empty);

    private void ExportButton_Click(object? sender, EventArgs e) => ExportRequested?.Invoke(this, EventArgs.Empty);

    private void CancelExportButton_Click(object? sender, EventArgs e) =>
        ExportCancelled?.Invoke(this, EventArgs.Empty);

    private void Timeline_PlayheadMoved(object? sender, TimeSpan time) => PlayheadMoved?.Invoke(this, time);

    private void Timeline_SegmentSelected(object? sender, int? index) => SegmentSelected?.Invoke(this, index);

    private void Timeline_TrimRequested(object? sender, VideoTrimModel trim) => TrimRequested?.Invoke(this, trim);

    private void Timeline_MarkerMoved(object? sender, VideoMarkerDragModel drag) => MarkerMoved?.Invoke(this, drag);

    private void Timeline_SplitAtMarkerRequested(object? sender, bool isStart) => SplitAtMarkerRequested?.Invoke(this, isStart);

    private void Timeline_CutShadedRequested(object? sender, EventArgs e) => CutShadedRequested?.Invoke(this, EventArgs.Empty);

    private void Timeline_MarkersReset(object? sender, EventArgs e) => MarkersReset?.Invoke(this, EventArgs.Empty);

    private void Timeline_SectionDragged(object? sender, VideoSectionDragModel drag) => SectionDragged?.Invoke(this, drag);

    private void Timeline_SplitSectionRequested(object? sender, EventArgs e) => SplitSectionRequested?.Invoke(this, EventArgs.Empty);

    private void StartBox_TimeEntered(object? sender, TimeSpan time) =>
        TimeEntered?.Invoke(this, new VideoTimeEntryModel(VideoTimeField.Start, time));

    private void PlayheadBox_TimeEntered(object? sender, TimeSpan time) =>
        TimeEntered?.Invoke(this, new VideoTimeEntryModel(VideoTimeField.Playhead, time));

    private void EndBox_TimeEntered(object? sender, TimeSpan time) =>
        TimeEntered?.Invoke(this, new VideoTimeEntryModel(VideoTimeField.End, time));

    private void ItemStartBox_TimeEntered(object? sender, TimeSpan time) =>
        TimeEntered?.Invoke(this, new VideoTimeEntryModel(VideoTimeField.ItemStart, time));

    private void ItemEndBox_TimeEntered(object? sender, TimeSpan time) =>
        TimeEntered?.Invoke(this, new VideoTimeEntryModel(VideoTimeField.ItemEnd, time));

    private void TimeBarItem_CheckedChanged(object? sender, EventArgs e) => TimeBar.Visible = TimeBarItem.Checked;

    private void ZoomInItem_Click(object? sender, EventArgs e) => Timeline.ZoomIn();

    private void ZoomOutItem_Click(object? sender, EventArgs e) => Timeline.ZoomOut();

    private void ZoomToFitItem_Click(object? sender, EventArgs e) => Timeline.ZoomToFit();

    private void SnapItem_CheckedChanged(object? sender, EventArgs e) => Timeline.SnapEnabled = SnapItem.Checked;

    // The part right-clicked is selected already
    private void Timeline_SegmentDeleteRequested(object? sender, EventArgs e) => DeleteRequested?.Invoke(this, EventArgs.Empty);

    private void Timeline_SplitRequested(object? sender, EventArgs e) => SplitRequested?.Invoke(this, EventArgs.Empty);


    private void AddVideoButton_Click(object? sender, EventArgs e) => AddVideoRequested?.Invoke(this, EventArgs.Empty);

    private void FindWaitsButton_Click(object? sender, EventArgs e) => FindWaitsRequested?.Invoke(this, EventArgs.Empty);

    private void DrawButton_Click(object? sender, EventArgs e) => AddDrawingRequested?.Invoke(this, EventArgs.Empty);

    private void Timeline_DrawingSelected(object? sender, int? index) => DrawingSelected?.Invoke(this, index);

    private void Timeline_DrawingEditRequested(object? sender, int index) => DrawingEditRequested?.Invoke(this, index);

    private void Timeline_DrawingDragged(object? sender, VideoDrawingDragModel drag) => DrawingDragged?.Invoke(this, drag);
    private void Timeline_SoundSelected(object? sender, int? index) => SoundSelected?.Invoke(this, index);

    private void Timeline_SoundDragged(object? sender, VideoSoundDragModel drag) => SoundDragged?.Invoke(this, drag);

    private void Timeline_OverlaySelected(object? sender, int? index) => OverlaySelected?.Invoke(this, index);

    private void Timeline_PartMoved(object? sender, VideoPartMoveModel move) => PartMoved?.Invoke(this, move);

    private void Timeline_OverlayLookChanged(object? sender, VideoOverlayLookModel look) => OverlayLookChanged?.Invoke(this, look);

    private void Timeline_FadeRequested(object? sender, VideoFadeRequestModel fade) => FadeRequested?.Invoke(this, fade);

    private void PlaybackTimer_Tick(object? sender, EventArgs e) => PlaybackTicked?.Invoke(this, EventArgs.Empty);

    private void NoticeTimer_Tick(object? sender, EventArgs e)
    {
        NoticeTimer.Stop();
        NoticeLabel.Text = string.Empty;
    }

    private void FrameBox_Paint(object? sender, PaintEventArgs e)
    {
        if (!_hasVideo && FrameBox.Image is null)
        {
            TextRenderer.DrawText(e.Graphics, Hint, Font, FrameBox.ClientRectangle, Color.Gray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);

            return;
        }

        RectangleF picture = PictureArea;

        // The drawings, as the save puts them
        foreach (int index in VideoDrawings.VisibleAt(_drawings, _playhead))
        {
            e.Graphics.DrawImage(DrawingImageOf(_drawings[index], picture), picture.Location);

            if (index == _selectedDrawing)
            {
                RectangleF box = DrawingBoxOf(_drawings[index], picture);
                using var pen = new Pen(Color.FromArgb(255, 196, 0), LogicalToDeviceUnits(2))
                {
                    DashStyle = System.Drawing.Drawing2D.DashStyle.Dash,
                };
                e.Graphics.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
            }
        }

    }

    /// <summary>Where the picture is drawn in the frame box: as large as fits, in the middle, as Zoom puts it.</summary>
    internal RectangleF PictureArea
    {
        get
        {
            Rectangle client = FrameBox.ClientRectangle;

            if (_videoSize.Width <= 0 || _videoSize.Height <= 0)
            {
                return client;
            }

            float scale = Math.Min(client.Width / (float)_videoSize.Width, client.Height / (float)_videoSize.Height);
            float width = _videoSize.Width * scale;
            float height = _videoSize.Height * scale;

            return new RectangleF((client.Width - width) / 2, (client.Height - height) / 2, width, height);
        }
    }

    private void FrameBox_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !_hasVideo)
        {
            return;
        }

        if (DrawingAt(e.Location) is int picked)
        {
            DrawingSelected?.Invoke(this, picked);
            _drawingDrag = (picked, _drawings[picked], e.Location);
            FrameBox.Capture = true;

            return;
        }

        DrawingSelected?.Invoke(this, null);
    }

    private void FrameBox_MouseMove(object? sender, MouseEventArgs e)
    {
        if (_drawingDrag is { } drawingDrag)
        {
            DrawingDragged?.Invoke(this, DrawingDragOf(drawingDrag, e.Location, isDone: false));

            return;
        }

        FrameBox.Cursor = DrawingAt(e.Location) is not null
            ? Cursors.SizeAll
            : Cursors.Default;
    }

    private void FrameBox_MouseUp(object? sender, MouseEventArgs e)
    {
        if (_drawingDrag is { } drawingDrag)
        {
            _drawingDrag = null;
            DrawingDragged?.Invoke(this, DrawingDragOf(drawingDrag, e.Location, isDone: true));
        }

        FrameBox.Capture = false;
    }

    private void FrameBox_MouseCaptureChanged(object? sender, EventArgs e)
    {
        // Lost to another window mid-drag: the drag ends where it got to
        if (!FrameBox.Capture && _drawingDrag is { } drawingDrag)
        {
            _drawingDrag = null;
            DrawingDragged?.Invoke(this, DrawingDragOf(drawingDrag, FrameBox.PointToClient(MousePosition), isDone: true));
        }
    }

    private void FrameBox_MouseDoubleClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (DrawingAt(e.Location) is int drawing)
        {
            DrawingEditRequested?.Invoke(this, drawing);
        }
    }

    // What's drawn moved by as much of the video as the mouse moved over the picture
    private VideoDrawingDragModel DrawingDragOf((int Index, VideoDrawingModel Drawing, Point From) drag, Point to, bool isDone) =>
        new(drag.Index, VideoDrawings.Moved(drag.Drawing, DrawingDelta(drag.From, to)), VideoTextEdge.None, isDone);

    // Around everything drawn, on the picture
    private RectangleF DrawingBoxOf(VideoDrawingModel drawing, RectangleF picture)
    {
        Rectangle box = drawing.Annotations
            .Select(annotation => AnnotationGeometry.BoxOf(annotation, AnnotationRenderer.MeasureText))
            .Aggregate(Rectangle.Union);
        float scale = picture.Width / Math.Max(1, _videoSize.Width);

        return new RectangleF(picture.X + box.X * scale, picture.Y + box.Y * scale, box.Width * scale, box.Height * scale);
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
        ForgetDrawingImages(keep: []);
    }
}
