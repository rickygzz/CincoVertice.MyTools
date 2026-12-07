using CincoVertice.MyTools.Ui.Snipping.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     What is drawn over the video with the snip editor's tools (arrows, boxes, pens, steps, emoji, blurs...), shown
///     from <paramref name="Start"/> to <paramref name="End"/> of the result, as the timeline shows them, so cuts don't
///     move it.
/// </summary>
/// <param name="Annotations">What is drawn, in the video's pixels, oldest first; at least one.</param>
public sealed record VideoDrawingModel(IReadOnlyList<AnnotationModel> Annotations, TimeSpan Start, TimeSpan End);
