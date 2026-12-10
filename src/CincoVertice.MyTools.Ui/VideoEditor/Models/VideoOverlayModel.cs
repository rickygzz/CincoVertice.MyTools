namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     A part on the second track: <paramref name="Part"/> played from <paramref name="At"/>, a time of the result. While
///     it plays, its picture and sound are what the result has, over the first track's.
/// </summary>
public sealed record VideoOverlayModel(VideoSegmentModel Part, TimeSpan At)
{
    /// <summary>When it stops playing, in times of the result.</summary>
    public TimeSpan End => At + Part.Duration;

    /// <summary>True when it plays at this time of the result.</summary>
    public bool Covers(TimeSpan time) => time >= At && time < End;
}
