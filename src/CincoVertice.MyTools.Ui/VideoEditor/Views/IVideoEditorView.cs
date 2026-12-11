using System.ComponentModel;
using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Views;

/// <summary>
///     The video editor: the frame at the playhead, a timeline of the parts kept, and the commands to cut them. Passive:
///     <see cref="Presenters.VideoEditorPresenter"/> decides what it shows. Times on the timeline are times of the
///     result, the parts one after the other.
/// </summary>
public interface IVideoEditorView
{
    /// <summary>Raised for Open: the presenter asks which file.</summary>
    event EventHandler? OpenRequested;

    /// <summary>Raised with a file dropped on the window.</summary>
    event EventHandler<string>? FileDropped;

    /// <summary>Raised with the time the user moved the playhead to, by clicking or dragging on the timeline.</summary>
    event EventHandler<TimeSpan>? PlayheadMoved;

    event EventHandler<VideoStep>? StepRequested;

    /// <summary>Raised with the part clicked, or null for a click outside every part.</summary>
    event EventHandler<int?>? SegmentSelected;

    /// <summary>Raised with the part of the second track clicked, or null for a click there outside every part.</summary>
    event EventHandler<int?>? OverlaySelected;

    /// <summary>Raised when a part is dragged to a track and let go, on either track.</summary>
    event EventHandler<VideoPartMoveModel>? PartMoved;

    /// <summary>Raised when a part of the second track is to be heard otherwise, or shown small or over the whole picture.</summary>
    event EventHandler<VideoOverlayLookModel>? OverlayLookChanged;

    /// <summary>Raised from a part's menu: its fade in or out, as long as given (zero for none).</summary>
    event EventHandler<VideoFadeRequestModel>? FadeRequested;

    /// <summary>Raised for Add video: the presenter asks for a file and puts it on the second track at the playhead.</summary>
    event EventHandler? AddVideoRequested;

    /// <summary>
    ///     Raised for Find waits: the presenter looks through the video for stretches where the picture doesn't change,
    ///     with the save's progress and Cancel, then asks what to do with them.
    /// </summary>
    event EventHandler? FindWaitsRequested;

    /// <summary>Raised while an edge of a part is dragged, and once more when it's let go.</summary>
    event EventHandler<VideoTrimModel>? TrimRequested;

    /// <summary>Raised while the start or end marker is dragged, and once more when it's let go.</summary>
    event EventHandler<VideoMarkerDragModel>? MarkerMoved;

    /// <summary>Raised with true for the start marker, false for the end one: the part there is split at it.</summary>
    event EventHandler<bool>? SplitAtMarkerRequested;

    /// <summary>Raised with a time entered in the time bar: the start marker, the playhead or the end marker go there.</summary>
    event EventHandler<VideoTimeEntryModel>? TimeEntered;

    /// <summary>Raised while a section is dragged across the pictures: the markers go to its ends.</summary>
    event EventHandler<VideoSectionDragModel>? SectionDragged;

    /// <summary>Raised to split at both markers, so what's between them is a part of its own.</summary>
    event EventHandler? SplitSectionRequested;

    /// <summary>Raised to cut what the markers shade: only what's between them is kept.</summary>
    event EventHandler? CutShadedRequested;

    /// <summary>Raised to put the markers back at the start and the end.</summary>
    event EventHandler? MarkersReset;

    /// <summary>
    ///     Raised for Draw: the presenter asks what to draw over the frame at the playhead (texts too, with its Text
    ///     tool), and puts it there.
    /// </summary>
    event EventHandler? AddDrawingRequested;

    /// <summary>Raised with the drawing clicked, on the timeline or over the picture; null for none.</summary>
    event EventHandler<int?>? DrawingSelected;

    /// <summary>Raised with the drawing double-clicked, to change what is drawn.</summary>
    event EventHandler<int>? DrawingEditRequested;

    /// <summary>Raised while a drawing is dragged, on the timeline or the picture, and once more when it's let go.</summary>
    event EventHandler<VideoDrawingDragModel>? DrawingDragged;

    /// <summary>Raised for Add sound: the presenter asks which file, and puts it at the playhead.</summary>
    event EventHandler? AddSoundRequested;

    /// <summary>
    ///     Raised for Record voice: the microphone records while the video plays without sound from the playhead, until it
    ///     is raised again or playing stops; then the voice is a sound where it was heard.
    /// </summary>
    event EventHandler? RecordVoiceToggled;

    /// <summary>Raised with the sound clicked on the timeline; null for none.</summary>
    event EventHandler<int?>? SoundSelected;

    /// <summary>Raised while a sound is dragged, and once more when it's let go.</summary>
    event EventHandler<VideoSoundDragModel>? SoundDragged;

    /// <summary>
    ///     Raised with a volume of <see cref="Services.VideoSounds.Volumes"/>, for the sound selected, or else the video's
    ///     own sound.
    /// </summary>
    event EventHandler<double>? VolumeRequested;

    /// <summary>
    ///     Raised with a speed of <see cref="Services.VideoCuts.Speeds"/>, for the part selected, or else the part at the
    ///     playhead.
    /// </summary>
    event EventHandler<double>? SpeedRequested;

    event EventHandler? SplitRequested;

    event EventHandler? DeleteRequested;

    event EventHandler? UndoRequested;

    event EventHandler? RedoRequested;

    event EventHandler? PlayToggled;

    /// <summary>Raised often while playing (<see cref="ShowPlaying"/>), for the presenter to move the playhead.</summary>
    event EventHandler? PlaybackTicked;

    event EventHandler? ExportRequested;

    event EventHandler? ExportCancelled;

    /// <summary>Raised when the user closes the window; cancel it to keep the window open.</summary>
    event EventHandler<CancelEventArgs>? CloseRequested;

    void ShowTitle(string title);

    /// <summary>The video open, or null for none: the window then says how to open one.</summary>
    void ShowVideo(VideoInfoModel? video);

    /// <summary>The parts of the first track, in the order they play (blanks too), and the one selected.</summary>
    void ShowSegments(IReadOnlyList<VideoSegmentModel> segments, int? selected);

    /// <summary>The parts of the second track, each at its time, and the one selected, if any.</summary>
    void ShowOverlays(IReadOnlyList<VideoOverlayModel> overlays, int? selected);

    /// <summary>The waits found, in times of the result, marked on the timeline while they're asked about; none to clear.</summary>
    void ShowWaits(IReadOnlyList<(TimeSpan Start, TimeSpan End)> waits);

    /// <summary>
    ///     Asks what to do with the waits found: speed them up or cut them, how much of each end to keep, and the
    ///     shortest to change.
    /// </summary>
    /// <param name="options">The choices to start from.</param>
    /// <param name="describe">What a choice would do, in a line, to show as it changes.</param>
    /// <returns>The choices made; null when cancelled.</returns>
    VideoWaitOptionsModel? AskWaits(VideoWaitOptionsModel options, Func<VideoWaitOptionsModel, string> describe);

    /// <summary>What of the file the parts leave out, where (<see cref="Services.VideoCuts.Gaps"/>), shown on the timeline.</summary>
    void ShowGaps(IReadOnlyList<VideoGapModel> gaps);

    /// <summary>
    ///     The drawings over the video, and the one selected, if any: on the timeline, and over the picture those
    ///     showing at the playhead (<see cref="Services.VideoDrawings.VisibleAt"/>).
    /// </summary>
    void ShowDrawings(IReadOnlyList<VideoDrawingModel> drawings, int? selected);

    /// <summary>The sounds played with the video, on the timeline, and the one selected, if any.</summary>
    void ShowSounds(IReadOnlyList<VideoSoundModel> sounds, int? selected);

    /// <summary>Where a voice being recorded started, drawn from there to the playhead on the sound row; null for none.</summary>
    void ShowRecording(TimeSpan? start);

    void ShowPlayhead(TimeSpan time);

    /// <summary>
    ///     When the drawing or sound selected starts and ends, for the time bar to change; null when none is
    ///     selected.
    /// </summary>
    void ShowSelectedTimes(VideoItemTimesModel? times);

    /// <summary>The start and end markers: the timeline shades what's outside them.</summary>
    void ShowMarkers(VideoMarkersModel markers);

    /// <summary>
    ///     The frame at the playhead, as image file bytes, shown in the video's proportions with black bars when it has
    ///     others; null for none (black). With the part of the second track shown small over it, if one.
    /// </summary>
    /// <param name="darkness">How dark the fades make it there, 0 as it is to 1 black.</param>
    void ShowFrame(byte[]? image, VideoInsetFrameModel? inset, double darkness);

    /// <summary>A frame while playing, in place of the one shown.</summary>
    void ShowPlaybackFrame(VideoFrameModel frame);

    /// <summary>
    ///     How loud a file's sound is along it, drawn on the parts of the video it's from (null for the video opened, else
    ///     a video added) and on the sounds of that path.
    /// </summary>
    void ShowWaveform(string? file, VideoWaveformModel waveform);

    /// <summary>Small pictures of the file's frames, by their time in the file, which the timeline's parts show.</summary>
    void ShowThumbnails(IReadOnlyList<VideoThumbnailModel> thumbnails);

    void ShowCommands(VideoCommandsModel commands);

    /// <summary>Playing or not: while playing, <see cref="PlaybackTicked"/> is raised often.</summary>
    void ShowPlaying(bool isPlaying);

    void ShowStatus(string status);

    /// <summary>How far a save got, 0 to 100, with a way to cancel it; null once it's over.</summary>
    void ShowExporting(double? percent);

    /// <summary>Says something done, such as a file saved, for a moment.</summary>
    void ShowNotice(string message);

    void ShowProblem(string message);

    /// <returns>True when the user says yes to this question.</returns>
    bool Confirm(string question);

    /// <summary>Lets the user draw over a frame with the snip editor's tools.</summary>
    /// <param name="frame">
    ///     The frame drawn over, at the video's size, as image file bytes; null over a blank, which is drawn over black.
    /// </param>
    /// <param name="inset">The part of the second track shown small over the frame, if one.</param>
    /// <param name="annotations">What is drawn already, in the video's pixels; empty for a new drawing.</param>
    /// <returns>What is drawn when the user is done; empty when they took it all away.</returns>
    IReadOnlyList<Snipping.Models.AnnotationModel> AskDrawing(
        byte[]? frame,
        VideoInsetFrameModel? inset,
        IReadOnlyList<Snipping.Models.AnnotationModel> annotations);

    /// <returns>The video to open, or to add; null when the user cancels.</returns>
    string? AskOpenPath(string folder);

    /// <returns>The sound file to add; null when the user cancels.</returns>
    string? AskSoundPath(string folder);

    /// <param name="suggestedFileName">The name offered first; its extension, .mp4 or .gif, is the only type offered.</param>
    /// <param name="folder">Where the dialog starts.</param>
    /// <returns>Where to save; null when the user cancels.</returns>
    string? AskExportPath(string suggestedFileName, string folder);

    /// <summary>
    ///     Asks how to save, before where: MP4 or GIF, the size and frame rate, and for an MP4 its quality or a size to fit
    ///     in, with how large the result would be as the choices change.
    /// </summary>
    /// <param name="dialog">What is offered, and the choices to start from.</param>
    /// <param name="describe">The size at once, from the choices alone: a line to show while it's measured.</param>
    /// <param name="measure">
    ///     The size measured on a sample of the video, a line; cancelled when the choices change again or the dialog closes.
    /// </param>
    /// <returns>The choices made; null when cancelled.</returns>
    VideoSaveChoicesModel? AskSaveOptions(
        VideoSaveDialogModel dialog,
        Func<VideoSaveChoicesModel, string> describe,
        Func<VideoSaveChoicesModel, CancellationToken, Task<string>> measure);
}
