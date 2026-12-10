namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     A picture to show over the frame, as a part of the second track shown small: where its box is, each a part of
///     the frame's width or height (0 to 1).
/// </summary>
public sealed record VideoInsetFrameModel(byte[] Image, double X, double Y, double Width, double Height);
