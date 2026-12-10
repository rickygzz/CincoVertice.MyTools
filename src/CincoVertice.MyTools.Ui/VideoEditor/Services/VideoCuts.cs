using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     The parts of a video kept, played one after the other, and the times on that result ("output") against times
///     in the file. Lists are never changed in place: each change gives a new one.
/// </summary>
public static class VideoCuts
{
    /// <summary>The shortest a part can be in the file, by a split or a trim.</summary>
    public static readonly TimeSpan MinLength = TimeSpan.FromMilliseconds(100);

    /// <summary>The speeds a part can be played at, slowest first.</summary>
    public static readonly IReadOnlyList<double> Speeds = [0.25, 0.5, 1, 1.5, 2, 4, 8, 16];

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
                VideoSegmentModel segment = segments[index];
                TimeSpan offset = segment.FileOffsetOf(Max(output - start, TimeSpan.Zero));

                return (index, Min(segment.Start + offset, segment.End));
            }

            start = end;
        }

        return (segments.Count - 1, segments[^1].End);
    }

    /// <summary>When this time of the file plays in this part; brought inside the part when it isn't.</summary>
    public static TimeSpan OutputOf(IReadOnlyList<VideoSegmentModel> segments, int index, TimeSpan source)
    {
        VideoSegmentModel segment = segments[index];

        return StartOf(segments, index) + segment.PlayedOf(Clamp(source, segment.Start, segment.End) - segment.Start);
    }

    /// <summary>
    ///     The time this time of the result has with every part at its own speed, one after the other: what a player of
    ///     the parts as they are in the file plays then.
    /// </summary>
    public static TimeSpan UnspedOf(IReadOnlyList<VideoSegmentModel> segments, TimeSpan output)
    {
        (int index, TimeSpan source) = At(segments, output);

        return index < 0
            ? TimeSpan.Zero
            : TimeSpan.FromTicks(segments.Take(index).Sum(segment => segment.FileLength.Ticks)) + source - segments[index].Start;
    }

    /// <summary>
    ///     <see cref="UnspedOf"/>'s opposite, and the part playing then; past the end, the end of the last part.
    /// </summary>
    public static (int Index, TimeSpan Output) OutputOfUnsped(IReadOnlyList<VideoSegmentModel> segments, TimeSpan unsped)
    {
        TimeSpan start = TimeSpan.Zero;

        for (int index = 0; index < segments.Count; index++)
        {
            VideoSegmentModel segment = segments[index];

            if (unsped < start + segment.FileLength)
            {
                return (index, StartOf(segments, index) + segment.PlayedOf(Max(unsped - start, TimeSpan.Zero)));
            }

            start += segment.FileLength;
        }

        return (segments.Count - 1, LengthOf(segments));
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
    ///     What of the video opened is left out, place by place: before the first part, between two parts side by side
    ///     that follow each other in it, and after the last, where at least a hundredth of a second is. Blanks and parts
    ///     of other files say nothing: what is left out is told between parts of the same file only.
    /// </summary>
    public static IReadOnlyList<VideoGapModel> Gaps(IReadOnlyList<VideoSegmentModel> segments, TimeSpan duration)
    {
        var gaps = new List<VideoGapModel>();
        TimeSpan least = TimeSpan.FromMilliseconds(10);
        TimeSpan output = TimeSpan.Zero;
        VideoSegmentModel? previous = null;

        for (int index = 0; index < segments.Count; index++)
        {
            VideoSegmentModel segment = segments[index];
            bool isOpened = !segment.IsBlank && segment.File is null;

            // Before the first part, from the file's start; else from the end of the one before, of the same file
            TimeSpan? from = index == 0 && isOpened ? TimeSpan.Zero
                : previous is not null && !segment.IsBlank && previous.IsSameFileAs(segment) ? previous.End
                : null;

            if (from is TimeSpan end && segment.Start - end >= least)
            {
                gaps.Add(new VideoGapModel(output, segment.Start - end));
            }

            previous = segment;
            output += segment.Duration;
        }

        if (previous is { IsBlank: false, File: null } && duration - previous.End >= least)
        {
            gaps.Add(new VideoGapModel(output, duration - previous.End));
        }

        return gaps;
    }

    /// <summary>How long something is: 2.35 s under a minute, 1:05.25 from one.</summary>
    public static string FormatLength(TimeSpan length) =>
        length < TimeSpan.FromSeconds(59.995)
            ? Math.Round(Math.Max(0, length.TotalSeconds), 2).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s"
            : FormatPrecise(length);

    /// <summary>
    ///     Only what plays from <paramref name="start"/> to <paramref name="end"/>: the parts outside go, those across
    ///     either time are cut there. A piece left shorter than <see cref="MinLength"/> in the file goes too, unless it's
    ///     all there is; the same list when nothing is outside.
    /// </summary>
    public static IReadOnlyList<VideoSegmentModel> Between(
        IReadOnlyList<VideoSegmentModel> segments,
        TimeSpan start,
        TimeSpan end)
    {
        if (start <= TimeSpan.Zero && end >= LengthOf(segments))
        {
            return segments;
        }

        var kept = new List<VideoSegmentModel>();
        VideoSegmentModel? longest = null;
        TimeSpan partStart = TimeSpan.Zero;

        foreach (VideoSegmentModel segment in segments)
        {
            TimeSpan partEnd = partStart + segment.Duration;
            TimeSpan from = Max(start, partStart);
            TimeSpan to = Min(end, partEnd);

            if (to > from)
            {
                VideoSegmentModel piece = segment with
                {
                    Start = segment.Start + segment.FileOffsetOf(from - partStart),
                    End = Min(segment.Start + segment.FileOffsetOf(to - partStart), segment.End),
                };

                if (piece.FileLength >= MinLength)
                {
                    kept.Add(piece);
                }
                else if (longest is null || piece.FileLength > longest.FileLength)
                {
                    longest = piece;
                }
            }

            partStart = partEnd;
        }

        // A video needs a part: the sliver, then, or nothing changed
        if (kept.Count == 0)
        {
            return longest is { } sliver && sliver.FileLength > TimeSpan.Zero ? [sliver] : segments;
        }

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

    /// <summary>
    ///     This part played at this speed, one of <see cref="Speeds"/>; the same list when it already is, or for a speed
    ///     not offered.
    /// </summary>
    public static IReadOnlyList<VideoSegmentModel> WithSpeed(
        IReadOnlyList<VideoSegmentModel> segments,
        int index,
        double speed)
    {
        if (index < 0 || index >= segments.Count || !Speeds.Contains(speed) || segments[index].Speed == speed
            || segments[index].IsBlank)
        {
            return segments;
        }

        var result = segments.ToList();
        result[index] = segments[index] with { Speed = speed };

        return result;
    }

    /// <summary>
    ///     A row of the timeline for each of these times, as of texts or sounds, so those at the same time are side by
    ///     side: the first row free when each starts, in the order they start.
    /// </summary>
    public static IReadOnlyList<int> Rows(IReadOnlyList<(TimeSpan Start, TimeSpan End)> spans)
    {
        int[] rows = new int[spans.Count];
        var rowEnds = new List<TimeSpan>();

        foreach (int index in Enumerable.Range(0, spans.Count).OrderBy(index => spans[index].Start))
        {
            int row = rowEnds.FindIndex(end => end <= spans[index].Start);

            if (row < 0)
            {
                row = rowEnds.Count;
                rowEnds.Add(TimeSpan.Zero);
            }

            rowEnds[row] = spans[index].End;
            rows[index] = row;
        }

        return rows;
    }

    /// <summary>A speed as the editor writes it: 2×, 1.5×, 0.25×.</summary>
    public static string FormatSpeed(double speed) =>
        speed.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "×";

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

    /// <summary>A time to the hundredth, as the time boxes write it: 1:05.25, or 1:02:05.25 from an hour.</summary>
    public static string FormatPrecise(TimeSpan time)
    {
        long hundredths = (long)Math.Round(Math.Max(0, time.Ticks) / (double)(TimeSpan.TicksPerSecond / 100));
        long seconds = hundredths / 100;

        return seconds >= 3600
            ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}.{hundredths % 100:00}"
            : $"{seconds / 60}:{seconds % 60:00}.{hundredths % 100:00}";
    }

    /// <summary>
    ///     Reads a time as typed: seconds (65.5), minutes and seconds (1:05.5) or hours too (1:02:05); a comma for the
    ///     point too. False for anything else, or a time below zero.
    /// </summary>
    public static bool TryParse(string? text, out TimeSpan time)
    {
        time = TimeSpan.Zero;
        string[] parts = (text ?? string.Empty).Trim().Replace(',', '.').Split(':');

        if (parts.Length > 3 || parts.Any(part => part.Length == 0))
        {
            return false;
        }

        double total = 0;

        for (int index = 0; index < parts.Length; index++)
        {
            bool isLast = index == parts.Length - 1;
            System.Globalization.NumberStyles style = isLast
                ? System.Globalization.NumberStyles.AllowDecimalPoint
                : System.Globalization.NumberStyles.None;

            if (!double.TryParse(parts[index], style, System.Globalization.CultureInfo.InvariantCulture, out double value)
                || (index > 0 && value >= 60))
            {
                return false;
            }

            total = total * 60 + value;
        }

        time = TimeSpan.FromSeconds(total);

        return true;
    }

    private static TimeSpan Max(TimeSpan first, TimeSpan second) => first > second ? first : second;

    private static TimeSpan Min(TimeSpan first, TimeSpan second) => first < second ? first : second;

    private static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max) =>
        value < min ? min : value > max ? max : value;
}
