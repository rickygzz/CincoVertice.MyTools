namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     Snapping a time dragged on the timeline to the times things start or end at (parts, markers, the playhead,
///     drawings, sounds) when it comes within a reach, so edges meet exactly.
/// </summary>
public static class VideoSnap
{
    /// <summary>The target nearest the time, if one is within reach.</summary>
    public static TimeSpan? Nearest(TimeSpan time, IReadOnlyList<TimeSpan> targets, TimeSpan reach)
    {
        TimeSpan? nearest = null;

        foreach (TimeSpan target in targets)
        {
            TimeSpan distance = (target - time).Duration();

            if (distance <= reach && (nearest is not TimeSpan best || distance < (best - time).Duration()))
            {
                nearest = target;
            }
        }

        return nearest;
    }

    /// <summary>
    ///     How far to move something from <paramref name="start"/> to <paramref name="end"/> so the one of its ends
    ///     nearer a target meets it; null when neither is within reach. Also the time it then meets.
    /// </summary>
    public static (TimeSpan By, TimeSpan At)? SpanSnap(TimeSpan start, TimeSpan end, IReadOnlyList<TimeSpan> targets, TimeSpan reach)
    {
        TimeSpan? atStart = Nearest(start, targets, reach);
        TimeSpan? atEnd = Nearest(end, targets, reach);

        return (atStart, atEnd) switch
        {
            (TimeSpan first, TimeSpan last) => (first - start).Duration() <= (last - end).Duration()
                ? (first - start, first)
                : (last - end, last),
            (TimeSpan first, null) => (first - start, first),
            (null, TimeSpan last) => (last - end, last),
            _ => null,
        };
    }
}
