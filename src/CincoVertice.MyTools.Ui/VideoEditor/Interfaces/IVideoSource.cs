using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Interfaces;

/// <summary>
///     A video file the editor reads frames of and saves the parts of; one per window. Its tasks finish on the thread
///     that started them, and so does the progress of <see cref="ExportAsync"/> and <see cref="GreysAtAsync"/>.
/// </summary>
public interface IVideoSource : IDisposable
{
    /// <summary>Opens the file, in place of the one open before, and of the videos added to it.</summary>
    /// <exception cref="VideoException">It isn't a video Windows can play.</exception>
    Task<VideoInfoModel> OpenAsync(string path);

    /// <summary>
    ///     Reads a video to add to the edit (Add video), beside the one opened, which stays: its parts name it as their
    ///     <see cref="VideoSegmentModel.File"/>.
    /// </summary>
    /// <exception cref="VideoException">It isn't a video Windows can play.</exception>
    Task<VideoInfoModel> AddAsync(string path);

    /// <summary>
    ///     The frame at this time of a file, at most this large, as image file bytes: the video opened for a null
    ///     <paramref name="file"/>, else a video added.
    /// </summary>
    Task<byte[]> FrameAtAsync(string? file, TimeSpan time, int maxWidth, int maxHeight);

    /// <summary>
    ///     Small pictures of the frames at these times of a file (as <see cref="FrameAtAsync"/>), this high, in the same
    ///     order.
    /// </summary>
    Task<IReadOnlyList<byte[]>> FramesAtAsync(string? file, IReadOnlyList<TimeSpan> times, int height);

    /// <summary>
    ///     The frames at these times of the video opened as grey pixels, a byte each, row by row, this large (the
    ///     picture stretched to it), in the same order: to compare, not to show (<see cref="Services.VideoWaits"/>).
    /// </summary>
    /// <param name="progress">How far it got, 0 to 100.</param>
    /// <exception cref="VideoException">The frames couldn't be read.</exception>
    /// <exception cref="OperationCanceledException">Cancelled.</exception>
    Task<IReadOnlyList<byte[]>> GreysAtAsync(
        IReadOnlyList<TimeSpan> times,
        int width,
        int height,
        IProgress<double> progress,
        CancellationToken cancellationToken);

    /// <summary>Starts playing the edit, with its sounds, from this time of the result.</summary>
    /// <param name="maxWidth">The widest the frames are made.</param>
    /// <param name="maxHeight">The highest the frames are made.</param>
    /// <exception cref="VideoException">It can't be played.</exception>
    IVideoPlayback Play(VideoEditModel edit, TimeSpan from, int maxWidth, int maxHeight);

    /// <summary>
    ///     How loud a file's sound is along it (<see cref="VideoWaveformModel.DefaultPeaksPerSecond"/> peaks a second), read
    ///     from the whole file, a video's or a sound's; null for a file without sound.
    /// </summary>
    /// <exception cref="VideoException">Its sound couldn't be read.</exception>
    Task<VideoWaveformModel?> WaveformAsync(string path, CancellationToken cancellationToken);

    /// <summary>How long a sound file plays.</summary>
    /// <exception cref="VideoException">It isn't a sound Windows can play.</exception>
    Task<TimeSpan> SoundLengthAsync(string path);

    /// <summary>
    ///     Writes the parts of the first track, one after the other (black and silent where blank), the parts of the
    ///     second track over them where they play, the drawings over both and the sounds with them
    ///     (<see cref="Services.VideoSounds.Kept"/>), as an MP4, or a GIF, which has no sound, for a path ending in .gif.
    /// </summary>
    /// <param name="progress">How far it got, 0 to 100.</param>
    /// <param name="options">
    ///     How it's encoded (<see cref="Services.VideoSaveSizes.OptionsOf"/>); null for the video's own size and rate,
    ///     with Windows' quality for its height, and a GIF as recording.cfg says.
    /// </param>
    /// <exception cref="VideoException">It couldn't be written.</exception>
    /// <exception cref="OperationCanceledException">Cancelled; nothing is left at the path.</exception>
    Task ExportAsync(
        VideoEditModel edit,
        string path,
        IProgress<double> progress,
        CancellationToken cancellationToken,
        VideoSaveOptionsModel? options = null);

    /// <summary>
    ///     How many bytes a second a save with these options takes, measured by saving a few seconds of what plays
    ///     (<see cref="Services.VideoSaveSizes.Samples"/>), without sound or drawings: for an MP4, its pictures' only.
    /// </summary>
    /// <exception cref="VideoException">The sample couldn't be written.</exception>
    /// <exception cref="OperationCanceledException">Cancelled.</exception>
    Task<double> SampleBytesPerSecondAsync(
        VideoEditModel edit,
        VideoSaveOptionsModel options,
        bool isGif,
        CancellationToken cancellationToken);
}
