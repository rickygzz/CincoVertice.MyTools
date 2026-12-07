namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A sound dragged on the timeline: which, as the drag makes it, what is dragged, and whether it's let go.</summary>
public sealed record VideoSoundDragModel(int Index, VideoSoundModel Sound, VideoTextEdge Edge, bool IsDone);
