namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     The start and end markers on the timeline, in times of the result: what's before the start or after the end is
///     shaded, and goes only when the user cuts it.
/// </summary>
public sealed record VideoMarkersModel(TimeSpan Start, TimeSpan End)
{
    /// <summary>True when a marker is moved in, so part of a video this long is shaded.</summary>
    public bool IsShading(TimeSpan length) => Start > TimeSpan.Zero || End < length;
}
