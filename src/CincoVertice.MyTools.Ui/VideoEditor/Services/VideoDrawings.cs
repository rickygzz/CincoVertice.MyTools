using System.Drawing;
using CincoVertice.MyTools.Ui.Snipping.Models;
using CincoVertice.MyTools.Ui.Snipping.Services;
using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     The drawings over a video: a new one, one kept inside the video while it's dragged or moved, which show at a time,
///     and those a save writes. Times are the result's, as the timeline shows them; cutting parts doesn't move them.
/// </summary>
public static class VideoDrawings
{
    /// <summary>How long a new drawing shows.</summary>
    public static readonly TimeSpan DefaultLength = TimeSpan.FromSeconds(3);

    /// <summary>
    ///     A new drawing at the playhead, showing for <see cref="DefaultLength"/>; from earlier when that would go past
    ///     the end.
    /// </summary>
    public static VideoDrawingModel New(IReadOnlyList<AnnotationModel> annotations, TimeSpan playhead, TimeSpan length)
    {
        TimeSpan duration = Min(DefaultLength, length);
        TimeSpan start = Min(Max(playhead, TimeSpan.Zero), length - duration);

        return new VideoDrawingModel(annotations, start, start + duration);
    }

    /// <summary>
    ///     The drawing kept inside a video of this length: an end dragged stays at least <see cref="VideoCuts.MinLength"/>
    ///     from the other; moved as a whole, it keeps its length.
    /// </summary>
    public static VideoDrawingModel Fitted(VideoDrawingModel drawing, VideoTextEdge edge, TimeSpan length)
    {
        TimeSpan min = Min(VideoCuts.MinLength, length);

        switch (edge)
        {
            case VideoTextEdge.Start:
                return drawing with { Start = Clamp(drawing.Start, TimeSpan.Zero, Max(drawing.End - min, TimeSpan.Zero)) };

            case VideoTextEdge.End:
                return drawing with { End = Clamp(drawing.End, drawing.Start + min, Max(length, drawing.Start + min)) };

            default:
            {
                TimeSpan duration = Clamp(drawing.End - drawing.Start, min, Max(length, min));
                TimeSpan start = Clamp(drawing.Start, TimeSpan.Zero, Max(length - duration, TimeSpan.Zero));

                return drawing with { Start = start, End = start + duration };
            }
        }
    }

    /// <summary>What is drawn, moved by this many of the video's pixels; its times stay.</summary>
    public static VideoDrawingModel Moved(VideoDrawingModel drawing, Size delta) =>
        drawing with { Annotations = [.. drawing.Annotations.Select(annotation => AnnotationGeometry.Moved(annotation, delta))] };

    /// <summary>The drawings showing at this time, by their place in the list.</summary>
    public static IReadOnlyList<int> VisibleAt(IReadOnlyList<VideoDrawingModel> drawings, TimeSpan time) =>
        [.. Enumerable.Range(0, drawings.Count).Where(index => drawings[index].Start <= time && time < drawings[index].End)];

    /// <summary>A row of the timeline for each drawing, so drawings at the same time are side by side.</summary>
    public static IReadOnlyList<int> Rows(IReadOnlyList<VideoDrawingModel> drawings) =>
        VideoCuts.Rows([.. drawings.Select(drawing => (drawing.Start, drawing.End))]);

    /// <summary>
    ///     The drawings a save writes over a result of this length: not those empty or starting after its end, and none
    ///     past it.
    /// </summary>
    public static IReadOnlyList<VideoDrawingModel> Kept(IReadOnlyList<VideoDrawingModel> drawings, TimeSpan length) =>
    [
        .. drawings
            .Where(drawing => drawing.Annotations.Count > 0 && drawing.Start < length && drawing.End > drawing.Start)
            .Select(drawing => drawing with { End = Min(drawing.End, length) }),
    ];

    private static TimeSpan Min(TimeSpan first, TimeSpan second) => first < second ? first : second;

    private static TimeSpan Max(TimeSpan first, TimeSpan second) => first > second ? first : second;

    private static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max) =>
        value < min ? min : value > max ? max : value;
}
