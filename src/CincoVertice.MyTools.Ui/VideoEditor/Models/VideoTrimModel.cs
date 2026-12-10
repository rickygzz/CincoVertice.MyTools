namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>An edge of a part dragged on the timeline.</summary>
/// <param name="Index">The part, in the order they play on its track.</param>
/// <param name="IsStart">True for its start, false for its end.</param>
/// <param name="SourceTime">Where in the file the edge is now.</param>
/// <param name="IsDone">True when the mouse is let go: the drag is then one step to undo.</param>
public sealed record VideoTrimModel(int Index, bool IsStart, TimeSpan SourceTime, bool IsDone)
{
    /// <summary>True for a part of the second track, whose index is in that track's list.</summary>
    public bool OnSecondTrack { get; init; }
}
