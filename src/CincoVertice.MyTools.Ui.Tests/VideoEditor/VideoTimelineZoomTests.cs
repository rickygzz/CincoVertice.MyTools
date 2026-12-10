using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoTimelineZoomTests
{
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void ZoomedAt_KeepsTheTimeUnderThePointerWhereItWas()
    {
        // Twice in, at 25 s of 100 s (a quarter across): 50 s shown, 25 s still a quarter across
        VideoTimelineViewModel view = VideoTimelineZoom.ZoomedAt(VideoTimelineViewModel.Whole, S(100), 2, S(25));

        Assert.Equal(new VideoTimelineViewModel(2, S(12.5)), view);
        Assert.Equal(S(50), view.VisibleOf(S(100)));
    }

    [Fact]
    public void ZoomedAt_StaysBetweenTheWholeVideo_AndASecondAcross()
    {
        Assert.Equal(VideoTimelineViewModel.Whole, VideoTimelineZoom.ZoomedAt(new(2, S(30)), S(100), 0.1, S(50)));
        Assert.Equal(100, VideoTimelineZoom.ZoomedAt(VideoTimelineViewModel.Whole, S(100), 1000, S(50)).Zoom);

        // A video under a second doesn't zoom
        Assert.Equal(1, VideoTimelineZoom.ZoomedAt(VideoTimelineViewModel.Whole, S(0.5), 4, S(0.2)).Zoom);
    }

    [Fact]
    public void ScrolledBy_NeverShowsPastEitherEnd()
    {
        // 4 times in, 25 s shown of 100 s
        var view = new VideoTimelineViewModel(4, S(10));

        Assert.Equal(S(30), VideoTimelineZoom.ScrolledBy(view, S(100), S(20)).Start);
        Assert.Equal(S(75), VideoTimelineZoom.ScrolledBy(view, S(100), S(500)).Start);
        Assert.Equal(S(0), VideoTimelineZoom.ScrolledBy(view, S(100), S(-50)).Start);
    }

    [Fact]
    public void Showing_TurnsThePageOnlyWhenTheTimeIsntShown()
    {
        var view = new VideoTimelineViewModel(4, S(10));

        Assert.Same(view, VideoTimelineZoom.Showing(view, S(100), S(30)));
        Assert.Equal(S(37.5), VideoTimelineZoom.Showing(view, S(100), S(40)).Start);
        Assert.Equal(S(0), VideoTimelineZoom.Showing(view, S(100), S(1)).Start);
    }

    [Fact]
    public void Fitted_AfterTheVideoGotShorter_ShowsItsEnd()
    {
        // 25 s shown from 70 s, then the video is 80 s long
        Assert.Equal(new VideoTimelineViewModel(4, S(60)), VideoTimelineZoom.Fitted(new(4, S(70)), S(80)));
    }

    [Fact]
    public void Snap_GoesToTheNearestTargetInReach_AndASpanByItsNearerEnd()
    {
        IReadOnlyList<TimeSpan> targets = [S(2), S(5), S(5.3)];

        Assert.Equal(S(5.3), VideoSnap.Nearest(S(5.2), targets, S(0.2)));
        Assert.Null(VideoSnap.Nearest(S(3), targets, S(0.2)));

        // 1.9 s to 3.1 s: its start is 0.1 s from 2 s
        Assert.Equal((S(0.1), S(2)), VideoSnap.SpanSnap(S(1.9), S(3.1), targets, S(0.2)));

        // 3.8 s to 4.9 s: only its end is in reach
        Assert.Equal((S(0.1), S(5)), VideoSnap.SpanSnap(S(3.8), S(4.9), targets, S(0.2)));
        Assert.Null(VideoSnap.SpanSnap(S(3), S(4), targets, S(0.2)));
    }
}
