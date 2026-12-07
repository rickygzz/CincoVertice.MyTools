using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     The sounds played with a video: a new one, one kept inside the video and its file while it's dragged, and those
///     a save plays. Times are the result's, as the timeline shows them; cutting parts doesn't move sounds.
/// </summary>
public static class VideoSounds
{
    /// <summary>The volumes offered, for a sound and for the video's own sound, loudest first.</summary>
    public static readonly IReadOnlyList<double> Volumes = [1, 0.75, 0.5, 0.25, 0];

    /// <summary>A new sound at the playhead, as long as its file or as what's left of the video, the shorter.</summary>
    public static VideoSoundModel New(string path, TimeSpan fileLength, TimeSpan playhead, TimeSpan length)
    {
        TimeSpan start = Clamp(playhead, TimeSpan.Zero, Max(length - VideoCuts.MinLength, TimeSpan.Zero));

        return Fitted(new VideoSoundModel(path, start, start + fileLength, TimeSpan.Zero, fileLength), VideoTextEdge.End, length);
    }

    /// <summary>
    ///     The sound kept inside a video of this length and inside its file: its start dragged moves where in the file it
    ///     starts with it, its end stays inside the file, both at least <see cref="VideoCuts.MinLength"/> apart; moved as a
    ///     whole, it keeps its length.
    /// </summary>
    public static VideoSoundModel Fitted(VideoSoundModel sound, VideoTextEdge edge, TimeSpan length)
    {
        TimeSpan min = Min(VideoCuts.MinLength, Min(length, sound.FileLength));

        switch (edge)
        {
            case VideoTextEdge.Start:
            {
                // What plays at its end stays: its start moves over the file with it, but not before the file's start,
                // nor the video's
                TimeSpan fileAtEnd = sound.FileStart + (sound.End - sound.Start);
                TimeSpan earliest = Max(TimeSpan.Zero, sound.End - fileAtEnd);
                TimeSpan start = Clamp(sound.Start, earliest, Max(sound.End - min, earliest));

                return sound with { Start = start, FileStart = fileAtEnd - (sound.End - start) };
            }

            case VideoTextEdge.End:
            {
                TimeSpan latest = Min(length, sound.Start + sound.FileLength - sound.FileStart);

                return sound with { End = Clamp(sound.End, sound.Start + min, Max(latest, sound.Start + min)) };
            }

            default:
            {
                TimeSpan duration = Clamp(sound.End - sound.Start, min, Max(length, min));
                TimeSpan start = Clamp(sound.Start, TimeSpan.Zero, Max(length - duration, TimeSpan.Zero));

                return sound with { Start = start, End = start + duration };
            }
        }
    }

    /// <summary>The sounds a save plays with a result of this length: not those starting after its end, and none past it.</summary>
    public static IReadOnlyList<VideoSoundModel> Kept(IReadOnlyList<VideoSoundModel> sounds, TimeSpan length) =>
    [
        .. sounds
            .Where(sound => sound.Start < length && sound.End > sound.Start)
            .Select(sound => sound with { End = Min(sound.End, length) }),
    ];

    /// <summary>A row of the timeline for each sound, so sounds playing at the same time are side by side.</summary>
    public static IReadOnlyList<int> Rows(IReadOnlyList<VideoSoundModel> sounds) =>
        VideoCuts.Rows([.. sounds.Select(sound => (sound.Start, sound.End))]);

    /// <summary>A volume as the editor writes it: 75%, Off.</summary>
    public static string FormatVolume(double volume) =>
        volume <= 0 ? "Off" : $"{Math.Round(volume * 100)}%";

    private static TimeSpan Min(TimeSpan first, TimeSpan second) => first < second ? first : second;

    private static TimeSpan Max(TimeSpan first, TimeSpan second) => first > second ? first : second;

    private static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max) =>
        value < min ? min : value > max ? max : value;
}
