namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     What is made of the video: the parts kept, one after the other, the texts and drawings over them, the sounds
///     played with them, and how loud the video's own sound is.
/// </summary>
public sealed record VideoEditModel(IReadOnlyList<VideoSegmentModel> Segments, IReadOnlyList<VideoTextModel> Texts)
{
    public IReadOnlyList<VideoSoundModel> Sounds { get; init; } = [];

    /// <summary>What is drawn over the video with the snip editor's tools, each shown for a time.</summary>
    public IReadOnlyList<VideoDrawingModel> Drawings { get; init; } = [];

    /// <summary>The video's own sound: 1 as it is, 0 silent.</summary>
    public double VideoVolume { get; init; } = 1;

    /// <summary>True when both have the same parts, texts, sounds and drawings, in the same order, and the same volume.</summary>
    public bool IsSameAs(VideoEditModel other) =>
        Segments.SequenceEqual(other.Segments)
        && Texts.SequenceEqual(other.Texts)
        && Sounds.SequenceEqual(other.Sounds)
        && Drawings.SequenceEqual(other.Drawings)
        && VideoVolume == other.VideoVolume;
}
