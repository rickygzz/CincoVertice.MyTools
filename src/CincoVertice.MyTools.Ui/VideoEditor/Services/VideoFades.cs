using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     Fades from and to black: each part's <see cref="VideoSegmentModel.FadeIn"/> and <see cref="VideoSegmentModel.FadeOut"/>
///     placed in the result's times, where they show. A part of the first track fades only where no part of the second
///     covers the whole picture; one of the second fades when it covers the whole picture, never when shown small. Two
///     parts that meet, one fading out and the next in, dip to black between them.
/// </summary>
public static class VideoFades
{
    /// <summary>How long each step of the picture's fade lasts, as a frame at 30 a second: each a black overlay.</summary>
    public static readonly TimeSpan Step = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 30);

    /// <summary>The lengths a fade may be given from the menus.</summary>
    public static readonly IReadOnlyList<TimeSpan> Lengths =
        [TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(3)];

    /// <summary>How long a part fades in and out: never more than it plays, its fade in first.</summary>
    public static (TimeSpan In, TimeSpan Out) LengthsOf(VideoSegmentModel part)
    {
        TimeSpan fadeIn = Min(Max(part.FadeIn, TimeSpan.Zero), part.Duration);

        return (fadeIn, Min(Max(part.FadeOut, TimeSpan.Zero), part.Duration - fadeIn));
    }

    /// <summary>The longest a fade of this part can be: what it plays, less its other fade.</summary>
    public static TimeSpan Longest(VideoSegmentModel part, bool isIn) =>
        Max(TimeSpan.Zero, part.Duration - (isIn ? part.FadeOut : part.FadeIn));

    /// <summary>The fades of an edit, where they show, in the result's times.</summary>
    public static IReadOnlyList<VideoFadeModel> Of(VideoEditModel edit) => Of(edit.Segments, edit.Overlays);

    /// <inheritdoc cref="Of(VideoEditModel)"/>
    public static IReadOnlyList<VideoFadeModel> Of(IReadOnlyList<VideoSegmentModel> segments, IReadOnlyList<VideoOverlayModel> overlays)
    {
        TimeSpan length = VideoTracks.LengthOf(segments, overlays);
        IReadOnlyList<VideoOverlayModel> whole = [.. overlays.Where(overlay => overlay.Inset is null)];
        var fades = new List<VideoFadeModel>();
        TimeSpan start = TimeSpan.Zero;

        foreach (VideoSegmentModel segment in segments)
        {
            if (!segment.IsBlank)
            {
                foreach ((TimeSpan rampStart, TimeSpan rampEnd, bool isIn) in RampsOf(segment, start))
                {
                    foreach ((TimeSpan from, TimeSpan to) in Uncovered(rampStart, rampEnd, whole))
                    {
                        fades.Add(Fade(from, to, rampStart, rampEnd, isIn, length));
                    }
                }
            }

            start += segment.Duration;
        }

        foreach (VideoOverlayModel overlay in whole)
        {
            foreach ((TimeSpan rampStart, TimeSpan rampEnd, bool isIn) in RampsOf(overlay.Part, overlay.At))
            {
                fades.Add(Fade(rampStart, rampEnd, rampStart, rampEnd, isIn, length));
            }
        }

        fades.Sort((first, second) => first.Start.CompareTo(second.Start));

        return fades;
    }

    /// <summary>How dark the picture is at this time of the result, 0 as it is to 1 black; the sound as much quieter.</summary>
    public static double DarknessAt(IReadOnlyList<VideoFadeModel> fades, TimeSpan time)
    {
        double darkness = 0;

        foreach (VideoFadeModel fade in fades)
        {
            if (time >= fade.Start && time < fade.End)
            {
                darkness = Math.Max(darkness, DarknessOf(fade, time));
            }
        }

        return darkness;
    }

    /// <summary>How dark one fade is at this time, along its ramp.</summary>
    public static double DarknessOf(VideoFadeModel fade, TimeSpan time)
    {
        double along = fade.RampEnd > fade.RampStart
            ? Math.Clamp((double)(time - fade.RampStart).Ticks / (fade.RampEnd - fade.RampStart).Ticks, 0, 1)
            : 1;

        return fade.IsIn ? 1 - along : along;
    }

    /// <summary>
    ///     The picture's fades as steps of <see cref="Step"/> or less, each as dark as the fades are at its middle: each
    ///     is drawn as black that much opaque. Steps of no darkness are left out.
    /// </summary>
    public static IReadOnlyList<(TimeSpan Start, TimeSpan End, double Darkness)> Steps(IReadOnlyList<VideoFadeModel> fades)
    {
        var steps = new List<(TimeSpan, TimeSpan, double)>();

        foreach (VideoFadeModel fade in fades)
        {
            for (TimeSpan from = fade.Start; from < fade.End; from += Step)
            {
                TimeSpan to = Min(from + Step, fade.End);
                double darkness = DarknessAt(fades, from + (to - from) / 2);

                if (darkness > 0.002)
                {
                    steps.Add((from, to, darkness));
                }
            }
        }

        return steps;
    }

    // A part's ramps when it starts at this time of the result: in from its start, out to its end
    private static IEnumerable<(TimeSpan Start, TimeSpan End, bool IsIn)> RampsOf(VideoSegmentModel part, TimeSpan start)
    {
        (TimeSpan fadeIn, TimeSpan fadeOut) = LengthsOf(part);

        if (fadeIn > TimeSpan.Zero)
        {
            yield return (start, start + fadeIn, true);
        }

        if (fadeOut > TimeSpan.Zero)
        {
            TimeSpan end = start + part.Duration;

            yield return (end - fadeOut, end, false);
        }
    }

    private static VideoFadeModel Fade(TimeSpan from, TimeSpan to, TimeSpan rampStart, TimeSpan rampEnd, bool isIn, TimeSpan length) =>
        new(from, to, rampStart, rampEnd, isIn, isIn ? rampStart == TimeSpan.Zero : rampEnd >= length);

    // The stretches of a time span that no part over the whole picture covers
    private static IEnumerable<(TimeSpan From, TimeSpan To)> Uncovered(
        TimeSpan from,
        TimeSpan to,
        IReadOnlyList<VideoOverlayModel> whole)
    {
        TimeSpan at = from;

        foreach (VideoOverlayModel overlay in whole.Where(overlay => overlay.End > from && overlay.At < to).OrderBy(overlay => overlay.At))
        {
            if (overlay.At > at)
            {
                yield return (at, overlay.At);
            }

            at = Max(at, overlay.End);
        }

        if (at < to)
        {
            yield return (at, to);
        }
    }

    private static TimeSpan Max(TimeSpan first, TimeSpan second) => first > second ? first : second;

    private static TimeSpan Min(TimeSpan first, TimeSpan second) => first < second ? first : second;
}
