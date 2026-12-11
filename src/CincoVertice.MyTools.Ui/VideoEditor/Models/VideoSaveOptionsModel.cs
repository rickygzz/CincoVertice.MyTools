namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>How a save is encoded, made from the dialog's choices by <see cref="Services.VideoSaveSizes.OptionsOf"/>.</summary>
/// <param name="Width">The pictures' width, in pixels.</param>
/// <param name="Height">The pictures' height, in pixels.</param>
/// <param name="FramesPerSecond">How many frames a second; 0 for the video's own rate (an MP4's only).</param>
/// <param name="VideoBitrate">The bits a second an MP4's pictures take at most; 0 for a GIF.</param>
/// <param name="AudioBitrate">The bits a second an MP4's sound takes; 0 for a GIF.</param>
public sealed record VideoSaveOptionsModel(int Width, int Height, int FramesPerSecond, long VideoBitrate, long AudioBitrate);
