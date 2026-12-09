namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A marker dragged on the timeline.</summary>
/// <param name="IsStart">True for the start marker, false for the end one.</param>
/// <param name="Time">Where it is now, in times of the result.</param>
/// <param name="IsDone">True when the mouse is let go.</param>
public sealed record VideoMarkerDragModel(bool IsStart, TimeSpan Time, bool IsDone);
