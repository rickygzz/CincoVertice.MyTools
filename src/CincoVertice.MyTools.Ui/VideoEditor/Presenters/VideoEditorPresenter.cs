using System.ComponentModel;
using CincoVertice.MyTools.Ui.VideoEditor.Interfaces;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using CincoVertice.MyTools.Ui.VideoEditor.Views;

namespace CincoVertice.MyTools.Ui.VideoEditor.Presenters;

/// <summary>
///     Cuts a video into the parts to keep: split at the playhead, delete a part, drag a part's edges to trim it, play
///     a part faster or slower; puts texts and drawings over it, on a layer of their own, and sound files with it,
///     each at a volume of its own, as the video's own sound is; all with undo. Then saves the parts, one after the other, with the
///     texts, the drawings and the sounds, as an MP4 or a GIF. The file opened is never changed.
/// </summary>
public sealed class VideoEditorPresenter : IDisposable
{
    public const string Title = "Video editor";

    /// <summary>How high the timeline's pictures are asked for, in pixels.</summary>
    public const int ThumbnailHeight = 72;

    /// <summary>The most pictures the timeline gets, however long the video.</summary>
    public const int MaxThumbnails = 120;

    /// <summary>How many pictures are asked for at once, shown as each batch comes.</summary>
    public const int ThumbnailBatch = 12;

    // The frame shown is made no larger than this, which is plenty for the window
    private const int MaxFrameSize = 1280;

    private readonly IVideoEditorView _view;
    private readonly IVideoSource _source;
    private readonly IVideoEditorSettingsStore? _settings;
    private readonly Stack<VideoEditModel> _undo = new();
    private readonly Stack<VideoEditModel> _redo = new();
    private readonly List<VideoThumbnailModel> _thumbnails = [];

    private VideoInfoModel? _video;
    private IReadOnlyList<VideoSegmentModel> _segments = [];
    private IReadOnlyList<VideoTextModel> _texts = [];
    private IReadOnlyList<VideoSoundModel> _sounds = [];
    private IReadOnlyList<VideoDrawingModel> _drawings = [];
    private double _videoVolume = 1;

    // What was saved last, or opened: anything else is a change the user is asked about before it's lost
    private VideoEditModel _saved = new([], []);
    private int? _selected;
    private int? _selectedText;
    private int? _selectedSound;
    private int? _selectedDrawing;
    private TimeSpan _playhead;

    // The start and end markers, and the length they were put on: when it changes, they go back to the ends
    private VideoMarkersModel _markers = new(TimeSpan.Zero, TimeSpan.Zero);
    private TimeSpan _markedLength;

    // What was made as it was when an edge or a text started being dragged, for its one undo step
    private VideoEditModel? _beforeDrag;

    // What plays, while it plays
    private IVideoPlayback? _playback;

    // One frame asked for at a time; the time wanted last is asked for when it comes
    private bool _isReadingFrame;
    private TimeSpan? _frameWanted;

    // Pictures of an older video that come late are dropped
    private int _opened;

    private CancellationTokenSource? _export;
    private string _openFolder = string.Empty;
    private string _soundFolder = string.Empty;

    /// <param name="settings">Keeps the folders opened from last, across windows and restarts; none in tests by default.</param>
    public VideoEditorPresenter(IVideoEditorView view, IVideoSource source, IVideoEditorSettingsStore? settings = null)
    {
        _view = view;
        _source = source;
        _settings = settings;
    }

    private TimeSpan Length => VideoCuts.LengthOf(_segments);

    private VideoEditModel Edit =>
        new(_segments, _texts) { Sounds = _sounds, Drawings = _drawings, VideoVolume = _videoVolume };

    private bool IsChanged => _video is not null && !Edit.IsSameAs(_saved);

    private bool IsExporting => _export is not null;

    private bool IsPlaying => _playback is not null;

    private string Name => _video is null ? string.Empty : Path.GetFileName(_video.Path);

    public void Start()
    {
        _view.OpenRequested += OnOpenRequested;
        _view.FileDropped += OnFileDropped;
        _view.PlayheadMoved += OnPlayheadMoved;
        _view.StepRequested += OnStepRequested;
        _view.SegmentSelected += OnSegmentSelected;
        _view.TrimRequested += OnTrimRequested;
        _view.MarkerMoved += OnMarkerMoved;
        _view.SplitAtMarkerRequested += OnSplitAtMarkerRequested;
        _view.CutShadedRequested += OnCutShadedRequested;
        _view.MarkersReset += OnMarkersReset;
        _view.SectionDragged += OnSectionDragged;
        _view.TimeEntered += OnTimeEntered;
        _view.SplitSectionRequested += OnSplitSectionRequested;
        _view.AddTextRequested += OnAddTextRequested;
        _view.TextSelected += OnTextSelected;
        _view.TextEditRequested += OnTextEditRequested;
        _view.TextDragged += OnTextDragged;
        _view.AddDrawingRequested += OnAddDrawingRequested;
        _view.DrawingSelected += OnDrawingSelected;
        _view.DrawingEditRequested += OnDrawingEditRequested;
        _view.DrawingDragged += OnDrawingDragged;
        _view.AddSoundRequested += OnAddSoundRequested;
        _view.SoundSelected += OnSoundSelected;
        _view.SoundDragged += OnSoundDragged;
        _view.VolumeRequested += OnVolumeRequested;
        _view.SpeedRequested += OnSpeedRequested;
        _view.SplitRequested += OnSplitRequested;
        _view.DeleteRequested += OnDeleteRequested;
        _view.UndoRequested += OnUndoRequested;
        _view.RedoRequested += OnRedoRequested;
        _view.PlayToggled += OnPlayToggled;
        _view.PlaybackTicked += OnPlaybackTicked;
        _view.ExportRequested += OnExportRequested;
        _view.ExportCancelled += OnExportCancelled;
        _view.CloseRequested += OnCloseRequested;

        _view.ShowVideo(null);
        _view.ShowSegments(_segments, null);
        _view.ShowPlaying(false);
        _view.ShowTexts(_texts, null);
        _view.ShowSounds(_sounds, null);
        _view.ShowDrawings(_drawings, null);
        _view.ShowMarkers(_markers);
        _view.ShowExporting(null);
        ShowAll();
    }

    /// <summary>Opens a video, asking first when the changes to the one open would be lost.</summary>
    public async Task OpenAsync(string path)
    {
        if (IsExporting || (IsChanged && !_view.Confirm($"Open another video, without saving the changes to {Name}?")))
        {
            return;
        }

        StopPlaying();
        VideoInfoModel video;

        try
        {
            video = await _source.OpenAsync(path);
        }
        catch (VideoException ex)
        {
            _view.ShowProblem($"{Path.GetFileName(path)} can't be opened: {ex.Message}");

            return;
        }

        int opened = ++_opened;
        _video = video;
        _openFolder = Path.GetDirectoryName(path) ?? string.Empty;
        SaveFolders(openFolder: _openFolder);
        _segments = VideoCuts.Whole(video.Duration);
        _texts = [];
        _sounds = [];
        _drawings = [];
        _videoVolume = 1;
        _saved = Edit;
        _undo.Clear();
        _redo.Clear();
        _selected = null;
        _selectedText = null;
        _selectedSound = null;
        _selectedDrawing = null;
        _playhead = TimeSpan.Zero;
        _thumbnails.Clear();
        ResetMarkers();

        _view.ShowVideo(video);
        _view.ShowThumbnails([]);
        ShowEdit();
        ShowAll();
        await ReadThumbnailsAsync(opened, video);
    }

    public void Dispose()
    {
        _export?.Cancel();
        _playback?.Dispose();
        _playback = null;
        _source.Dispose();
    }

    /// <summary>The times of the file the timeline's pictures are of: evenly, about one a second.</summary>
    public static IReadOnlyList<TimeSpan> ThumbnailTimes(TimeSpan duration)
    {
        int count = Math.Clamp((int)Math.Ceiling(duration.TotalSeconds), 8, MaxThumbnails);

        return [.. Enumerable.Range(0, count).Select(index => TimeSpan.FromTicks(duration.Ticks * (2 * index + 1) / (2 * count)))];
    }

    private async Task ReadThumbnailsAsync(int opened, VideoInfoModel video)
    {
        IReadOnlyList<TimeSpan> times = ThumbnailTimes(video.Duration);

        for (int first = 0; first < times.Count; first += ThumbnailBatch)
        {
            TimeSpan[] batch = [.. times.Skip(first).Take(ThumbnailBatch)];
            IReadOnlyList<byte[]> images;

            try
            {
                images = await _source.FramesAtAsync(batch, ThumbnailHeight);
            }
            catch (VideoException)
            {
                // The timeline works without its pictures
                return;
            }

            if (opened != _opened)
            {
                return;
            }

            _thumbnails.AddRange(batch.Zip(images, (time, image) => new VideoThumbnailModel(time, image)));
            _view.ShowThumbnails([.. _thumbnails]);
        }
    }

    // The folders saved last, by this window or another: the dialogs start there
    private void ReadFolders()
    {
        if (_settings?.Load() is VideoEditorSettingsModel saved)
        {
            _openFolder = saved.OpenFolder.Length > 0 ? saved.OpenFolder : _openFolder;
            _soundFolder = saved.SoundFolder.Length > 0 ? saved.SoundFolder : _soundFolder;
        }
    }

    // One folder saved, the other as saved last, so a window never puts back another's older one
    private void SaveFolders(string? openFolder = null, string? soundFolder = null)
    {
        if (_settings is null)
        {
            return;
        }

        VideoEditorSettingsModel saved = _settings.Load() ?? new VideoEditorSettingsModel(string.Empty, string.Empty);
        _settings.Save(new VideoEditorSettingsModel(openFolder ?? saved.OpenFolder, soundFolder ?? saved.SoundFolder));
    }

    private async void OnOpenRequested(object? sender, EventArgs e)
    {
        ReadFolders();

        if (_view.AskOpenPath(_openFolder) is string path)
        {
            await OpenAsync(path);
        }
    }

    private async void OnFileDropped(object? sender, string path) => await OpenAsync(path);

    private void OnPlayheadMoved(object? sender, TimeSpan time) => MoveTo(time);

    private void OnStepRequested(object? sender, VideoStep step)
    {
        if (_video is null)
        {
            return;
        }

        TimeSpan frame = TimeSpan.FromSeconds(1 / Math.Max(1, _video.FramesPerSecond));
        TimeSpan second = TimeSpan.FromSeconds(1);

        MoveTo(step switch
        {
            VideoStep.PreviousFrame => _playhead - frame,
            VideoStep.NextFrame => _playhead + frame,
            VideoStep.SecondBack => _playhead - second,
            VideoStep.SecondForward => _playhead + second,
            VideoStep.Start => TimeSpan.Zero,
            _ => Length,
        });
    }

    private void OnSegmentSelected(object? sender, int? index)
    {
        _selected = index is int chosen && chosen >= 0 && chosen < _segments.Count ? chosen : null;
        _selectedText = null;
        _selectedSound = null;
        _selectedDrawing = null;
        ShowEdit();
        ShowAll();
    }

    private void OnAddTextRequested(object? sender, EventArgs e)
    {
        if (_video is null || IsExporting)
        {
            return;
        }

        StopPlaying();

        if (_view.AskText(VideoTexts.New(_playhead, Length), isNew: true) is not VideoTextModel text
            || text.Text.Trim().Length == 0)
        {
            return;
        }

        _selected = null;
        _selectedText = _texts.Count;
        _selectedSound = null;
        _selectedDrawing = null;
        Commit(Edit with { Texts = [.. _texts, VideoTexts.Fitted(text, VideoTextEdge.None, Length)] });
    }

    private void OnTextSelected(object? sender, int? index)
    {
        _selectedText = index is int chosen && chosen >= 0 && chosen < _texts.Count ? chosen : null;
        _selectedSound = null;
        _selectedDrawing = null;

        if (_selectedText is not null)
        {
            _selected = null;
        }

        ShowEdit();
        ShowAll();
    }

    private void OnTextEditRequested(object? sender, int index)
    {
        if (_video is null || IsExporting || index < 0 || index >= _texts.Count)
        {
            return;
        }

        StopPlaying();
        _selected = null;
        _selectedText = index;
        _selectedSound = null;
        _selectedDrawing = null;
        ShowEdit();

        if (_view.AskText(_texts[index], isNew: false) is not VideoTextModel text)
        {
            return;
        }

        // Emptied, it goes, as a text with nothing to say
        if (text.Text.Trim().Length == 0)
        {
            _selectedText = null;
            _selectedSound = null;
            _selectedDrawing = null;
            Commit(Edit with { Texts = [.. _texts.Where((_, other) => other != index)] });
        }
        else
        {
            Commit(Edit with { Texts = WithText(index, VideoTexts.Fitted(text, VideoTextEdge.None, Length)) });
        }
    }

    private void OnTextDragged(object? sender, VideoTextDragModel drag)
    {
        if (_video is null || IsExporting || drag.Index < 0 || drag.Index >= _texts.Count)
        {
            return;
        }

        _beforeDrag ??= Edit;
        _texts = WithText(drag.Index, VideoTexts.Fitted(drag.Text, drag.Edge, Length));
        _selected = null;
        _selectedText = drag.Index;
        _selectedSound = null;
        _selectedDrawing = null;
        EndDrag(drag.IsDone);
        ShowEdit();
        ShowAll();
    }

    private void OnTrimRequested(object? sender, VideoTrimModel trim)
    {
        if (_video is null || IsExporting)
        {
            return;
        }

        _beforeDrag ??= Edit;
        _segments = VideoCuts.Trimmed(_segments, trim.Index, trim.IsStart, trim.SourceTime, _video.Duration);

        if (trim.Index >= 0 && trim.Index < _segments.Count)
        {
            // The playhead on the edge dragged, so the frame shown is the one the part starts or ends with
            VideoSegmentModel segment = _segments[trim.Index];
            _playhead = trim.IsStart
                ? VideoCuts.StartOf(_segments, trim.Index)
                : VideoCuts.StartOf(_segments, trim.Index) + segment.Duration;
            _selected = trim.Index;
            _selectedText = null;
            _selectedSound = null;
            _selectedDrawing = null;
        }

        EndDrag(trim.IsDone);
        StopPlaying();
        ShowEdit();
        ShowAll();
    }

    private void OnMarkerMoved(object? sender, VideoMarkerDragModel drag)
    {
        if (_video is null || IsExporting)
        {
            return;
        }

        // Never past the other marker, so something is always kept
        _markers = drag.IsStart
            ? _markers with { Start = Clamp(drag.Time, TimeSpan.Zero, _markers.End - VideoCuts.MinLength) }
            : _markers with { End = Clamp(drag.Time, _markers.Start + VideoCuts.MinLength, Length) };
        _view.ShowMarkers(_markers);

        // The frame shown is the one the marker is on
        StopPlaying();
        MoveTo(drag.IsStart ? _markers.Start : _markers.End);
    }

    private void OnSplitAtMarkerRequested(object? sender, bool isStart)
    {
        TimeSpan time = isStart ? _markers.Start : _markers.End;

        if (_video is not null && !IsExporting && VideoCuts.CanSplit(_segments, time))
        {
            _selected = null;
            Commit(Edit with { Segments = VideoCuts.Split(_segments, time) });
        }
    }

    // A marker typed in goes there as if dragged; the playhead, as if clicked
    private void OnTimeEntered(object? sender, VideoTimeEntryModel entry)
    {
        switch (entry.Field)
        {
            case VideoTimeField.Playhead:
                MoveTo(entry.Time);
                break;
            case VideoTimeField.Start or VideoTimeField.End:
                OnMarkerMoved(sender, new VideoMarkerDragModel(entry.Field == VideoTimeField.Start, entry.Time, IsDone: true));
                break;
            default:
                MoveSelectedEnd(entry.Field == VideoTimeField.ItemStart, entry.Time);
                break;
        }
    }

    // An end of the drawing, text or sound selected moved there, as a drag of that end would: one step to undo
    private void MoveSelectedEnd(bool isStart, TimeSpan time)
    {
        VideoTextEdge edge = isStart ? VideoTextEdge.Start : VideoTextEdge.End;

        if (_selectedDrawing is int drawing)
        {
            VideoDrawingModel shown = _drawings[drawing];
            OnDrawingDragged(this, new VideoDrawingDragModel(
                drawing, isStart ? shown with { Start = time } : shown with { End = time }, edge, IsDone: true));
        }
        else if (_selectedText is int text)
        {
            VideoTextModel shown = _texts[text];
            OnTextDragged(this, new VideoTextDragModel(
                text, isStart ? shown with { Start = time } : shown with { End = time }, edge, IsDone: true));
        }
        else if (_selectedSound is int sound)
        {
            // Its start moves where in its file it starts with it, as dragging it does, so what plays at its end stays
            VideoSoundModel played = _sounds[sound];
            OnSoundDragged(this, new VideoSoundDragModel(
                sound,
                isStart
                    ? played with { Start = time, FileStart = played.FileStart + (time - played.Start) }
                    : played with { End = time },
                edge,
                IsDone: true));
        }
    }

    private VideoItemTimesModel? SelectedTimes() =>
        _selectedDrawing is int drawing ? new VideoItemTimesModel("Drawing", _drawings[drawing].Start, _drawings[drawing].End)
        : _selectedText is int text ? new VideoItemTimesModel("Text", _texts[text].Start, _texts[text].End)
        : _selectedSound is int sound ? new VideoItemTimesModel("Sound", _sounds[sound].Start, _sounds[sound].End)
        : null;

    private void OnSectionDragged(object? sender, VideoSectionDragModel drag)
    {
        if (_video is null || IsExporting || Length < VideoCuts.MinLength)
        {
            return;
        }

        // Its ends in order, never shorter than a part can be
        TimeSpan from = Clamp(drag.From < drag.To ? drag.From : drag.To, TimeSpan.Zero, Length);
        TimeSpan to = Clamp(drag.From < drag.To ? drag.To : drag.From, TimeSpan.Zero, Length);

        if (to - from < VideoCuts.MinLength)
        {
            to = from + VideoCuts.MinLength > Length ? Length : from + VideoCuts.MinLength;
            from = to - VideoCuts.MinLength;
        }

        _markers = new VideoMarkersModel(from, to);
        _view.ShowMarkers(_markers);

        // The frame under the pointer
        StopPlaying();
        MoveTo(drag.To);
    }

    private void OnSplitSectionRequested(object? sender, EventArgs e)
    {
        if (_video is null || IsExporting || !_markers.IsShading(Length))
        {
            return;
        }

        // The end first: a split never moves the times before it
        IReadOnlyList<VideoSegmentModel> split = VideoCuts.Split(VideoCuts.Split(_segments, _markers.End), _markers.Start);

        // The section selected, so Delete or Speed takes it
        _selected = VideoCuts.At(split, _markers.Start).Index;
        _selectedText = null;
        _selectedSound = null;
        _selectedDrawing = null;
        Commit(Edit with { Segments = split });
    }

    private void OnCutShadedRequested(object? sender, EventArgs e) => CutShaded();

    private void OnMarkersReset(object? sender, EventArgs e)
    {
        ResetMarkers();
        ShowAll();
    }

    // Keeps only what's between the markers, which then go back to the ends
    private void CutShaded()
    {
        if (_video is null || IsExporting || !_markers.IsShading(Length))
        {
            return;
        }

        TimeSpan playhead = _playhead - _markers.Start;
        _selected = null;
        Commit(Edit with { Segments = VideoCuts.Between(_segments, _markers.Start, _markers.End) });
        MoveTo(playhead);
    }

    private void ResetMarkers()
    {
        _markers = new VideoMarkersModel(TimeSpan.Zero, Length);
        _markedLength = Length;
        _view.ShowMarkers(_markers);
    }

    private static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max) =>
        value > max ? max : value < min ? min : value;

    private void OnSpeedRequested(object? sender, double speed)
    {
        if (_video is null || IsExporting || SpeedTarget() is not int index)
        {
            return;
        }

        // The playhead stays on the same frame, which is now played sooner or later
        (int at, TimeSpan source) = VideoCuts.At(_segments, _playhead);
        IReadOnlyList<VideoSegmentModel> changed = VideoCuts.WithSpeed(_segments, index, speed);
        Commit(Edit with { Segments = changed });
        MoveTo(VideoCuts.OutputOf(_segments, at, source));
    }

    private async void OnAddSoundRequested(object? sender, EventArgs e)
    {
        if (_video is null || IsExporting)
        {
            return;
        }

        StopPlaying();
        ReadFolders();

        if (_view.AskSoundPath(_soundFolder.Length > 0 ? _soundFolder : _openFolder) is not string path)
        {
            return;
        }

        TimeSpan fileLength;

        try
        {
            fileLength = await _source.SoundLengthAsync(path);
        }
        catch (VideoException ex)
        {
            _view.ShowProblem($"{Path.GetFileName(path)} can't be added: {ex.Message}");

            return;
        }

        // The video may have been closed or saved meanwhile
        if (_video is null || IsExporting)
        {
            return;
        }

        _soundFolder = Path.GetDirectoryName(path) ?? string.Empty;
        SaveFolders(soundFolder: _soundFolder);
        _selected = null;
        _selectedText = null;
        _selectedSound = _sounds.Count;
        _selectedDrawing = null;
        Commit(Edit with { Sounds = [.. _sounds, VideoSounds.New(path, fileLength, _playhead, Length)] });
    }

    private void OnSoundSelected(object? sender, int? index)
    {
        _selectedSound = index is int chosen && chosen >= 0 && chosen < _sounds.Count ? chosen : null;

        if (_selectedSound is not null)
        {
            _selected = null;
            _selectedText = null;
            _selectedDrawing = null;
        }

        ShowEdit();
        ShowAll();
    }

    private async void OnAddDrawingRequested(object? sender, EventArgs e)
    {
        if (_video is null || IsExporting)
        {
            return;
        }

        StopPlaying();
        TimeSpan playhead = _playhead;

        if (await AskDrawingAsync(playhead, []) is not { Count: > 0 } annotations)
        {
            return;
        }

        _selected = null;
        _selectedText = null;
        _selectedSound = null;
        _selectedDrawing = _drawings.Count;
        Commit(Edit with { Drawings = [.. _drawings, VideoDrawings.New(annotations, playhead, Length)] });
    }

    private async void OnDrawingEditRequested(object? sender, int index)
    {
        if (_video is null || IsExporting || index < 0 || index >= _drawings.Count)
        {
            return;
        }

        StopPlaying();
        VideoDrawingModel drawing = _drawings[index];
        SelectDrawing(index);

        if (await AskDrawingAsync(drawing.Start, drawing.Annotations) is not { } annotations
            || index >= _drawings.Count || _drawings[index] != drawing)
        {
            return;
        }

        // Emptied, it goes
        if (annotations.Count == 0)
        {
            _selectedDrawing = null;
            Commit(Edit with { Drawings = [.. _drawings.Where((_, other) => other != index)] });
        }
        else
        {
            Commit(Edit with { Drawings = WithDrawing(index, drawing with { Annotations = annotations }) });
        }
    }

    private void OnDrawingSelected(object? sender, int? index)
    {
        SelectDrawing(index is int chosen && chosen >= 0 && chosen < _drawings.Count ? chosen : null);
        ShowEdit();
        ShowAll();
    }

    private void OnDrawingDragged(object? sender, VideoDrawingDragModel drag)
    {
        if (_video is null || IsExporting || drag.Index < 0 || drag.Index >= _drawings.Count)
        {
            return;
        }

        _beforeDrag ??= Edit;
        _drawings = WithDrawing(drag.Index, VideoDrawings.Fitted(drag.Drawing, drag.Edge, Length));
        SelectDrawing(drag.Index);
        EndDrag(drag.IsDone);
        ShowEdit();
        ShowAll();
    }

    // The frame at this time of the result, at the video's size, drawn over in the view; null when it can't be read
    private async Task<IReadOnlyList<Snipping.Models.AnnotationModel>?> AskDrawingAsync(
        TimeSpan time,
        IReadOnlyList<Snipping.Models.AnnotationModel> annotations)
    {
        if (_video is not VideoInfoModel video)
        {
            return null;
        }

        int opened = _opened;
        byte[] frame;

        try
        {
            frame = await _source.FrameAtAsync(FrameTimeAt(time), video.Width, video.Height);
        }
        catch (VideoException ex)
        {
            _view.ShowProblem($"The frame to draw over can't be read: {ex.Message}");

            return null;
        }

        // Another video opened meanwhile
        return opened == _opened && !IsExporting ? _view.AskDrawing(frame, annotations) : null;
    }

    // A drawing selected, and nothing else; or none
    private void SelectDrawing(int? index)
    {
        _selectedDrawing = index;

        if (index is not null)
        {
            _selected = null;
            _selectedText = null;
            _selectedSound = null;
        }
    }

    private IReadOnlyList<VideoDrawingModel> WithDrawing(int index, VideoDrawingModel drawing) =>
        [.. _drawings.Select((other, at) => at == index ? drawing : other)];

    private void OnSoundDragged(object? sender, VideoSoundDragModel drag)
    {
        if (_video is null || IsExporting || drag.Index < 0 || drag.Index >= _sounds.Count)
        {
            return;
        }

        _beforeDrag ??= Edit;
        _sounds = [.. _sounds.Select((other, at) => at == drag.Index ? VideoSounds.Fitted(drag.Sound, drag.Edge, Length) : other)];
        _selected = null;
        _selectedText = null;
        _selectedSound = drag.Index;
        _selectedDrawing = null;
        EndDrag(drag.IsDone);
        ShowEdit();
        ShowAll();
    }

    private void OnVolumeRequested(object? sender, double volume)
    {
        if (_video is null || IsExporting || !VideoSounds.Volumes.Contains(volume))
        {
            return;
        }

        // The sound selected, else the video's own sound
        Commit(_selectedSound is int index
            ? Edit with { Sounds = [.. _sounds.Select((sound, at) => at == index ? sound with { Volume = volume } : sound)] }
            : Edit with { VideoVolume = volume });
    }

    private void OnSplitRequested(object? sender, EventArgs e)
    {
        if (_video is not null && !IsExporting && VideoCuts.CanSplit(_segments, _playhead))
        {
            _selected = null;
            Commit(Edit with { Segments = VideoCuts.Split(_segments, _playhead) });
        }
    }

    private void OnDeleteRequested(object? sender, EventArgs e)
    {
        if (_video is null || IsExporting)
        {
            return;
        }

        // The text or the sound selected, else the part selected, else the part at the playhead
        if (_selectedText is int text)
        {
            _selectedText = null;
            _selectedSound = null;
            _selectedDrawing = null;
            Commit(Edit with { Texts = [.. _texts.Where((_, other) => other != text)] });

            return;
        }

        if (_selectedDrawing is int drawing)
        {
            _selectedDrawing = null;
            Commit(Edit with { Drawings = [.. _drawings.Where((_, other) => other != drawing)] });

            return;
        }

        if (_selectedSound is int sound)
        {
            _selectedSound = null;
            _selectedDrawing = null;
            Commit(Edit with { Sounds = [.. _sounds.Where((_, other) => other != sound)] });

            return;
        }

        if (_segments.Count < 2)
        {
            return;
        }

        int index = _selected ?? VideoCuts.At(_segments, _playhead).Index;
        IReadOnlyList<VideoSegmentModel> kept = VideoCuts.Delete(_segments, index);

        // The markers stay on the same frames: a part split off at one and deleted leaves the other where it was
        TimeSpan from = VideoCuts.StartOf(_segments, index);
        TimeSpan gone = _segments[index].Duration;
        TimeSpan Kept(TimeSpan time) => time <= from ? time : time >= from + gone ? time - gone : from;
        _markers = new VideoMarkersModel(Kept(_markers.Start), Kept(_markers.End));
        _markedLength = VideoCuts.LengthOf(kept);

        if (_markers.End - _markers.Start < VideoCuts.MinLength)
        {
            _markers = new VideoMarkersModel(TimeSpan.Zero, _markedLength);
        }

        _view.ShowMarkers(_markers);

        _selected = null;
        Commit(Edit with { Segments = kept });
        MoveTo(VideoCuts.StartOf(_segments, Math.Min(index, _segments.Count - 1)));
    }

    private void OnUndoRequested(object? sender, EventArgs e)
    {
        if (!IsExporting && _undo.TryPop(out VideoEditModel? before))
        {
            _redo.Push(Edit);
            Restore(before);
        }
    }

    private void OnRedoRequested(object? sender, EventArgs e)
    {
        if (!IsExporting && _redo.TryPop(out VideoEditModel? after))
        {
            _undo.Push(Edit);
            Restore(after);
        }
    }

    private void OnPlayToggled(object? sender, EventArgs e)
    {
        if (IsPlaying)
        {
            StopPlaying();
            ShowAll();

            return;
        }

        if (_video is null || IsExporting)
        {
            return;
        }

        // Only between the markers: from the start marker when the playhead is outside them or at the end one
        if (_playhead < _markers.Start || _playhead >= _markers.End)
        {
            _playhead = _markers.Start;
        }

        StartPlaying();
        ShowAll();
    }

    private void OnPlaybackTicked(object? sender, EventArgs e)
    {
        if (_playback is not IVideoPlayback playback)
        {
            return;
        }

        TimeSpan position = playback.Position;
        _playhead = position < TimeSpan.Zero ? TimeSpan.Zero : position > Length ? Length : position;

        if (playback.TakeFrame() is VideoFrameModel frame)
        {
            _view.ShowPlaybackFrame(frame);
        }

        // Stops at the end marker, on its frame
        if (_playhead >= _markers.End && playback.Problem is null)
        {
            StopPlaying();
            _playhead = _markers.End;
            ShowAll();

            return;
        }

        if (playback.IsEnded)
        {
            string? problem = playback.Problem;
            StopPlaying();

            if (problem is not null)
            {
                _view.ShowProblem($"{Name} can't be played: {problem}");
            }
            else
            {
                _playhead = Length;
            }
        }

        ShowAll();
    }

    // Plays from the playhead what is made now, with its sounds; says why when Windows can't
    private void StartPlaying()
    {
        if (_video is null)
        {
            return;
        }

        (int width, int height) = FrameSize(_video);

        try
        {
            _playback = _source.Play(Edit, _playhead, width, height);
        }
        catch (VideoException ex)
        {
            _view.ShowProblem($"{Name} can't be played: {ex.Message}");

            return;
        }

        _view.ShowPlaying(true);
    }

    private async void OnExportRequested(object? sender, EventArgs e)
    {
        if (_video is null || IsExporting)
        {
            return;
        }

        StopPlaying();

        // What's shaded isn't cut yet: the user says which they meant
        if (_markers.IsShading(Length) && _view.Confirm("Cut the shaded parts before saving? No saves them too."))
        {
            CutShaded();
        }

        string suggested =$"{Path.GetFileNameWithoutExtension(_video.Path)} (edited).mp4";

        if (_view.AskExportPath(suggested, Path.GetDirectoryName(_video.Path) ?? string.Empty) is not string path)
        {
            return;
        }

        // The file open is read while the new one is written, and stays as it was
        if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(_video.Path), StringComparison.OrdinalIgnoreCase))
        {
            _view.ShowProblem($"Choose another name: {Name} is the video being edited, which stays as it was.");

            return;
        }

        VideoEditModel edit = Edit;
        using var export = new CancellationTokenSource();
        _export = export;
        _view.ShowExporting(0);
        ShowAll();

        try
        {
            await _source.ExportAsync(edit, path, new Reporter(_view), export.Token);
            _saved = edit;
            _view.ShowNotice($"Saved {Path.GetFileName(path)}");
        }
        catch (OperationCanceledException)
        {
            _view.ShowNotice("Not saved: cancelled");
        }
        catch (VideoException ex)
        {
            _view.ShowProblem($"{Path.GetFileName(path)} couldn't be saved: {ex.Message}");
        }
        finally
        {
            _export = null;
            _view.ShowExporting(null);
            ShowAll();
        }
    }

    private void OnExportCancelled(object? sender, EventArgs e) => _export?.Cancel();

    private void OnCloseRequested(object? sender, CancelEventArgs e)
    {
        if (IsExporting)
        {
            if (_view.Confirm($"{Name} is being saved. Stop saving it, and close?"))
            {
                _export?.Cancel();
            }
            else
            {
                e.Cancel = true;
            }

            return;
        }

        if (IsChanged && !_view.Confirm($"Close without saving the changes to {Name}?"))
        {
            e.Cancel = true;
        }
    }

    private void Commit(VideoEditModel edit)
    {
        if (edit.IsSameAs(Edit))
        {
            return;
        }

        _undo.Push(Edit);
        _redo.Clear();
        Apply(edit);
        AfterChange();
    }

    private void Restore(VideoEditModel edit)
    {
        Apply(edit);
        _selected = null;
        _selectedText = null;
        _selectedSound = null;
        _selectedDrawing = null;
        AfterChange();
    }

    private void Apply(VideoEditModel edit)
    {
        _segments = edit.Segments;
        _texts = edit.Texts;
        _sounds = edit.Sounds;
        _drawings = edit.Drawings;
        _videoVolume = edit.VideoVolume;
    }

    // A drag let go is one step to undo, when it changed anything
    private void EndDrag(bool isDone)
    {
        if (!isDone || _beforeDrag is not VideoEditModel before)
        {
            return;
        }

        _beforeDrag = null;

        if (!before.IsSameAs(Edit))
        {
            _undo.Push(before);
            _redo.Clear();
        }
    }

    private IReadOnlyList<VideoTextModel> WithText(int index, VideoTextModel text) =>
        [.. _texts.Select((other, at) => at == index ? text : other)];

    private void ShowEdit()
    {
        // Markers on a video that's now longer or shorter go back to its ends
        if (_markedLength != Length)
        {
            ResetMarkers();
        }

        _view.ShowSegments(_segments, _selected);
        _view.ShowGaps(_video is null ? [] : VideoCuts.Gaps(_segments, _video.Duration));
        _view.ShowTexts(_texts, _selectedText);
        _view.ShowSounds(_sounds, _selectedSound);
        _view.ShowDrawings(_drawings, _selectedDrawing);
        _view.ShowSelectedTimes(SelectedTimes());
    }

    private void AfterChange()
    {
        if (_playhead > Length)
        {
            _playhead = Length;
        }

        // Playing goes on with what is made now: the player has what was made when it started
        if (IsPlaying)
        {
            StopPlaying();
            StartPlaying();
        }

        ShowEdit();
        ShowAll();
    }

    private void MoveTo(TimeSpan time)
    {
        if (_video is null)
        {
            return;
        }

        _playhead = time < TimeSpan.Zero ? TimeSpan.Zero : time > Length ? Length : time;

        // Playing goes on from the playhead, between the markers; put outside them, it stops there
        if (IsPlaying && (_playhead < _markers.Start || _playhead >= _markers.End))
        {
            StopPlaying();
        }

        _playback?.Seek(_playhead);
        ShowAll();
    }

    private void StopPlaying()
    {
        if (_playback is IVideoPlayback playback)
        {
            _playback = null;
            playback.Dispose();
            _view.ShowPlaying(false);
        }
    }

    private void ShowAll()
    {
        _view.ShowTitle(_video is null ? Title : $"{Name}{(IsChanged ? " *" : string.Empty)} - {Title}");
        _view.ShowPlayhead(_playhead);
        _view.ShowCommands(new VideoCommandsModel(
            CanPlay: _video is not null && !IsExporting,
            CanSplit: _video is not null && !IsExporting && VideoCuts.CanSplit(_segments, _playhead),
            CanDelete: _video is not null && !IsExporting
                && (_selectedText is not null || _selectedSound is not null || _selectedDrawing is not null
                    || _segments.Count > 1),
            CanUndo: !IsExporting && _undo.Count > 0,
            CanRedo: !IsExporting && _redo.Count > 0,
            CanExport: _video is not null && !IsExporting,
            CanAddText: _video is not null && !IsExporting,
            Speed: !IsExporting && SpeedTarget() is int index ? _segments[index].Speed : null,
            CanAddSound: _video is not null && !IsExporting,
            Volume: _video is null || IsExporting ? null
                : _selectedSound is int sound ? _sounds[sound].Volume
                : _videoVolume,
            IsSoundVolume: _selectedSound is not null,
            CanAddDrawing: _video is not null && !IsExporting));
        _view.ShowStatus(Status());

        // While playing, the frames come from the player
        if (!IsPlaying)
        {
            ShowFrame();
        }
    }

    // The part Speed changes: the one selected, or else the one at the playhead
    // "This part plays 8.00 s, from 0:12.00 to 0:20.00 of the file, 2.00 s left out before it": what a trim hides, as it's dragged
    private string PartInFile(int index)
    {
        VideoSegmentModel segment = _segments[index];
        TimeSpan before = segment.Start - (index > 0 ? _segments[index - 1].End : TimeSpan.Zero);
        TimeSpan after = (index < _segments.Count - 1 ? _segments[index + 1].Start : _video!.Duration) - segment.End;
        var left = new List<string>();

        if (before >= TimeSpan.FromMilliseconds(10))
        {
            left.Add($"{VideoCuts.FormatLength(before)} left out before it");
        }

        if (after >= TimeSpan.FromMilliseconds(10))
        {
            left.Add($"{VideoCuts.FormatLength(after)} left out after it");
        }

        return $"This part plays {VideoCuts.FormatLength(segment.Duration)}, from {VideoCuts.FormatPrecise(segment.Start)}"
            + $" to {VideoCuts.FormatPrecise(segment.End)} of the file"
            + (left.Count > 0 ? ", " + string.Join(" and ", left) : "");
    }

    private int? SpeedTarget() =>
        _video is null || _segments.Count == 0 ? null : _selected ?? VideoCuts.At(_segments, _playhead).Index;

    private string Status()
    {
        if (_video is null)
        {
            return "Open a video (Ctrl+O), or drop one here.";
        }

        string status = $"{VideoCuts.Format(_playhead)} / {VideoCuts.Format(Length)}";

        if (_segments.Count > 1 || Length != _video.Duration)
        {
            status += $"   {_segments.Count} {(_segments.Count == 1 ? "part" : "parts")} kept of"
                + $" {VideoCuts.Format(_video.Duration)}";
        }

        if (_markers.IsShading(Length))
        {
            status += $"   Markers keep {VideoCuts.Format(_markers.Start)} to {VideoCuts.Format(_markers.End)}"
                + $", {VideoCuts.FormatLength(_markers.End - _markers.Start)}"
                + " (right-click one to split there or cut the shaded parts)";
        }

        // The part selected (or trimmed) as times of the file, and what is left out on each side of it
        if (_selected is int kept && kept < _segments.Count)
        {
            status += $"   {PartInFile(kept)}";
        }

        if (SpeedTarget() is int part && _segments[part].Speed != 1)
        {
            status += $"   This part plays at {VideoCuts.FormatSpeed(_segments[part].Speed)}";
        }

        if (_selectedText is int index)
        {
            VideoTextModel text = _texts[index];
            status += $"   Text from {VideoCuts.Format(text.Start)} to {VideoCuts.Format(text.End)}"
                + " (double-click to change it)";
        }

        if (_selectedDrawing is int drawing)
        {
            VideoDrawingModel shown = _drawings[drawing];
            status += $"   Drawing from {VideoCuts.Format(shown.Start)} to {VideoCuts.Format(shown.End)}"
                + " (double-click to change it)";
        }

        if (_selectedSound is int sound)
        {
            VideoSoundModel selected = _sounds[sound];
            status += $"   {selected.Name} from {VideoCuts.Format(selected.Start)} to {VideoCuts.Format(selected.End)}"
                + $", volume {VideoSounds.FormatVolume(selected.Volume)}";
        }
        else if (_videoVolume != 1)
        {
            status += $"   Video's sound {VideoSounds.FormatVolume(_videoVolume)}";
        }

        return status;
    }

    // The time in the file of the frame shown at this time of the result
    private TimeSpan FrameTimeAt(TimeSpan output)
    {
        (int index, TimeSpan source) = VideoCuts.At(_segments, output);

        // The end of a part is past its last frame: that frame, then
        VideoSegmentModel segment = _segments[index];
        TimeSpan last = segment.End - TimeSpan.FromMilliseconds(1);

        return source > last ? (last > segment.Start ? last : segment.Start) : source;
    }

    private async void ShowFrame()
    {
        if (_video is null)
        {
            _view.ShowFrame(null);

            return;
        }

        _frameWanted = FrameTimeAt(_playhead);

        if (_isReadingFrame)
        {
            return;
        }

        _isReadingFrame = true;

        try
        {
            while (_frameWanted is TimeSpan wanted)
            {
                _frameWanted = null;
                int opened = _opened;
                (int width, int height) = FrameSize(_video);
                byte[] image;

                try
                {
                    image = await _source.FrameAtAsync(wanted, width, height);
                }
                catch (VideoException)
                {
                    continue;
                }

                if (opened == _opened)
                {
                    _view.ShowFrame(image);
                }
            }
        }
        finally
        {
            _isReadingFrame = false;
        }
    }

    private static (int Width, int Height) FrameSize(VideoInfoModel video)
    {
        double scale = Math.Min(1, (double)MaxFrameSize / Math.Max(video.Width, video.Height));

        return (Math.Max(1, (int)(video.Width * scale)), Math.Max(1, (int)(video.Height * scale)));
    }

    // Straight to the view: the source reports on the thread that started the save
    private sealed class Reporter(IVideoEditorView view) : IProgress<double>
    {
        public void Report(double value) => view.ShowExporting(Math.Clamp(value, 0, 100));
    }
}
