namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     A drawing dragged, on the timeline (its times) or on the picture (what is drawn, moved): which, as the drag makes
///     it, what is dragged, and whether it's let go.
/// </summary>
public sealed record VideoDrawingDragModel(int Index, VideoDrawingModel Drawing, VideoTextEdge Edge, bool IsDone);
