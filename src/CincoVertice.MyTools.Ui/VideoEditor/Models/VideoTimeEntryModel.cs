namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A time typed in, or stepped with the arrows, in one of the time bar's boxes, in times of the result.</summary>
public sealed record VideoTimeEntryModel(VideoTimeField Field, TimeSpan Time);
