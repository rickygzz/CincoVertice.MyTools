namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     A stretch of a part of the first track where the picture doesn't change: from <paramref name="Start"/> to
///     <paramref name="End"/> of the file, inside the part at <paramref name="Segment"/>.
/// </summary>
public sealed record VideoWaitModel(int Segment, TimeSpan Start, TimeSpan End)
{
    /// <summary>How long it lasts.</summary>
    public TimeSpan Length => End - Start;
}
