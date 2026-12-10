namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     Part of the file left out at a place of the result: between two parts, or before the first or after the last.
///     <paramref name="At"/> is that place in times of the result, <paramref name="Length"/> how much of the file.
/// </summary>
public sealed record VideoGapModel(TimeSpan At, TimeSpan Length);
