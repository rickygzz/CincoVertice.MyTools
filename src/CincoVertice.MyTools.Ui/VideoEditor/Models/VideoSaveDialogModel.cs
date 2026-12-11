namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>What the save dialog offers, each choice with the words it shows.</summary>
/// <param name="IsGif">A GIF, which has sizes and frame rates of its own, and no quality.</param>
/// <param name="Choices">The choices to start from.</param>
/// <param name="Sizes">The heights of an MP4, or widths of a GIF, offered; 0 for the video's own.</param>
/// <param name="FrameRates">The frame rates offered; 0 for the video's own.</param>
/// <param name="Qualities">The qualities offered, for an MP4.</param>
/// <param name="About">A line on the video opened and how long the result plays.</param>
public sealed record VideoSaveDialogModel(
    bool IsGif,
    VideoSaveChoicesModel Choices,
    IReadOnlyList<(int Value, string Label)> Sizes,
    IReadOnlyList<(int Value, string Label)> FrameRates,
    IReadOnlyList<(VideoSaveQuality Value, string Label)> Qualities,
    string About);
