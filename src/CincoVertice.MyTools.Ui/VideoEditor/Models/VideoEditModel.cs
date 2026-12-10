namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     What is made of the video: the parts of the first track, one after the other (blank where a part went to the
///     second track), the parts of the second track over them, the drawings over both (texts among them), the sounds
///     played with them, and how loud the video's own sound is.
/// </summary>
public sealed record VideoEditModel(IReadOnlyList<VideoSegmentModel> Segments)
{
    /// <summary>The parts of the second track, each at its time: where one plays, it's what is seen and heard.</summary>
    public IReadOnlyList<VideoOverlayModel> Overlays { get; init; } = [];

    public IReadOnlyList<VideoSoundModel> Sounds { get; init; } = [];

    /// <summary>What is drawn over the video with the snip editor's tools, each shown for a time.</summary>
    public IReadOnlyList<VideoDrawingModel> Drawings { get; init; } = [];

    /// <summary>The video's own sound: 1 as it is, 0 silent.</summary>
    public double VideoVolume { get; init; } = 1;

    /// <summary>True when both have the same parts on both tracks, sounds and drawings, in the same order, and the same volume.</summary>
    public bool IsSameAs(VideoEditModel other) =>
        Segments.SequenceEqual(other.Segments)
        && Overlays.SequenceEqual(other.Overlays)
        && Sounds.SequenceEqual(other.Sounds)
        && Drawings.SequenceEqual(other.Drawings)
        && VideoVolume == other.VideoVolume;
}
