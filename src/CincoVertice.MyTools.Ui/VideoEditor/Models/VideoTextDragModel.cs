namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A text dragged, on the timeline or over the picture.</summary>
/// <param name="Index">The text, in the order of the list shown.</param>
/// <param name="Text">The text as the drag would have it; the presenter keeps it inside the video.</param>
/// <param name="Edge">Which end of its time is dragged; None when it's moved as a whole.</param>
/// <param name="IsDone">True when the mouse is let go: the drag is then one step to undo.</param>
public sealed record VideoTextDragModel(int Index, VideoTextModel Text, VideoTextEdge Edge, bool IsDone);
