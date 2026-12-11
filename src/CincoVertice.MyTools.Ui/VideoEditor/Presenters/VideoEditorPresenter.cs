using System.ComponentModel;
using System.Globalization;
using CincoVertice.MyTools.Ui.VideoEditor.Interfaces;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using CincoVertice.MyTools.Ui.VideoEditor.Views;

namespace CincoVertice.MyTools.Ui.VideoEditor.Presenters;

/// <summary>
///     Cuts a video into the parts to keep: split at the playhead, delete a part, drag a part's edges to trim it, play
///     a part faster or slower; puts drawings (texts among them) over it, on a layer of their own, and sound files with it,
///     each at a volume of its own, as the video's own sound is; all with undo. Then saves the parts, one after the other, with the
///     drawings and the sounds, as an MP4 or a GIF. The file opened is never changed.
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
    private readonly IVoiceRecorder? _recorder;
    private readonly TimeProvider _time;
    private readonly Stack<VideoEditModel> _undo = new();
    private readonly Stack<VideoEditModel> _redo = new();
    private readonly List<VideoThumbnailModel> _thumbnails = [];

    // The files whose waveform was asked for, by path; the video opened as ""
    private readonly HashSet<string> _waveforms = new(StringComparer.OrdinalIgnoreCase);

    private VideoInfoModel? _video;

    // The videos added to the one opened (Add video), by path
    private readonly Dictionary<string, VideoInfoModel> _added = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<VideoSegmentModel> _segments = [];
    private IReadOnlyList<VideoOverlayModel> _overlays = [];
    private IReadOnlyList<VideoSoundModel> _sounds = [];
    private IReadOnlyList<VideoDrawingModel> _drawings = [];
    private double _videoVolume = 1;

    // What was saved last, or opened: anything else is a change the user is asked about before it's lost
    private VideoEditModel _saved = new([]);
    private int? _selected;
    private int? _selectedOverlay;
    private int? _selectedSound;
    private int? _selectedDrawing;
    private TimeSpan _playhead;

    // The start and end markers, and the length they were put on: when it changes, they go back to the ends
    private VideoMarkersModel _markers = new(TimeSpan.Zero, TimeSpan.Zero);
    private TimeSpan _markedLength;

    // What was made as it was when an edge, a drawing or a sound started being dragged, for its one undo step
    private VideoEditModel? _beforeDrag;

    // What plays, while it plays
    private IVideoPlayback? _playback;

    // The voice being recorded, from asking the microphone until its sound is added
    private VoiceRecording? _recording;

    // One frame asked for at a time; the time wanted last is asked for when it comes
    private bool _isReadingFrame;
    private Shown? _frameWanted;

    // Pictures of an older video that come late are dropped
    private int _opened;

    private CancellationTokenSource? _export;

    // True while _export is a search for waits, not a save
    private bool _isFindingWaits;

    // What Find waits did last, offered again
    private VideoWaitOptionsModel _waitOptions = VideoWaitOptionsModel.Default;
    private string _openFolder = string.Empty;
    private string _soundFolder = string.Empty;

    /// <param name="settings">Keeps the folders opened from last, across windows and restarts; none in tests by default.</param>
    /// <param name="recorder">Records a voice-over from the microphone; none, Record voice is off. Disposed with this.</param>
    /// <param name="time">Times the recording against the video playing; the system's by default.</param>
    public VideoEditorPresenter(
        IVideoEditorView view,
        IVideoSource source,
        IVideoEditorSettingsStore? settings = null,
        IVoiceRecorder? recorder = null,
        TimeProvider? time = null)
    {
        _view = view;
        _source = source;
        _settings = settings;
        _recorder = recorder;
        _time = time ?? TimeProvider.System;
    }

    private TimeSpan Length => VideoTracks.LengthOf(_segments, _overlays);

    private VideoEditModel Edit =>
        new(_segments) { Overlays = _overlays, Sounds = _sounds, Drawings = _drawings, VideoVolume = _videoVolume };

    private bool IsChanged => _video is not null && !Edit.IsSameAs(_saved);

    private bool IsExporting => _export is not null;

    // Saving, looking for waits or recording a voice: nothing else changes the edit meanwhile
    private bool IsBusy => IsExporting || _recording is not null;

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
        _view.OverlaySelected += OnOverlaySelected;
        _view.PartMoved += OnPartMoved;
        _view.OverlayLookChanged += OnOverlayLookChanged;
        _view.FadeRequested += OnFadeRequested;
        _view.AddVideoRequested += OnAddVideoRequested;
        _view.FindWaitsRequested += OnFindWaitsRequested;
        _view.MarkerMoved += OnMarkerMoved;
        _view.SplitAtMarkerRequested += OnSplitAtMarkerRequested;
        _view.CutShadedRequested += OnCutShadedRequested;
        _view.MarkersReset += OnMarkersReset;
        _view.SectionDragged += OnSectionDragged;
        _view.TimeEntered += OnTimeEntered;
        _view.SplitSectionRequested += OnSplitSectionRequested;
        _view.AddDrawingRequested += OnAddDrawingRequested;
        _view.DrawingSelected += OnDrawingSelected;
        _view.DrawingEditRequested += OnDrawingEditRequested;
        _view.DrawingDragged += OnDrawingDragged;
        _view.AddSoundRequested += OnAddSoundRequested;
        _view.RecordVoiceToggled += OnRecordVoiceToggled;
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
        _view.ShowOverlays(_overlays, null);
        _view.ShowPlaying(false);
        _view.ShowSounds(_sounds, null);
        _view.ShowRecording(null);
        _view.ShowDrawings(_drawings, null);
        _view.ShowMarkers(_markers);
        _view.ShowExporting(null);
        ShowAll();
    }

    /// <summary>Opens a video, asking first when the changes to the one open would be lost.</summary>
    public async Task OpenAsync(string path)
    {
        if (IsBusy || (IsChanged && !_view.Confirm($"Open another video, without saving the changes to {Name}?")))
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
        _overlays = [];
        _added.Clear();
        _sounds = [];
        _drawings = [];
        _videoVolume = 1;
        _saved = Edit;
        _undo.Clear();
        _redo.Clear();
        _selected = null;
        _selectedOverlay = null;
        _selectedSound = null;
        _selectedDrawing = null;
        _playhead = TimeSpan.Zero;
        _thumbnails.Clear();
        _waveforms.Clear();
        ResetMarkers();

        _view.ShowVideo(video);
        _view.ShowThumbnails([]);
        ShowEdit();
        ShowAll();
        _ = ReadWaveformAsync(opened, file: null, path);
        await ReadThumbnailsAsync(opened, video, file: null);
    }

    public void Dispose()
    {
        _export?.Cancel();

        // A voice being recorded is dropped: there's no window left to add it to
        VoiceRecording? dropped = _recording;
        _recording = null;
        _recorder?.Dispose();

        if (dropped is not null)
        {
            TryDelete(dropped.Path);
        }

        _playback?.Dispose();
        _playback = null;
        _source.Dispose();
    }

    // How loud a file's sound is along it, read once per file in the background, shown when it comes, if the same
    // video is still open; a file without sound, or one Windows can't read, shows none
    private async Task ReadWaveformAsync(int opened, string? file, string path)
    {
        if (!_waveforms.Add(file ?? string.Empty))
        {
            return;
        }

        try
        {
            if (await _source.WaveformAsync(path, CancellationToken.None) is VideoWaveformModel waveform && opened == _opened)
            {
                _view.ShowWaveform(file, waveform);
            }
        }
        catch (VideoException)
        {
            // No waveform: the timeline draws the parts without one
        }
    }

    /// <summary>The times of the file the timeline's pictures are of: evenly, about one a second.</summary>
    public static IReadOnlyList<TimeSpan> ThumbnailTimes(TimeSpan duration)
    {
        int count = Math.Clamp((int)Math.Ceiling(duration.TotalSeconds), 8, MaxThumbnails);

        return [.. Enumerable.Range(0, count).Select(index => TimeSpan.FromTicks(duration.Ticks * (2 * index + 1) / (2 * count)))];
    }

    // The pictures of the video opened (file null) or of a file added, after those read already
    private async Task ReadThumbnailsAsync(int opened, VideoInfoModel video, string? file)
    {
        IReadOnlyList<TimeSpan> times = ThumbnailTimes(video.Duration);

        for (int first = 0; first < times.Count; first += ThumbnailBatch)
        {
            TimeSpan[] batch = [.. times.Skip(first).Take(ThumbnailBatch)];
            IReadOnlyList<byte[]> images;

            try
            {
                images = await _source.FramesAtAsync(file, batch, ThumbnailHeight);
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

            _thumbnails.AddRange(batch.Zip(images, (time, image) => new VideoThumbnailModel(time, image, file)));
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
        _settings.Save(saved with
        {
            OpenFolder = openFolder ?? saved.OpenFolder,
            SoundFolder = soundFolder ?? saved.SoundFolder,
        });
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

    // How long a part's file is: the video opened, a video added, or, for a blank, as long as it may grow
    private TimeSpan FileLengthOf(VideoSegmentModel part) =>
        part.IsBlank ? TimeSpan.FromHours(10)
        : part.File is string file && _added.TryGetValue(file, out VideoInfoModel? added) ? added.Duration
        : _video?.Duration ?? part.End;

    // A part of the second track selected, and nothing else; the index is in the list about to be committed, if one
    private void SelectOverlay(int? index)
    {
        _selectedOverlay = index >= 0 ? index : null;

        if (_selectedOverlay is not null)
        {
            _selected = null;
            _selectedSound = null;
            _selectedDrawing = null;
        }
    }

    private void OnOverlaySelected(object? sender, int? index)
    {
        SelectOverlay(index < _overlays.Count ? index : null);
        ShowEdit();
        ShowAll();
    }

    // A part's fade in or out, as long as asked or as long as it can be, selected; one step to undo
    private void OnFadeRequested(object? sender, VideoFadeRequestModel fade)
    {
        if (_video is null || IsBusy
            || fade.Index < 0 || fade.Index >= (fade.OnSecondTrack ? _overlays.Count : _segments.Count))
        {
            return;
        }

        VideoSegmentModel part = fade.OnSecondTrack ? _overlays[fade.Index].Part : _segments[fade.Index];
        TimeSpan length = fade.Length < TimeSpan.Zero ? TimeSpan.Zero : fade.Length;
        TimeSpan longest = VideoFades.Longest(part, fade.IsIn);
        length = length > longest ? longest : length;
        VideoSegmentModel faded = fade.IsIn ? part with { FadeIn = length } : part with { FadeOut = length };

        if (fade.OnSecondTrack)
        {
            SelectOverlay(fade.Index);
        }
        else
        {
            _selectedOverlay = null;
            _selected = fade.Index;
            _selectedSound = null;
            _selectedDrawing = null;
        }

        if (faded == part)
        {
            ShowEdit();
            ShowAll();

            return;
        }

        if (fade.OnSecondTrack)
        {
            var overlays = _overlays.ToList();
            overlays[fade.Index] = overlays[fade.Index] with { Part = faded };
            Commit(Edit with { Overlays = overlays });
        }
        else
        {
            var segments = _segments.ToList();
            segments[fade.Index] = faded;
            Commit(Edit with { Segments = segments });
        }
    }

    // A part's fades, for the status bar; nothing without
    private static string FadesOf(VideoSegmentModel part)
    {
        (TimeSpan fadeIn, TimeSpan fadeOut) = VideoFades.LengthsOf(part);
        string[] fades =
        [
            .. fadeIn > TimeSpan.Zero ? [$"fades in {VideoCuts.FormatLength(fadeIn)}"] : Array.Empty<string>(),
            .. fadeOut > TimeSpan.Zero ? [$"fades out {VideoCuts.FormatLength(fadeOut)}"] : Array.Empty<string>(),
        ];

        return fades.Length > 0 ? ", " + string.Join(" and ", fades) : string.Empty;
    }

    // A part of the second track shown small or heard otherwise, as one step to undo
    private void OnOverlayLookChanged(object? sender, VideoOverlayLookModel look)
    {
        if (_video is null || IsBusy || look.Index < 0 || look.Index >= _overlays.Count)
        {
            return;
        }

        VideoOverlayModel overlay = _overlays[look.Index];
        VideoOverlayModel changed = overlay with { Sound = look.Sound, Inset = look.Inset };
        SelectOverlay(look.Index);

        if (changed == overlay)
        {
            ShowEdit();
            ShowAll();

            return;
        }

        var overlays = _overlays.ToList();
        overlays[look.Index] = changed;
        Commit(Edit with { Overlays = overlays });
    }

    // How a part of the second track is seen and heard, for the status bar, when not over the whole of the first
    private static string LookOf(VideoOverlayModel overlay)
    {
        string picture = overlay.Inset is VideoInsetModel inset
            ? $", small at the {VideoInsets.NameOf(inset.Corner)}"
            : string.Empty;
        string sound = overlay.Sound switch
        {
            VideoOverlaySound.Both => ", with the first track's sound",
            VideoOverlaySound.FirstTrack => ", the first track's sound only",
            _ => string.Empty,
        };

        return picture + sound;
    }

    // A part let go on a track: moved there, or along the second track; one step to undo
    private void OnPartMoved(object? sender, VideoPartMoveModel move)
    {
        if (_video is null || IsBusy
            || move.Index < 0 || move.Index >= (move.FromSecondTrack ? _overlays.Count : _segments.Count))
        {
            return;
        }

        TimeSpan at = move.At < TimeSpan.Zero ? TimeSpan.Zero : move.At;

        if (!move.FromSecondTrack && move.ToSecondTrack)
        {
            (IReadOnlyList<VideoSegmentModel> segments, IReadOnlyList<VideoOverlayModel> overlays, int index) =
                VideoTracks.ToSecondTrack(_segments, _overlays, move.Index, at);

            if (index >= 0)
            {
                SelectOverlay(index);
                Commit(Edit with { Segments = segments, Overlays = overlays });
            }
        }
        else if (move.FromSecondTrack && !move.ToSecondTrack)
        {
            (IReadOnlyList<VideoSegmentModel> segments, IReadOnlyList<VideoOverlayModel> overlays, int index) =
                VideoTracks.ToFirstTrack(_segments, _overlays, move.Index, at);
            _selectedOverlay = null;
            _selected = index;
            _selectedSound = null;
            _selectedDrawing = null;
            Commit(Edit with { Segments = segments, Overlays = overlays });
        }
        else if (move.FromSecondTrack)
        {
            (IReadOnlyList<VideoOverlayModel> overlays, int index) = VideoTracks.Moved(_overlays, move.Index, at);
            SelectOverlay(index);
            Commit(Edit with { Overlays = overlays });
        }
        else
        {
            // Along the first track: to its place among the others
            (IReadOnlyList<VideoSegmentModel> segments, int index) = VideoTracks.Reordered(_segments, move.Index, at);
            _selectedOverlay = null;
            _selected = index;
            _selectedSound = null;
            _selectedDrawing = null;

            if (ReferenceEquals(segments, _segments))
            {
                ShowEdit();
                ShowAll();

                return;
            }

            Commit(Edit with { Segments = segments });
        }
    }

    private async void OnAddVideoRequested(object? sender, EventArgs e)
    {
        if (_video is null || IsBusy)
        {
            return;
        }

        StopPlaying();
        ReadFolders();

        if (_view.AskOpenPath(_openFolder) is not string path)
        {
            return;
        }

        VideoInfoModel added;

        try
        {
            added = await _source.AddAsync(path);
        }
        catch (VideoException ex)
        {
            _view.ShowProblem($"{Path.GetFileName(path)} can't be added: {ex.Message}");

            return;
        }

        _openFolder = Path.GetDirectoryName(path) ?? string.Empty;
        SaveFolders(openFolder: _openFolder);
        bool isNew = !_added.ContainsKey(added.Path);
        _added[added.Path] = added;

        // On the second track at the playhead, or the nearest time free there, selected
        var part = new VideoSegmentModel(TimeSpan.Zero, added.Duration) { File = added.Path };
        (IReadOnlyList<VideoOverlayModel> overlays, int index) = VideoTracks.Added(_overlays, part, _playhead);
        SelectOverlay(index);
        Commit(Edit with { Overlays = overlays });

        if (isNew)
        {
            _ = ReadWaveformAsync(_opened, added.Path, added.Path);
            await ReadThumbnailsAsync(_opened, added, added.Path);
        }
    }

    private void OnSegmentSelected(object? sender, int? index)
    {
        _selected = index is int chosen && chosen >= 0 && chosen < _segments.Count ? chosen : null;
        _selectedOverlay = null;
        _selectedSound = null;
        _selectedDrawing = null;
        ShowEdit();
        ShowAll();
    }

    private void OnTrimRequested(object? sender, VideoTrimModel trim)
    {
        if (_video is null || IsBusy)
        {
            return;
        }

        _beforeDrag ??= Edit;

        if (trim.OnSecondTrack)
        {
            if (trim.Index >= 0 && trim.Index < _overlays.Count)
            {
                VideoSegmentModel part = _overlays[trim.Index].Part;
                _overlays = VideoTracks.Trimmed(_overlays, trim.Index, trim.IsStart, trim.SourceTime, FileLengthOf(part));
                VideoOverlayModel trimmed = _overlays[trim.Index];
                _playhead = trim.IsStart ? trimmed.At : trimmed.End;
                SelectOverlay(trim.Index);
            }
        }
        else
        {
            VideoSegmentModel? part = trim.Index >= 0 && trim.Index < _segments.Count ? _segments[trim.Index] : null;
            _segments = part is null
                ? _segments
                : VideoCuts.Trimmed(_segments, trim.Index, trim.IsStart, trim.SourceTime, FileLengthOf(part));
        }

        if (!trim.OnSecondTrack && trim.Index >= 0 && trim.Index < _segments.Count)
        {
            // The playhead on the edge dragged, so the frame shown is the one the part starts or ends with
            VideoSegmentModel segment = _segments[trim.Index];
            _playhead = trim.IsStart
                ? VideoCuts.StartOf(_segments, trim.Index)
                : VideoCuts.StartOf(_segments, trim.Index) + segment.Duration;
            _selected = trim.Index;
            _selectedOverlay = null;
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
        if (_video is null || IsBusy)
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

        if (_video is not null && !IsBusy && VideoCuts.CanSplit(_segments, time))
        {
            _selected = null;
            _selectedOverlay = null;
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

    // An end of the drawing or sound selected moved there, as a drag of that end would: one step to undo
    private void MoveSelectedEnd(bool isStart, TimeSpan time)
    {
        VideoTextEdge edge = isStart ? VideoTextEdge.Start : VideoTextEdge.End;

        if (_selectedDrawing is int drawing)
        {
            VideoDrawingModel shown = _drawings[drawing];
            OnDrawingDragged(this, new VideoDrawingDragModel(
                drawing, isStart ? shown with { Start = time } : shown with { End = time }, edge, IsDone: true));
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
        : _selectedSound is int sound ? new VideoItemTimesModel("Sound", _sounds[sound].Start, _sounds[sound].End)
        : null;

    private void OnSectionDragged(object? sender, VideoSectionDragModel drag)
    {
        if (_video is null || IsBusy || Length < VideoCuts.MinLength)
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
        if (_video is null || IsBusy || !_markers.IsShading(Length))
        {
            return;
        }

        // The end first: a split never moves the times before it
        IReadOnlyList<VideoSegmentModel> split = VideoCuts.Split(VideoCuts.Split(_segments, _markers.End), _markers.Start);

        // The section selected, so Delete or Speed takes it
        _selected = VideoCuts.At(split, _markers.Start).Index;
        _selectedOverlay = null;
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
        if (_video is null || IsBusy || !_markers.IsShading(Length))
        {
            return;
        }

        TimeSpan playhead = _playhead - _markers.Start;
        _selected = null;
        _selectedOverlay = null;
        Commit(Edit with
        {
            Segments = VideoCuts.Between(_segments, _markers.Start, _markers.End),
            Overlays = VideoTracks.Between(_overlays, _markers.Start, _markers.End),
        });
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
        if (_video is not null && !IsBusy && _selectedOverlay is int overlay)
        {
            Commit(Edit with { Overlays = VideoTracks.WithSpeed(_overlays, overlay, speed) });

            return;
        }

        if (_video is null || IsBusy || SpeedTarget() is not int index)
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
        if (_video is null || IsBusy)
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
        if (_video is null || IsBusy)
        {
            return;
        }

        _soundFolder = Path.GetDirectoryName(path) ?? string.Empty;
        SaveFolders(soundFolder: _soundFolder);
        _selected = null;
        _selectedOverlay = null;
        _selectedSound = _sounds.Count;
        _selectedDrawing = null;
        Commit(Edit with { Sounds = [.. _sounds, VideoSounds.New(path, fileLength, _playhead, Length)] });
        _ = ReadWaveformAsync(_opened, path, path);
    }

    // Record voice: plays from the playhead without sound while the microphone records, until it's pressed again,
    // playing stops or reaches the end marker; then the voice is a sound, where it was heard. Pressed while recording,
    // it stops
    private async void OnRecordVoiceToggled(object? sender, EventArgs e)
    {
        if (_recording is not null)
        {
            StopPlaying();
            ShowAll();

            return;
        }

        if (_recorder is null || _video is null || IsBusy)
        {
            return;
        }

        StopPlaying();

        // Between the markers, as playing
        if (_playhead < _markers.Start || _playhead >= _markers.End)
        {
            _playhead = _markers.Start;
        }

        int opened = _opened;
        var recording = new VoiceRecording(VoicePath(_video.Path), _playhead);
        _recording = recording;
        ShowAll();

        try
        {
            await _recorder.StartAsync(recording.Path);
        }
        catch (VideoException ex)
        {
            _recording = null;
            _view.ShowProblem($"Your voice can't be recorded: {ex.Message}");
            ShowAll();

            return;
        }

        // Closed meanwhile: Dispose dropped it
        if (_recording != recording)
        {
            return;
        }

        recording.Started = _time.GetTimestamp();
        recording.IsStarted = true;

        if (opened == _opened && _video is VideoInfoModel video)
        {
            (int width, int height) = FrameSize(video);

            try
            {
                _playback = _source.Play(Edit with { VideoVolume = 0, Sounds = [] }, recording.Start, width, height);
                _view.ShowPlaying(true);
                _view.ShowRecording(recording.Start);
            }
            catch (VideoException ex)
            {
                _view.ShowProblem($"{Name} can't be played: {ex.Message}");
                StopPlaying();
            }
        }

        ShowAll();
    }

    // Ends a recording and adds it as a sound from where it started, as heard with the video; one step to undo
    private async Task FinishRecordingAsync(VoiceRecording recording)
    {
        int opened = _opened;
        _view.ShowRecording(null);
        TimeSpan fileLength;

        try
        {
            await _recorder!.StopAsync();
            fileLength = await _source.SoundLengthAsync(recording.Path);
        }
        catch (VideoException ex)
        {
            _recording = null;
            _view.ShowProblem($"Your voice can't be added: {ex.Message}");
            ShowAll();

            return;
        }

        if (_recording != recording)
        {
            return;
        }

        _recording = null;

        // The file's time t is heard at Start + t - VideoStartedAfter: what was recorded before the video started is
        // skipped. It starts after the microphone, so a measure below zero (a first tick late) counts as none
        TimeSpan late = recording.VideoStartedAfter ?? TimeSpan.Zero;
        TimeSpan fileStart = late > TimeSpan.Zero ? late : TimeSpan.Zero;
        TimeSpan start = recording.Start;
        TimeSpan end = start + (fileLength - fileStart);
        end = end > Length ? Length : end;

        if (opened != _opened || _video is null || end - start < VideoCuts.MinLength)
        {
            TryDelete(recording.Path);
            ShowAll();

            return;
        }

        _selected = null;
        _selectedOverlay = null;
        _selectedSound = _sounds.Count;
        _selectedDrawing = null;
        Commit(Edit with { Sounds = [.. _sounds, new VideoSoundModel(recording.Path, start, end, fileStart, fileLength)] });
        _view.ShowNotice($"Recorded {Path.GetFileName(recording.Path)}");
        _ = ReadWaveformAsync(_opened, recording.Path, recording.Path);
    }

    // "trip voice 2.wav" beside the video, the first number free
    private static string VoicePath(string videoPath)
    {
        string folder = Path.GetDirectoryName(videoPath) ?? string.Empty;
        string name = Path.GetFileNameWithoutExtension(videoPath);

        for (int number = 1; ; number++)
        {
            string path = Path.Combine(folder, $"{name} voice {number}.wav");

            if (!File.Exists(path))
            {
                return path;
            }
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Left for the user
        }
        catch (UnauthorizedAccessException)
        {
            // Left for the user
        }
    }

    private void OnSoundSelected(object? sender, int? index)
    {
        _selectedSound = index is int chosen && chosen >= 0 && chosen < _sounds.Count ? chosen : null;

        if (_selectedSound is not null)
        {
            _selected = null;
            _selectedOverlay = null;
            _selectedDrawing = null;
        }

        ShowEdit();
        ShowAll();
    }

    private async void OnAddDrawingRequested(object? sender, EventArgs e)
    {
        if (_video is null || IsBusy)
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
        _selectedOverlay = null;
        _selectedSound = null;
        _selectedDrawing = _drawings.Count;
        Commit(Edit with { Drawings = [.. _drawings, VideoDrawings.New(annotations, playhead, Length)] });
    }

    private async void OnDrawingEditRequested(object? sender, int index)
    {
        if (_video is null || IsBusy || index < 0 || index >= _drawings.Count)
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
        if (_video is null || IsBusy || drag.Index < 0 || drag.Index >= _drawings.Count)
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
        byte[]? frame = null;
        VideoInsetFrameModel? inset;

        try
        {
            // Over a blank, the form gives a black frame
            Shown shown = ShownAt(time);

            if (shown.Time is TimeSpan at)
            {
                frame = await _source.FrameAtAsync(shown.File, at, video.Width, video.Height);
            }

            inset = await InsetFrameAsync(shown, video.Width, video.Height);
        }
        catch (VideoException ex)
        {
            _view.ShowProblem($"The frame to draw over can't be read: {ex.Message}");

            return null;
        }

        // Another video opened meanwhile
        return opened == _opened && !IsBusy ? _view.AskDrawing(frame, inset, annotations) : null;
    }

    // A drawing selected, and nothing else; or none
    private void SelectDrawing(int? index)
    {
        _selectedDrawing = index;

        if (index is not null)
        {
            _selected = null;
            _selectedOverlay = null;
            _selectedSound = null;
        }
    }

    private IReadOnlyList<VideoDrawingModel> WithDrawing(int index, VideoDrawingModel drawing) =>
        [.. _drawings.Select((other, at) => at == index ? drawing : other)];

    private void OnSoundDragged(object? sender, VideoSoundDragModel drag)
    {
        if (_video is null || IsBusy || drag.Index < 0 || drag.Index >= _sounds.Count)
        {
            return;
        }

        _beforeDrag ??= Edit;
        _sounds = [.. _sounds.Select((other, at) => at == drag.Index ? VideoSounds.Fitted(drag.Sound, drag.Edge, Length) : other)];
        _selected = null;
        _selectedOverlay = null;
        _selectedSound = drag.Index;
        _selectedDrawing = null;
        EndDrag(drag.IsDone);
        ShowEdit();
        ShowAll();
    }

    private void OnVolumeRequested(object? sender, double volume)
    {
        if (_video is null || IsBusy || !VideoSounds.Volumes.Contains(volume))
        {
            return;
        }

        // The sound selected, else the video's own sound
        Commit(_selectedSound is int index
            ? Edit with { Sounds = [.. _sounds.Select((sound, at) => at == index ? sound with { Volume = volume } : sound)] }
            : Edit with { VideoVolume = volume });
    }

    // The part of the second track selected, when the playhead is on it; else the first track's at the playhead
    private bool SplitsSecondTrack =>
        _selectedOverlay is int overlay && VideoTracks.CanSplit(_overlays, overlay, _playhead);

    private bool CanSplit =>
        _video is not null && !IsBusy && (SplitsSecondTrack || VideoCuts.CanSplit(_segments, _playhead));

    private void OnSplitRequested(object? sender, EventArgs e)
    {
        if (!CanSplit)
        {
            return;
        }

        if (SplitsSecondTrack)
        {
            Commit(Edit with { Overlays = VideoTracks.Split(_overlays, _selectedOverlay!.Value, _playhead) });
        }
        else
        {
            _selected = null;
            _selectedOverlay = null;
            Commit(Edit with { Segments = VideoCuts.Split(_segments, _playhead) });
        }
    }

    private void OnDeleteRequested(object? sender, EventArgs e)
    {
        if (_video is null || IsBusy)
        {
            return;
        }

        // The drawing, the sound or the part of the second track selected, else the part selected, else the part at the
        // playhead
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

        if (_selectedOverlay is int overlay)
        {
            _selectedOverlay = null;
            Commit(Edit with { Overlays = VideoTracks.Delete(_overlays, overlay) });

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
        _markedLength = VideoTracks.LengthOf(kept, _overlays);

        if (_markers.End - _markers.Start < VideoCuts.MinLength)
        {
            _markers = new VideoMarkersModel(TimeSpan.Zero, _markedLength);
        }

        _view.ShowMarkers(_markers);

        _selected = null;
        _selectedOverlay = null;
        Commit(Edit with { Segments = kept });
        MoveTo(VideoCuts.StartOf(_segments, Math.Min(index, _segments.Count - 1)));
    }

    private void OnUndoRequested(object? sender, EventArgs e)
    {
        if (!IsBusy && _undo.TryPop(out VideoEditModel? before))
        {
            _redo.Push(Edit);
            Restore(before);
        }
    }

    private void OnRedoRequested(object? sender, EventArgs e)
    {
        if (!IsBusy && _redo.TryPop(out VideoEditModel? after))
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

        if (_video is null || IsBusy)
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

        // The video starts playing a moment after the voice starts recording: the first frame past the start says when
        if (_recording is { IsStarted: true, VideoStartedAfter: null } recording && position > recording.Start)
        {
            recording.VideoStartedAfter = _time.GetElapsedTime(recording.Started) - (position - recording.Start);
        }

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
        if (_video is null || IsBusy)
        {
            return;
        }

        StopPlaying();

        // What's shaded isn't cut yet: the user says which they meant
        if (_markers.IsShading(Length) && _view.Confirm("Cut the shaded parts before saving? No saves them too."))
        {
            CutShaded();
        }

        // How first, then where: the file's type follows the format chosen
        VideoEditModel edit = Edit;

        if (AskSaveOptions(edit) is not (VideoSaveOptionsModel options, bool isGif))
        {
            return;
        }

        string extension = isGif ? ".gif" : ".mp4";
        string suggested = $"{Path.GetFileNameWithoutExtension(_video.Path)} (edited){extension}";

        if (_view.AskExportPath(suggested, Path.GetDirectoryName(_video.Path) ?? string.Empty) is not string path)
        {
            return;
        }

        // The format chosen, whatever name was typed: the source saves a GIF for a path ending in .gif
        if (!path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
        {
            path += extension;
        }

        // The file open is read while the new one is written, and stays as it was
        if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(_video.Path), StringComparison.OrdinalIgnoreCase))
        {
            _view.ShowProblem($"Choose another name: {Name} is the video being edited, which stays as it was.");

            return;
        }

        using var export = new CancellationTokenSource();
        _export = export;
        _view.ShowExporting(0);
        ShowAll();

        try
        {
            await _source.ExportAsync(edit, path, new Reporter(_view), export.Token, options);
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

    // Asks how to save, MP4 or GIF, from what was chosen last, saying how large it would be as the choices change: at
    // once the most an MP4 can take, then what a sample measured. The choices made are kept for the next save, in any
    // window
    private (VideoSaveOptionsModel Options, bool IsGif)? AskSaveOptions(VideoEditModel edit)
    {
        VideoInfoModel video = _video!;
        TimeSpan length = Length;
        bool hasSound = edit.VideoVolume > 0 || edit.Sounds.Any(sound => sound.Volume > 0);
        VideoSaveChoicesModel saved = _settings?.Load()?.SaveChoices ?? VideoSaveChoicesModel.Default;

        // What each encoding measured, so going back to a choice says it at once
        var measured = new Dictionary<(VideoSaveOptionsModel, bool), double>();

        string Most(VideoSaveOptionsModel options) =>
            VideoSaveSizes.FormatSize(VideoSaveSizes.MostBytes(options, length, hasSound));

        string Describe(VideoSaveChoicesModel choices)
        {
            if (VideoSaveSizes.TooSmall(choices, length) is double least)
            {
                return string.Create(
                    CultureInfo.InvariantCulture,
                    $"Too small for {VideoCuts.FormatLength(length)}: it needs at least {least:0.0} MB.");
            }

            VideoSaveOptionsModel options = VideoSaveSizes.OptionsOf(video, choices, length);
            bool withAudio = hasSound && !choices.IsGif;

            return measured.TryGetValue((options, choices.IsGif), out double bytesPerSecond)
                ? choices.IsGif
                    ? $"About {VideoSaveSizes.FormatSize(VideoSaveSizes.Estimate(options, length, false, bytesPerSecond))}."
                    : $"About {VideoSaveSizes.FormatSize(VideoSaveSizes.Estimate(options, length, withAudio, bytesPerSecond))} (at most {Most(options)})."
                : choices.IsGif
                    ? "Measuring a sample..."
                    : $"At most {Most(options)}. Measuring a sample...";
        }

        async Task<string> Measure(VideoSaveChoicesModel choices, CancellationToken cancellationToken)
        {
            VideoSaveOptionsModel options = VideoSaveSizes.OptionsOf(video, choices, length);

            if (VideoSaveSizes.TooSmall(choices, length) is null && !measured.ContainsKey((options, choices.IsGif)))
            {
                try
                {
                    measured[(options, choices.IsGif)] =
                        await _source.SampleBytesPerSecondAsync(edit, options, choices.IsGif, cancellationToken);
                }
                catch (VideoException ex)
                {
                    return choices.IsGif
                        ? $"Its size couldn't be measured: {ex.Message}"
                        : $"At most {Most(options)}; a sample couldn't be measured: {ex.Message}";
                }
            }

            return Describe(choices);
        }

        VideoSaveDialogModel dialog = VideoSaveSizes.DialogOf(video, saved, length);

        if (_view.AskSaveOptions(dialog, Describe, Measure) is not VideoSaveChoicesModel chosen)
        {
            return null;
        }

        if (VideoSaveSizes.TooSmall(chosen, length) is double needed)
        {
            _view.ShowProblem(string.Create(
                CultureInfo.InvariantCulture,
                $"Not saved: it needs at least {needed:0.0} MB for {VideoCuts.FormatLength(length)}."));

            return null;
        }

        if (_settings is not null)
        {
            VideoEditorSettingsModel settings = _settings.Load() ?? new VideoEditorSettingsModel(string.Empty, string.Empty);
            _settings.Save(settings with { SaveChoices = chosen });
        }

        return (VideoSaveSizes.OptionsOf(video, chosen, length), chosen.IsGif);
    }

    // Looks through the parts of the video opened for waits, with the save's progress and Cancel, shows them on the
    // timeline, and asks what to do with them: one step to undo
    private async void OnFindWaitsRequested(object? sender, EventArgs e)
    {
        if (_video is null || IsBusy)
        {
            return;
        }

        StopPlaying();
        IReadOnlyList<VideoSegmentModel> segments = _segments;
        IReadOnlyList<(int Segment, TimeSpan Time)> samples = VideoWaits.SampleTimes(segments);

        if (samples.Count == 0)
        {
            _view.ShowNotice("No part of the video opened plays at its own speed: there's nothing to look through.");

            return;
        }

        IReadOnlyList<byte[]> pictures;
        using var search = new CancellationTokenSource();
        _export = search;
        _isFindingWaits = true;
        _view.ShowExporting(0);
        ShowAll();

        try
        {
            pictures = await _source.GreysAtAsync(
                [.. samples.Select(sample => sample.Time)],
                VideoWaits.SampleWidth,
                VideoWaits.SampleHeight,
                new Reporter(_view),
                search.Token);
        }
        catch (OperationCanceledException)
        {
            _view.ShowNotice("Stopped looking for waits");

            return;
        }
        catch (VideoException ex)
        {
            _view.ShowProblem($"The video couldn't be looked through: {ex.Message}");

            return;
        }
        finally
        {
            _export = null;
            _isFindingWaits = false;
            _view.ShowExporting(null);
            ShowAll();
        }

        IReadOnlyList<VideoWaitModel> waits = VideoWaits.Find(samples, pictures);

        if (VideoWaits.Chosen(waits, VideoWaitOptionsModel.Default with { MinLength = VideoWaits.Step }).Count == 0)
        {
            _view.ShowNotice("No waits: the picture changes all the time");

            return;
        }

        _view.ShowWaits([.. waits.Select(wait => VideoWaits.OutputOf(segments, wait))]);
        VideoWaitOptionsModel? options = _view.AskWaits(_waitOptions, choice => VideoWaits.Describe(segments, waits, choice));
        _view.ShowWaits([]);

        if (options is null)
        {
            return;
        }

        _waitOptions = options;
        int count = VideoWaits.Chosen(waits, options).Count;
        IReadOnlyList<VideoSegmentModel> changed = VideoWaits.Applied(segments, waits, options);

        if (ReferenceEquals(changed, segments))
        {
            _view.ShowNotice("Nothing changed: no wait is that long");

            return;
        }

        _selected = null;
        _selectedOverlay = null;
        Commit(Edit with { Segments = changed });
        _view.ShowNotice(options.Cut
            ? $"Cut {count} {(count == 1 ? "wait" : "waits")}"
            : $"Sped up {count} {(count == 1 ? "wait" : "waits")} to {VideoCuts.FormatSpeed(options.Speed)}");
    }

    private void OnCloseRequested(object? sender, CancelEventArgs e)
    {
        // Looking for waits changes nothing: it stops, and closing goes on as without it
        if (_isFindingWaits)
        {
            _export?.Cancel();
        }
        else if (_recording is not null && !_view.Confirm("Your voice is being recorded. Stop, and close without it?"))
        {
            // A yes goes on closing, and Dispose drops it
            e.Cancel = true;

            return;
        }
        else if (IsExporting)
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
        _selectedOverlay = null;
        _selectedSound = null;
        _selectedDrawing = null;
        AfterChange();
    }

    private void Apply(VideoEditModel edit)
    {
        _segments = edit.Segments;
        _overlays = edit.Overlays;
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

    private void ShowEdit()
    {
        // Markers on a video that's now longer or shorter go back to its ends
        if (_markedLength != Length)
        {
            ResetMarkers();
        }

        _view.ShowSegments(_segments, _selected);
        _view.ShowOverlays(_overlays, _selectedOverlay);
        _view.ShowGaps(_video is null ? [] : VideoCuts.Gaps(_segments, _video.Duration));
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

        // A voice being recorded goes with what played: moving the playhead ends it
        if (_recording is not null)
        {
            StopPlaying();
        }

        // Playing goes on from the playhead, between the markers; put outside them, it stops there
        if (IsPlaying && (_playhead < _markers.Start || _playhead >= _markers.End))
        {
            StopPlaying();
        }

        _playback?.Seek(_playhead);
        ShowAll();
    }

    // Stops playing; a voice being recorded with it ends, and is added
    private void StopPlaying()
    {
        if (_playback is IVideoPlayback playback)
        {
            _playback = null;
            playback.Dispose();
            _view.ShowPlaying(false);
        }

        if (_recording is { IsStarted: true, IsStopping: false } recording)
        {
            recording.IsStopping = true;
            _ = FinishRecordingAsync(recording);
        }
    }

    private void ShowAll()
    {
        _view.ShowTitle(_video is null ? Title : $"{Name}{(IsChanged ? " *" : string.Empty)} - {Title}");
        _view.ShowPlayhead(_playhead);
        _view.ShowCommands(new VideoCommandsModel(
            CanPlay: _video is not null && !IsExporting,
            CanSplit: CanSplit,
            CanDelete: _video is not null && !IsBusy
                && (_selectedSound is not null || _selectedDrawing is not null || _selectedOverlay is not null
                    || _segments.Count > 1),
            CanUndo: !IsBusy && _undo.Count > 0,
            CanRedo: !IsBusy && _redo.Count > 0,
            CanExport: _video is not null && !IsBusy,
            Speed: IsBusy ? null
                : _selectedOverlay is int overlay ? _overlays[overlay].Part.Speed
                : SpeedTarget() is int index && !_segments[index].IsBlank ? _segments[index].Speed
                : null,
            CanAddSound: _video is not null && !IsBusy,
            Volume: _video is null || IsBusy ? null
                : _selectedSound is int sound ? _sounds[sound].Volume
                : _videoVolume,
            IsSoundVolume: _selectedSound is not null,
            CanAddDrawing: _video is not null && !IsBusy,
            CanAddVideo: _video is not null && !IsBusy,
            CanFindWaits: _video is not null && !IsBusy,
            CanRecord: _recorder is not null && _video is not null && (!IsBusy || _recording is { IsStarted: true }),
            IsRecording: _recording is not null));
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

        if (segment.IsBlank)
        {
            return $"This blank plays {VideoCuts.FormatLength(segment.Duration)} of black (Delete closes it)";
        }

        // What is left out between it and a part beside it of the same file; at the ends, of the video opened
        VideoSegmentModel? previous = index > 0 ? _segments[index - 1] : null;
        VideoSegmentModel? next = index < _segments.Count - 1 ? _segments[index + 1] : null;
        TimeSpan before = previous is null ? (segment.File is null ? segment.Start : TimeSpan.Zero)
            : previous.IsSameFileAs(segment) ? segment.Start - previous.End
            : TimeSpan.Zero;
        TimeSpan after = next is null ? (segment.File is null ? FileLengthOf(segment) - segment.End : TimeSpan.Zero)
            : next.IsSameFileAs(segment) ? next.Start - segment.End
            : TimeSpan.Zero;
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
            + $" to {VideoCuts.FormatPrecise(segment.End)} of {FileNameOf(segment)}"
            + (left.Count > 0 ? ", " + string.Join(" and ", left) : "");
    }

    private static string FileNameOf(VideoSegmentModel part) =>
        part.File is string file ? Path.GetFileName(file) : "the file";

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
            status += $"   {PartInFile(kept)}{FadesOf(_segments[kept])}";
        }

        if (_selectedOverlay is int overlay && overlay < _overlays.Count)
        {
            VideoOverlayModel shown = _overlays[overlay];
            status += $"   On the second track from {VideoCuts.Format(shown.At)} to {VideoCuts.Format(shown.End)}:"
                + $" {VideoCuts.FormatPrecise(shown.Part.Start)} to {VideoCuts.FormatPrecise(shown.Part.End)} of"
                + $" {FileNameOf(shown.Part)}{(shown.Part.Speed != 1 ? $" at {VideoCuts.FormatSpeed(shown.Part.Speed)}" : string.Empty)}"
                + LookOf(shown) + FadesOf(shown.Part);
        }

        if (_selectedOverlay is null && SpeedTarget() is int part && _segments[part].Speed != 1)
        {
            status += $"   This part plays at {VideoCuts.FormatSpeed(_segments[part].Speed)}";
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

    // The file and the time in it of the frame shown at this time of the result: the second track's part playing then,
    // else the first's; no time for a blank, which is black. With the part of the second track shown small over it
    private Shown ShownAt(TimeSpan output)
    {
        Shown shown = VideoTracks.ShownAt(_segments, _overlays, output) is (VideoSegmentModel part, TimeSpan source)
            ? new Shown(part.File, source)
            : new Shown(null, null);

        // As dark as the fades make it; at the very end, as its last frame is
        TimeSpan length = Length;
        TimeSpan faded = output < length ? output : length - TimeSpan.FromTicks(1);
        shown = shown with { Darkness = VideoFades.DarknessAt(VideoFades.Of(_segments, _overlays), faded) };

        return VideoTracks.InsetAt(_overlays, output, length) is (VideoOverlayModel overlay, TimeSpan time)
            ? shown with { Inset = (overlay, time) }
            : shown;
    }

    // The picture of the part shown small, and where it goes in a frame this large; null when there's none
    private async Task<VideoInsetFrameModel?> InsetFrameAsync(Shown shown, int width, int height)
    {
        if (shown.Inset is not (VideoOverlayModel overlay, TimeSpan time) || overlay.Inset is not VideoInsetModel inset)
        {
            return null;
        }

        VideoInfoModel? part = overlay.Part.File is string file ? _added.GetValueOrDefault(file) : _video;
        (double x, double y, double boxWidth, double boxHeight) =
            VideoInsets.BoxOf(inset, width, height, part?.Width ?? width, part?.Height ?? height);
        byte[] image = await _source.FrameAtAsync(
            overlay.Part.File,
            time,
            Math.Max(1, (int)Math.Ceiling(boxWidth)),
            Math.Max(1, (int)Math.Ceiling(boxHeight)));

        return new VideoInsetFrameModel(image, x / width, y / height, boxWidth / width, boxHeight / height);
    }

    private async void ShowFrame()
    {
        if (_video is null)
        {
            _view.ShowFrame(null, null, 0);

            return;
        }

        _frameWanted = ShownAt(_playhead);

        if (_isReadingFrame)
        {
            return;
        }

        _isReadingFrame = true;

        try
        {
            while (_frameWanted is Shown wanted)
            {
                _frameWanted = null;
                int opened = _opened;
                (int width, int height) = FrameSize(_video);
                byte[]? image = null;
                VideoInsetFrameModel? inset;

                try
                {
                    if (wanted.Time is TimeSpan time)
                    {
                        image = await _source.FrameAtAsync(wanted.File, time, width, height);
                    }

                    inset = await InsetFrameAsync(wanted, width, height);
                }
                catch (VideoException)
                {
                    continue;
                }

                if (opened == _opened)
                {
                    _view.ShowFrame(image, inset, wanted.Darkness);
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

    // A frame of a file at a time; no time for nothing shown (black); and the part of the second track shown small
    // over it, with its time in its file
    private sealed record Shown(string? File, TimeSpan? Time)
    {
        public (VideoOverlayModel Overlay, TimeSpan Time)? Inset { get; init; }

        /// <summary>How dark the fades make it, 0 to 1.</summary>
        public double Darkness { get; init; }
    }

    // Straight to the view: the source reports on the thread that started the save
    private sealed class Reporter(IVideoEditorView view) : IProgress<double>
    {
        public void Report(double value) => view.ShowExporting(Math.Clamp(value, 0, 100));
    }

    // A voice recorded from Start, the playhead when it was asked for, into Path
    private sealed class VoiceRecording(string path, TimeSpan start)
    {
        public string Path { get; } = path;

        public TimeSpan Start { get; } = start;

        // The microphone records, and the video plays, since Started (a TimeProvider timestamp)
        public bool IsStarted { get; set; }

        public long Started { get; set; }

        // How long after the recording started the video started playing; null until a frame past Start plays
        public TimeSpan? VideoStartedAfter { get; set; }

        public bool IsStopping { get; set; }
    }
}
