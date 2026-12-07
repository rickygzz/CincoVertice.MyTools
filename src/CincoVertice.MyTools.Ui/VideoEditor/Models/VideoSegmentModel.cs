namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     A part of the video kept: from <paramref name="Start"/> to <paramref name="End"/> of the file opened, played at
///     <paramref name="Speed"/> times its own speed (2 plays it in half the time, 0.5 in twice the time).
/// </summary>
public sealed record VideoSegmentModel(TimeSpan Start, TimeSpan End, double Speed = 1)
{
    /// <summary>How long it is in the file.</summary>
    public TimeSpan FileLength => End - Start;

    /// <summary>How long it plays, at its speed: its length on the timeline and in the video saved.</summary>
    public TimeSpan Duration => Speed == 1 ? FileLength : TimeSpan.FromTicks((long)Math.Round(FileLength.Ticks / Speed));

    /// <summary>How far into the file it is after playing this long.</summary>
    public TimeSpan FileOffsetOf(TimeSpan played) =>
        Speed == 1 ? played : TimeSpan.FromTicks((long)Math.Round(played.Ticks * Speed));

    /// <summary>How long it plays to reach this far into the file.</summary>
    public TimeSpan PlayedOf(TimeSpan fileOffset) =>
        Speed == 1 ? fileOffset : TimeSpan.FromTicks((long)Math.Round(fileOffset.Ticks / Speed));
}
