namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>What the save dialog offers for an MP4 and a GIF, each choice with the words it shows.</summary>
/// <param name="Choices">The choices to start from, the format with them.</param>
/// <param name="Sizes">An MP4's heights offered; 0 for the video's own.</param>
/// <param name="FrameRates">An MP4's frame rates offered; 0 for the video's own.</param>
/// <param name="GifSizes">A GIF's widths offered; 0 for the video's own.</param>
/// <param name="GifFrameRates">A GIF's frame rates offered.</param>
/// <param name="Qualities">The qualities offered, for an MP4.</param>
/// <param name="About">A line on the video opened and how long the result plays.</param>
public sealed record VideoSaveDialogModel(
    VideoSaveChoicesModel Choices,
    IReadOnlyList<(int Value, string Label)> Sizes,
    IReadOnlyList<(int Value, string Label)> FrameRates,
    IReadOnlyList<(int Value, string Label)> GifSizes,
    IReadOnlyList<(int Value, string Label)> GifFrameRates,
    IReadOnlyList<(VideoSaveQuality Value, string Label)> Qualities,
    string About);
