namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     A part on the second track: <paramref name="Part"/> played from <paramref name="At"/>, a time of the result. While
///     it plays, its picture and sound are what the result has, over the first track's, unless it's shown small
///     (<see cref="Inset"/>) or keeps the first track's sound (<see cref="Sound"/>).
/// </summary>
public sealed record VideoOverlayModel(VideoSegmentModel Part, TimeSpan At)
{
    /// <summary>What is heard while it plays.</summary>
    public VideoOverlaySound Sound { get; init; } = VideoOverlaySound.Own;

    /// <summary>Where it's shown small over the first track, which plays on under it; null for the whole picture.</summary>
    public VideoInsetModel? Inset { get; init; }

    /// <summary>
    ///     True when the first track plays on under it, seen around it or heard with it: it's then played over it
    ///     (an overlay of Windows' composition) rather than in its place (<see cref="Services.VideoTracks.Flattened"/>).
    /// </summary>
    public bool IsLayered => Inset is not null || Sound != VideoOverlaySound.Own;

    /// <summary>True when the first track plays on under it without its sound.</summary>
    public bool MutesFirstTrack => IsLayered && Sound == VideoOverlaySound.Own;

    /// <summary>When it stops playing, in times of the result.</summary>
    public TimeSpan End => At + Part.Duration;

    /// <summary>True when it plays at this time of the result.</summary>
    public bool Covers(TimeSpan time) => time >= At && time < End;
}
