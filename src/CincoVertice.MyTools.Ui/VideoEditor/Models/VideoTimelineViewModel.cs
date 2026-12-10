namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     What the timeline shows: <paramref name="Zoom"/> times as wide as the whole video (1 shows all of it), from
///     <paramref name="Start"/>, a time of the result.
/// </summary>
public sealed record VideoTimelineViewModel(double Zoom, TimeSpan Start)
{
    /// <summary>The whole video.</summary>
    public static VideoTimelineViewModel Whole { get; } = new(1, TimeSpan.Zero);

    /// <summary>How long a time it shows, of a video this long.</summary>
    public TimeSpan VisibleOf(TimeSpan length) => TimeSpan.FromTicks((long)(length.Ticks / Zoom));
}
