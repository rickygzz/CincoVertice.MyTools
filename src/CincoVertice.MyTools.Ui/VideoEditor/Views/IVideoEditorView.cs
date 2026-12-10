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

    /// <summary>Raised for Add text: the presenter asks what it says, and puts it at the playhead.</summary>
    event EventHandler? AddTextRequested;

    /// <summary>Raised with the text clicked, on the timeline or over the picture; null for none.</summary>
    event EventHandler<int?>? TextSelected;

    /// <summary>Raised with the text double-clicked, to change what it says and how it looks.</summary>
    event EventHandler<int>? TextEditRequested;

    /// <summary>Raised while a text is dragged, and once more when it's let go.</summary>
    event EventHandler<VideoTextDragModel>? TextDragged;

    /// <summary>Raised for Draw: the presenter asks what to draw over the frame at the playhead, and puts it there.</summary>
    event EventHandler? AddDrawingRequested;

    /// <summary>Raised with the drawing clicked, on the timeline or over the picture; null for none.</summary>
    event EventHandler<int?>? DrawingSelected;

    /// <summary>Raised with the drawing double-clicked, to change what is drawn.</summary>
    event EventHandler<int>? DrawingEditRequested;

    /// <summary>Raised while a drawing is dragged, on the timeline or the picture, and once more when it's let go.</summary>
    event EventHandler<VideoDrawingDragModel>? DrawingDragged;

    /// <summary>Raised for Add sound: the presenter asks which file, and puts it at the playhead.</summary>
    event EventHandler? AddSoundRequested;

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

    /// <summary>The parts kept, in the order they play, and the one selected, if any.</summary>
    void ShowSegments(IReadOnlyList<VideoSegmentModel> segments, int? selected);

    /// <summary>What of the file the parts leave out, where (<see cref="Services.VideoCuts.Gaps"/>), shown on the timeline.</summary>
    void ShowGaps(IReadOnlyList<VideoGapModel> gaps);

    /// <summary>
    ///     The texts over the video, and the one selected, if any: on the timeline, and over the picture those showing
    ///     at the playhead (<see cref="Services.VideoTexts.VisibleAt"/>).
    /// </summary>
    void ShowTexts(IReadOnlyList<VideoTextModel> texts, int? selected);

    /// <summary>
    ///     The drawings over the video, and the one selected, if any: on the timeline, and over the picture those
    ///     showing at the playhead (<see cref="Services.VideoDrawings.VisibleAt"/>).
    /// </summary>
    void ShowDrawings(IReadOnlyList<VideoDrawingModel> drawings, int? selected);

    /// <summary>The sounds played with the video, on the timeline, and the one selected, if any.</summary>
    void ShowSounds(IReadOnlyList<VideoSoundModel> sounds, int? selected);

    void ShowPlayhead(TimeSpan time);

    /// <summary>
    ///     When the drawing, text or sound selected starts and ends, for the time bar to change; null when none is
    ///     selected.
    /// </summary>
    void ShowSelectedTimes(VideoItemTimesModel? times);

    /// <summary>The start and end markers: the timeline shades what's outside them.</summary>
    void ShowMarkers(VideoMarkersModel markers);

    /// <summary>The frame at the playhead, as image file bytes; null for none.</summary>
    void ShowFrame(byte[]? image);

    /// <summary>A frame while playing, in place of the one shown.</summary>
    void ShowPlaybackFrame(VideoFrameModel frame);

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

    /// <summary>Asks what a text says and how it looks.</summary>
    /// <param name="text">The text as it is; empty for a new one.</param>
    /// <param name="isNew">True for a text being added.</param>
    /// <returns>The text as the user left it; null when they cancel.</returns>
    VideoTextModel? AskText(VideoTextModel text, bool isNew);

    /// <summary>Lets the user draw over a frame with the snip editor's tools.</summary>
    /// <param name="frame">The frame drawn over, at the video's size, as image file bytes.</param>
    /// <param name="annotations">What is drawn already, in the video's pixels; empty for a new drawing.</param>
    /// <returns>What is drawn when the user is done; empty when they took it all away.</returns>
    IReadOnlyList<Snipping.Models.AnnotationModel> AskDrawing(
        byte[] frame,
        IReadOnlyList<Snipping.Models.AnnotationModel> annotations);

    /// <returns>The video to open; null when the user cancels.</returns>
    string? AskOpenPath(string folder);

    /// <returns>The sound file to add; null when the user cancels.</returns>
    string? AskSoundPath(string folder);

    /// <param name="suggestedFileName">The name offered first; its extension picks MP4 or GIF.</param>
    /// <param name="folder">Where the dialog starts.</param>
    /// <returns>Where to save; null when the user cancels.</returns>
    string? AskExportPath(string suggestedFileName, string folder);
}
