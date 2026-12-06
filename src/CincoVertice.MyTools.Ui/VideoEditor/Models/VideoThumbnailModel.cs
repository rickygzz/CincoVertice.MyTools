namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A small picture of the frame at <paramref name="Time"/> of the file, for the timeline.</summary>
/// <param name="Image">The picture's file bytes (JPEG or PNG), as the video source made it.</param>
public sealed record VideoThumbnailModel(TimeSpan Time, byte[] Image);
