namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>How many bits a second an MP4 may take (<see cref="Services.VideoSaveSizes.OptionsOf"/>).</summary>
public enum VideoSaveQuality
{
    /// <summary>Windows' own rate for the height, as every save had before there was a choice.</summary>
    Best,

    High,

    Medium,

    Small,

    /// <summary>The rate of the video opened, for its size and frame rate.</summary>
    LikeOriginal,

    /// <summary>Whatever fits the result in <see cref="VideoSaveChoicesModel.TargetMegabytes"/>.</summary>
    FitSize,
}
