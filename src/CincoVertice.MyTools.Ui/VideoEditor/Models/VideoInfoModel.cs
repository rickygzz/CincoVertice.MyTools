namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A video file opened in the editor.</summary>
/// <param name="Path">The file.</param>
/// <param name="Duration">How long it plays.</param>
/// <param name="Width">Its frames' width, in pixels.</param>
/// <param name="Height">Its frames' height, in pixels.</param>
/// <param name="FramesPerSecond">How many frames a second it has; what a step of one frame goes by.</param>
public sealed record VideoInfoModel(string Path, TimeSpan Duration, int Width, int Height, double FramesPerSecond)
{
    /// <summary>How large the file is, in bytes; 0 when unknown.</summary>
    public long Bytes { get; init; }

    /// <summary>The bits a second its pictures take, as the file says; 0 when unknown.</summary>
    public long Bitrate { get; init; }
}
