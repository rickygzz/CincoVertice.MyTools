using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     Zooming and scrolling the timeline: never further out than the whole video, nor in past
///     <see cref="MinVisible"/> across, and never showing past either end.
/// </summary>
public static class VideoTimelineZoom
{
    /// <summary>The shortest time the timeline shows across its width.</summary>
    public static readonly TimeSpan MinVisible = TimeSpan.FromSeconds(1);

    /// <summary>How much one step of zoom (a wheel's notch, Ctrl+Plus) zooms.</summary>
    public const double Step = 1.5;

    /// <summary>How far in a video this long can be zoomed.</summary>
    public static double MaxZoom(TimeSpan length) => Math.Max(1, length.Ticks / (double)MinVisible.Ticks);

    /// <summary>The view brought inside the limits, for a video this long: the same one when it's inside.</summary>
    public static VideoTimelineViewModel Fitted(VideoTimelineViewModel view, TimeSpan length)
    {
        double zoom = Math.Clamp(double.IsFinite(view.Zoom) ? view.Zoom : 1, 1, MaxZoom(length));
        TimeSpan visible = TimeSpan.FromTicks((long)(length.Ticks / zoom));
        TimeSpan last = length - visible;
        TimeSpan start = view.Start > last ? last : view.Start;
        var fitted = new VideoTimelineViewModel(zoom, start < TimeSpan.Zero || zoom == 1 ? TimeSpan.Zero : start);

        return fitted == view ? view : fitted;
    }

    /// <summary>Zoomed by a factor (over 1 in, under 1 out), keeping a time where it was on the screen.</summary>
    public static VideoTimelineViewModel ZoomedAt(VideoTimelineViewModel view, TimeSpan length, double factor, TimeSpan anchor)
    {
        view = Fitted(view, length);
        TimeSpan visible = view.VisibleOf(length);
        double place = visible > TimeSpan.Zero ? (anchor - view.Start).Ticks / (double)visible.Ticks : 0.5;
        double zoom = Math.Clamp(view.Zoom * factor, 1, MaxZoom(length));
        TimeSpan zoomedVisible = TimeSpan.FromTicks((long)(length.Ticks / zoom));

        return Fitted(new VideoTimelineViewModel(zoom, anchor - TimeSpan.FromTicks((long)(zoomedVisible.Ticks * place))), length);
    }

    /// <summary>Scrolled by a time, later for a positive one.</summary>
    public static VideoTimelineViewModel ScrolledBy(VideoTimelineViewModel view, TimeSpan length, TimeSpan by) =>
        Fitted(view with { Start = view.Start + by }, length);

    /// <summary>
    ///     Scrolled so this time shows, when it doesn't: a tenth of the width in from the left, so playing goes on
    ///     across the view before it turns the page again.
    /// </summary>
    public static VideoTimelineViewModel Showing(VideoTimelineViewModel view, TimeSpan length, TimeSpan time)
    {
        view = Fitted(view, length);
        TimeSpan visible = view.VisibleOf(length);

        return time >= view.Start && time <= view.Start + visible
            ? view
            : Fitted(view with { Start = time - visible / 10 }, length);
    }
}
