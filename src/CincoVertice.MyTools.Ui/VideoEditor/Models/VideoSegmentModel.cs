namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     A part of a video kept: from <paramref name="Start"/> to <paramref name="End"/> of its file, played at
///     <paramref name="Speed"/> times its own speed (2 plays it in half the time, 0.5 in twice the time).
/// </summary>
public sealed record VideoSegmentModel(TimeSpan Start, TimeSpan End, double Speed = 1)
{
    /// <summary>The file it's from: null for the video opened, else a video added (Add video).</summary>
    public string? File { get; init; }

    /// <summary>
    ///     True for an empty stretch of the first track, as long as <see cref="FileLength"/>: black and silent, where a
    ///     part was moved to the second track. It has no file.
    /// </summary>
    public bool IsBlank { get; init; }

    /// <summary>
    ///     True for a piece played without its sound: only in what <see cref="Services.VideoTracks.Flattened"/> gives,
    ///     under a part of the second track that has its own sound only (<see cref="VideoOverlayModel.MutesFirstTrack"/>).
    /// </summary>
    public bool IsMuted { get; init; }

    /// <summary>How long it is in the file.</summary>
    public TimeSpan FileLength => End - Start;

    /// <summary>How long it plays, at its speed: its length on the timeline and in the video saved.</summary>
    public TimeSpan Duration => Speed == 1 ? FileLength : TimeSpan.FromTicks((long)Math.Round(FileLength.Ticks / Speed));

    /// <summary>An empty stretch this long.</summary>
    public static VideoSegmentModel Blank(TimeSpan length) => new(TimeSpan.Zero, length) { IsBlank = true };

    /// <summary>True when both are of the same file, or both blank.</summary>
    public bool IsSameFileAs(VideoSegmentModel other) => IsBlank == other.IsBlank && File == other.File;

    /// <summary>How far into the file it is after playing this long.</summary>
    public TimeSpan FileOffsetOf(TimeSpan played) =>
        Speed == 1 ? played : TimeSpan.FromTicks((long)Math.Round(played.Ticks * Speed));

    /// <summary>How long it plays to reach this far into the file.</summary>
    public TimeSpan PlayedOf(TimeSpan fileOffset) =>
        Speed == 1 ? fileOffset : TimeSpan.FromTicks((long)Math.Round(fileOffset.Ticks / Speed));
}
