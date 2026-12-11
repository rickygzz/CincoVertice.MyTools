namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     What the save dialog chose last, kept between saves: MP4 or GIF (<see cref="IsGif"/>), and each one's size and
///     rate.
/// </summary>
/// <param name="Height">An MP4's height, as one of <see cref="Services.VideoSaveSizes.Heights"/>; 0 for the video's own.</param>
/// <param name="FramesPerSecond">An MP4's frame rate, as one of <see cref="Services.VideoSaveSizes.FrameRates"/>; 0 for the video's own.</param>
/// <param name="Quality">How many bits a second an MP4 may take.</param>
/// <param name="TargetMegabytes">The size to fit an MP4 in, for <see cref="VideoSaveQuality.FitSize"/>.</param>
/// <param name="GifWidth">A GIF's width at most; 0 for the video's own.</param>
/// <param name="GifFramesPerSecond">A GIF's frame rate.</param>
public sealed record VideoSaveChoicesModel(
    int Height,
    int FramesPerSecond,
    VideoSaveQuality Quality,
    double TargetMegabytes,
    int GifWidth,
    int GifFramesPerSecond)
{
    /// <summary>True to save a GIF, false an MP4.</summary>
    public bool IsGif { get; init; }

    /// <summary>An MP4 as saves were before there was a choice; a GIF as recording.cfg's defaults.</summary>
    public static VideoSaveChoicesModel Default { get; } = new(0, 0, VideoSaveQuality.Best, 25, 800, 10);
}
