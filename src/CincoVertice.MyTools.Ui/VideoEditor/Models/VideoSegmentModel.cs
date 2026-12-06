namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A part of the video kept: from <paramref name="Start"/> to <paramref name="End"/> of the file opened.</summary>
public sealed record VideoSegmentModel(TimeSpan Start, TimeSpan End)
{
    public TimeSpan Duration => End - Start;
}
