using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     The texts over a video: a new one, one kept inside the video while it's dragged, which show at a time, and
///     those a save writes. Times are the result's, as the timeline shows them; cutting parts doesn't move texts.
/// </summary>
public static class VideoTexts
{
    /// <summary>How long a new text shows.</summary>
    public static readonly TimeSpan DefaultLength = TimeSpan.FromSeconds(3);

    /// <summary>The smallest and largest line height, as parts of the picture's height.</summary>
    public const double MinSize = 0.02;

    public const double MaxSize = 0.5;

    /// <summary>A new text's line height: about 15 lines in the picture.</summary>
    public const double DefaultSize = 0.07;

    public const string DefaultColor = "#FFFFFF";

    /// <summary>
    ///     A new text at the playhead, near the bottom and in the middle, showing for <see cref="DefaultLength"/>; from
    ///     earlier when that would go past the end.
    /// </summary>
    public static VideoTextModel New(TimeSpan playhead, TimeSpan length)
    {
        TimeSpan duration = Min(DefaultLength, length);
        TimeSpan start = Min(Max(playhead, TimeSpan.Zero), length - duration);

        return new VideoTextModel(string.Empty, start, start + duration, 0.5, 0.85, DefaultSize, DefaultColor, true);
    }

    /// <summary>
    ///     The text kept inside a video of this length: an end dragged stays at least <see cref="VideoCuts.MinLength"/>
    ///     from the other; moved as a whole, it keeps its length; its middle stays in the picture.
    /// </summary>
    public static VideoTextModel Fitted(VideoTextModel text, VideoTextEdge edge, TimeSpan length)
    {
        TimeSpan min = Min(VideoCuts.MinLength, length);
        VideoTextModel fitted = edge switch
        {
            VideoTextEdge.Start => text with { Start = Clamp(text.Start, TimeSpan.Zero, Max(text.End - min, TimeSpan.Zero)) },
            VideoTextEdge.End => text with { End = Clamp(text.End, text.Start + min, Max(length, text.Start + min)) },
            _ => Moved(text, min, length),
        };

        return fitted with
        {
            X = Math.Clamp(text.X, 0, 1),
            Y = Math.Clamp(text.Y, 0, 1),
            Size = Math.Clamp(text.Size, MinSize, MaxSize),
        };
    }

    /// <summary>The texts showing at this time, by their place in the list.</summary>
    public static IReadOnlyList<int> VisibleAt(IReadOnlyList<VideoTextModel> texts, TimeSpan time) =>
        [.. Enumerable.Range(0, texts.Count).Where(index => texts[index].Start <= time && time < texts[index].End)];

    /// <summary>
    ///     A row of the timeline for each text, so texts showing at the same time are side by side: the first row free
    ///     when each starts, in the order they start.
    /// </summary>
    public static IReadOnlyList<int> Rows(IReadOnlyList<VideoTextModel> texts)
    {
        int[] rows = new int[texts.Count];
        var rowEnds = new List<TimeSpan>();

        foreach (int index in Enumerable.Range(0, texts.Count).OrderBy(index => texts[index].Start))
        {
            int row = rowEnds.FindIndex(end => end <= texts[index].Start);

            if (row < 0)
            {
                row = rowEnds.Count;
                rowEnds.Add(TimeSpan.Zero);
            }

            rowEnds[row] = texts[index].End;
            rows[index] = row;
        }

        return rows;
    }

    /// <summary>
    ///     The texts a save writes over a result of this length: not those empty or starting after its end, and none
    ///     past it.
    /// </summary>
    public static IReadOnlyList<VideoTextModel> Kept(IReadOnlyList<VideoTextModel> texts, TimeSpan length) =>
    [
        .. texts
            .Where(text => text.Text.Trim().Length > 0 && text.Start < length && text.End > text.Start)
            .Select(text => text with { End = Min(text.End, length) }),
    ];

    private static VideoTextModel Moved(VideoTextModel text, TimeSpan min, TimeSpan length)
    {
        TimeSpan duration = Clamp(text.End - text.Start, min, Max(length, min));
        TimeSpan start = Clamp(text.Start, TimeSpan.Zero, Max(length - duration, TimeSpan.Zero));

        return text with { Start = start, End = start + duration };
    }

    private static TimeSpan Min(TimeSpan first, TimeSpan second) => first < second ? first : second;

    private static TimeSpan Max(TimeSpan first, TimeSpan second) => first > second ? first : second;

    private static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max) =>
        value < min ? min : value > max ? max : value;
}
