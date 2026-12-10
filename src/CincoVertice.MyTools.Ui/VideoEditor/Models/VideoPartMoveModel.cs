namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A part dragged to a track, let go there.</summary>
/// <param name="FromSecondTrack">True when it was on the second track, false for the first.</param>
/// <param name="Index">The part, in its track's list.</param>
/// <param name="ToSecondTrack">True when it was let go on the second track.</param>
/// <param name="At">Where it was let go, in times of the result: where its start goes.</param>
public sealed record VideoPartMoveModel(bool FromSecondTrack, int Index, bool ToSecondTrack, TimeSpan At);
