using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     The parts of a video kept, played one after the other, and the times on that result ("output") against times
///     in the file. Lists are never changed in place: each change gives a new one.
/// </summary>
public static class VideoCuts
{
    /// <summary>The shortest a part can be, by a split or a trim.</summary>
    public static readonly TimeSpan MinLength = TimeSpan.FromMilliseconds(100);

    /// <summary>The whole file, as one part.</summary>
    public static IReadOnlyList<VideoSegmentModel> Whole(TimeSpan duration) => [new(TimeSpan.Zero, duration)];

    /// <summary>How long the parts play, one after the other.</summary>
    public static TimeSpan LengthOf(IReadOnlyList<VideoSegmentModel> segments) =>
        TimeSpan.FromTicks(segments.Sum(segment => segment.Duration.Ticks));

    /// <summary>When this part starts playing.</summary>
    public static TimeSpan StartOf(IReadOnlyList<VideoSegmentModel> segments, int index) =>
        TimeSpan.FromTicks(segments.Take(index).Sum(segment => segment.Duration.Ticks));

    /// <summary>
    ///     The part playing at this time, and where in the file it is then. A time between two parts is the start of the
    ///     second; the end is the last part's end. Times outside are brought to the start or the end.
    /// </summary>
    public static (int Index, TimeSpan Source) At(IReadOnlyList<VideoSegmentModel> segments, TimeSpan output)
    {
        if (segments.Count == 0)
        {
            return (-1, TimeSpan.Zero);
        }

        TimeSpan start = TimeSpan.Zero;

        for (int index = 0; index < segments.Count; index++)
        {
            TimeSpan end = start + segments[index].Duration;

            if (output < end)
            {
                return (index, segments[index].Start + Max(output - start, TimeSpan.Zero));
            }

            start = end;
        }

        return (segments.Count - 1, segments[^1].End);
    }

    /// <summary>When this time of the file plays in this part; brought inside the part when it isn't.</summary>
    public static TimeSpan OutputOf(IReadOnlyList<VideoSegmentModel> segments, int index, TimeSpan source)
    {
        VideoSegmentModel segment = segments[index];

        return StartOf(segments, index) + Clamp(source, segment.Start, segment.End) - segment.Start;
    }

    /// <summary>True when a split at this time leaves both parts at least <see cref="MinLength"/>.</summary>
    public static bool CanSplit(IReadOnlyList<VideoSegmentModel> segments, TimeSpan output)
    {
        (int index, TimeSpan source) = At(segments, output);

        return index >= 0
            && source - segments[index].Start >= MinLength
            && segments[index].End - source >= MinLength;
    }

    /// <summary>The part playing at this time made two, there; the same list when <see cref="CanSplit"/> is false.</summary>
    public static IReadOnlyList<VideoSegmentModel> Split(IReadOnlyList<VideoSegmentModel> segments, TimeSpan output)
    {
        if (!CanSplit(segments, output))
        {
            return segments;
        }

        (int index, TimeSpan source) = At(segments, output);
        var split = segments.ToList();
        split[index] = segments[index] with { End = source };
        split.Insert(index + 1, segments[index] with { Start = source });

        return split;
    }

    /// <summary>The parts without this one; the same list for the only one, since a video needs a part.</summary>
    public static IReadOnlyList<VideoSegmentModel> Delete(IReadOnlyList<VideoSegmentModel> segments, int index)
    {
        if (segments.Count < 2 || index < 0 || index >= segments.Count)
        {
            return segments;
        }

        var kept = segments.ToList();
        kept.RemoveAt(index);

        return kept;
    }

    /// <summary>
    ///     A part with an edge moved to this time of the file: anywhere in the file, back over what was cut too, but
    ///     never past its other edge less <see cref="MinLength"/>.
    /// </summary>
    public static IReadOnlyList<VideoSegmentModel> Trimmed(
        IReadOnlyList<VideoSegmentModel> segments,
        int index,
        bool isStart,
        TimeSpan source,
        TimeSpan fileLength)
    {
        if (index < 0 || index >= segments.Count)
        {
            return segments;
        }

        VideoSegmentModel segment = segments[index];
        VideoSegmentModel trimmed = isStart
            ? segment with { Start = Clamp(source, TimeSpan.Zero, segment.End - MinLength) }
            : segment with { End = Clamp(source, segment.Start + MinLength, fileLength) };

        if (trimmed == segment)
        {
            return segments;
        }

        var result = segments.ToList();
        result[index] = trimmed;

        return result;
    }

    /// <summary>A time as the editor writes it: 1:05.3, or 1:02:05.3 from an hour.</summary>
    public static string Format(TimeSpan time)
    {
        // Tenths, rounded down, so the end of a 9.96 s video reads 0:09.9, as its last frame
        long tenths = Math.Max(0, time.Ticks) / (TimeSpan.TicksPerSecond / 10);
        long seconds = tenths / 10;

        return seconds >= 3600
            ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}.{tenths % 10}"
            : $"{seconds / 60}:{seconds % 60:00}.{tenths % 10}";
    }

    private static TimeSpan Max(TimeSpan first, TimeSpan second) => first > second ? first : second;

    private static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max) =>
        value < min ? min : value > max ? max : value;
}
