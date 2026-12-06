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

    void ShowPlayhead(TimeSpan time);

    /// <summary>The frame at the playhead, as image file bytes; null for none.</summary>
    void ShowFrame(byte[]? image);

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

    /// <returns>The video to open; null when the user cancels.</returns>
    string? AskOpenPath(string folder);

    /// <param name="suggestedFileName">The name offered first; its extension picks MP4 or GIF.</param>
    /// <param name="folder">Where the dialog starts.</param>
    /// <returns>Where to save; null when the user cancels.</returns>
    string? AskExportPath(string suggestedFileName, string folder);
}
