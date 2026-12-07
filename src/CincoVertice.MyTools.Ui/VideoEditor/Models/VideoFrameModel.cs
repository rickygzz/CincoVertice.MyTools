namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A frame while playing, as its pixels: blue, green, red and alpha, row by row from the top.</summary>
public sealed record VideoFrameModel(int Width, int Height, byte[] Pixels);
