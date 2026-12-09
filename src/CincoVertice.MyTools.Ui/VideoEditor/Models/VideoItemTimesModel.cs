namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>When the drawing, text or sound selected shows or plays, in times of the result.</summary>
/// <param name="Kind">What it is, as the time bar names it: "Drawing", "Text" or "Sound".</param>
public sealed record VideoItemTimesModel(string Kind, TimeSpan Start, TimeSpan End);
