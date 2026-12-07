namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>What is made of the video: the parts kept, one after the other, and the texts over them.</summary>
public sealed record VideoEditModel(IReadOnlyList<VideoSegmentModel> Segments, IReadOnlyList<VideoTextModel> Texts)
{
    /// <summary>True when both have the same parts and texts, in the same order.</summary>
    public bool IsSameAs(VideoEditModel other) =>
        Segments.SequenceEqual(other.Segments) && Texts.SequenceEqual(other.Texts);
}
