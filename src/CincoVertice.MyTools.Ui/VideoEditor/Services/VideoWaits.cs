using System.Globalization;
using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     Waits in a video: stretches where the picture doesn't change, as while a screen recording waits for a download
///     or an install. The file is sampled every <see cref="Step"/> as small grey pictures, inside the parts of the
///     first track from the video opened that play at their own speed; a wait is a run of samples all as the first of
///     them (no pixel more than <see cref="Tolerance"/> apart, so a pointer moved or a letter typed ends it). Then
///     they're sped up or cut, keeping a little of each end.
/// </summary>
public static class VideoWaits
{
    /// <summary>How far apart the samples are.</summary>
    public static readonly TimeSpan Step = TimeSpan.FromSeconds(0.5);

    /// <summary>The samples' size, in pixels.</summary>
    public const int SampleWidth = 128;

    /// <summary>The samples' size, in pixels.</summary>
    public const int SampleHeight = 72;

    /// <summary>How far apart two pixels' greys can be in pictures the same: the encoder's noise.</summary>
    public const int Tolerance = 24;

    /// <summary>The times of the file to sample, with the part each is in.</summary>
    public static IReadOnlyList<(int Segment, TimeSpan Time)> SampleTimes(IReadOnlyList<VideoSegmentModel> segments)
    {
        var times = new List<(int, TimeSpan)>();

        for (int index = 0; index < segments.Count; index++)
        {
            VideoSegmentModel segment = segments[index];

            if (segment.IsBlank || segment.File is not null || segment.Speed != 1)
            {
                continue;
            }

            // Its last frame a millisecond before its end, past which it has none
            TimeSpan last = segment.End - TimeSpan.FromMilliseconds(1);

            for (TimeSpan time = segment.Start; time <= last; time += Step)
            {
                times.Add((index, time));
            }

            if (times[^1].Item2 < last)
            {
                times.Add((index, last));
            }
        }

        return times;
    }

    /// <summary>True when two samples show the same picture.</summary>
    public static bool IsSame(byte[] first, byte[] second)
    {
        if (first.Length != second.Length)
        {
            return false;
        }

        for (int index = 0; index < first.Length; index++)
        {
            if (Math.Abs(first[index] - second[index]) > Tolerance)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     The waits in the samples (taken at <paramref name="samples"/>' times): each run of samples of a part all the
    ///     same as its first, from that first one's time to its last one's, at least <see cref="Step"/> long.
    /// </summary>
    public static IReadOnlyList<VideoWaitModel> Find(
        IReadOnlyList<(int Segment, TimeSpan Time)> samples,
        IReadOnlyList<byte[]> pictures)
    {
        var waits = new List<VideoWaitModel>();
        int first = 0;

        for (int index = 1; index <= samples.Count; index++)
        {
            bool goesOn = index < samples.Count
                && samples[index].Segment == samples[first].Segment
                && IsSame(pictures[first], pictures[index]);

            if (goesOn)
            {
                continue;
            }

            int last = index - 1;

            if (last > first && samples[last].Time - samples[first].Time >= Step)
            {
                waits.Add(new VideoWaitModel(samples[first].Segment, samples[first].Time, samples[last].Time));
            }

            first = index;
        }

        return waits;
    }

    /// <summary>The waits these options change: long enough, with something left once their ends are kept.</summary>
    public static IReadOnlyList<VideoWaitModel> Chosen(IReadOnlyList<VideoWaitModel> waits, VideoWaitOptionsModel options) =>
        [.. waits.Where(wait => wait.Length >= options.MinLength && wait.Length - 2 * options.Keep >= VideoCuts.MinLength)];

    /// <summary>Where a wait plays on the timeline, in the parts it was found in.</summary>
    public static (TimeSpan Start, TimeSpan End) OutputOf(IReadOnlyList<VideoSegmentModel> segments, VideoWaitModel wait)
    {
        VideoSegmentModel segment = segments[wait.Segment];
        TimeSpan start = VideoCuts.StartOf(segments, wait.Segment);

        return (start + segment.PlayedOf(wait.Start - segment.Start), start + segment.PlayedOf(wait.End - segment.Start));
    }

    /// <summary>
    ///     The parts with the waits chosen sped up or cut, all but <see cref="VideoWaitOptionsModel.Keep"/> at each end
    ///     (a piece of a part left shorter than <see cref="VideoCuts.MinLength"/> goes with the wait); the same list when
    ///     none is.
    /// </summary>
    public static IReadOnlyList<VideoSegmentModel> Applied(
        IReadOnlyList<VideoSegmentModel> segments,
        IReadOnlyList<VideoWaitModel> waits,
        VideoWaitOptionsModel options)
    {
        IReadOnlyList<VideoWaitModel> chosen = Chosen(waits, options);

        if (chosen.Count == 0 || (!options.Cut && !VideoCuts.Speeds.Contains(options.Speed)))
        {
            return segments;
        }

        // From the last, so a part split leaves the waits before it where they were
        var result = segments.ToList();

        foreach (VideoWaitModel wait in chosen.OrderByDescending(wait => wait.Segment).ThenByDescending(wait => wait.Start))
        {
            VideoSegmentModel segment = result[wait.Segment];
            TimeSpan from = wait.Start + options.Keep;
            TimeSpan to = wait.End - options.Keep;
            from = from - segment.Start < VideoCuts.MinLength ? segment.Start : from;
            to = segment.End - to < VideoCuts.MinLength ? segment.End : to;

            var pieces = new List<VideoSegmentModel>();

            if (from > segment.Start)
            {
                pieces.Add(segment.Piece(segment.Start, from));
            }

            if (!options.Cut)
            {
                pieces.Add(segment.Piece(from, to) with { Speed = options.Speed });
            }

            if (to < segment.End)
            {
                pieces.Add(segment.Piece(to, segment.End));
            }

            result.RemoveAt(wait.Segment);
            result.InsertRange(wait.Segment, pieces);
        }

        // A video needs a part: one that was all a wait isn't cut
        return result.Count == 0 ? segments : result;
    }

    /// <summary>What the options would do, in a line: "5 waits, 1:12.00 in all: the video gets 1:03.00 shorter".</summary>
    public static string Describe(IReadOnlyList<VideoSegmentModel> segments, IReadOnlyList<VideoWaitModel> waits, VideoWaitOptionsModel options)
    {
        IReadOnlyList<VideoWaitModel> chosen = Chosen(waits, options);

        if (chosen.Count == 0)
        {
            return $"No wait of {VideoCuts.FormatLength(options.MinLength)} or more.";
        }

        TimeSpan all = TimeSpan.FromTicks(chosen.Sum(wait => wait.Length.Ticks));
        TimeSpan saved = VideoCuts.LengthOf(segments) - VideoCuts.LengthOf(Applied(segments, waits, options));
        string count = chosen.Count == 1 ? "1 wait" : $"{chosen.Count.ToString(CultureInfo.InvariantCulture)} waits";

        return $"{count}, {VideoCuts.FormatLength(all)} in all: the video gets {VideoCuts.FormatLength(saved)} shorter.";
    }
}
