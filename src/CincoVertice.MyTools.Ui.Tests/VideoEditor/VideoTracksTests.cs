using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoTracksTests
{
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    private static VideoSegmentModel Part(double start, double end) => new(S(start), S(end));

    private static VideoSegmentModel Blank(double length) => VideoSegmentModel.Blank(S(length));

    private static VideoOverlayModel Over(double start, double end, double at) => new(Part(start, end), S(at));

    // 0-3, 3-6 and 6-10 of a 10 s file
    private static readonly IReadOnlyList<VideoSegmentModel> _threeParts = [Part(0, 3), Part(3, 6), Part(6, 10)];

    [Fact]
    public void ToSecondTrack_LeavesABlankAsLong_SoTheRestKeepsItsTimes()
    {
        // Act: the middle part up, let go at 1 s
        (IReadOnlyList<VideoSegmentModel> segments, IReadOnlyList<VideoOverlayModel> overlays, int index) =
            VideoTracks.ToSecondTrack(_threeParts, [], 1, S(1));

        // Assert
        Assert.Equal([Part(0, 3), Blank(3), Part(6, 10)], segments);
        Assert.Equal([Over(3, 6, 1)], overlays);
        Assert.Equal(0, index);
        Assert.Equal(S(10), VideoTracks.LengthOf(segments, overlays));
    }

    [Fact]
    public void ToSecondTrack_BesideABlank_MakesOneBlank_AndABlankDoesntGoUp()
    {
        IReadOnlyList<VideoSegmentModel> segments = [Part(0, 3), Blank(3), Part(6, 10)];

        (IReadOnlyList<VideoSegmentModel> merged, _, _) = VideoTracks.ToSecondTrack(segments, [], 2, S(0));
        (IReadOnlyList<VideoSegmentModel> same, _, int index) = VideoTracks.ToSecondTrack(segments, [], 1, S(0));

        Assert.Equal([Part(0, 3), Blank(7)], merged);
        Assert.Same(segments, same);
        Assert.Equal(-1, index);
    }

    [Fact]
    public void Added_GoesToTheNearestTimeFree_NeverOverAnother()
    {
        // A part from 2 s to 5 s: a 2 s part let go at 4 s goes after it, one let go at 2.5 s before it
        IReadOnlyList<VideoOverlayModel> overlays = [Over(0, 3, 2)];

        Assert.Equal(S(5), VideoTracks.Added(overlays, Part(0, 2), S(4)).Overlays[1].At);
        Assert.Equal(S(0), VideoTracks.Added(overlays, Part(0, 2), S(2.5)).Overlays[0].At);
        Assert.Equal(S(9), VideoTracks.Added(overlays, Part(0, 2), S(9)).Overlays[1].At);

        // Before the start, at the start
        Assert.Equal(S(0), VideoTracks.Added([], Part(0, 2), S(-3)).Overlays[0].At);
    }

    [Fact]
    public void ToFirstTrack_IntoABlank_FillsIt_AndPushesOnlyWhenTooLong()
    {
        IReadOnlyList<VideoSegmentModel> segments = [Part(0, 3), Blank(3), Part(6, 10)];

        // 2 s into the 3 s blank, 0.5 s in: blank, part, blank
        (IReadOnlyList<VideoSegmentModel> filled, IReadOnlyList<VideoOverlayModel> left, int index) =
            VideoTracks.ToFirstTrack(segments, [Over(0, 2, 8)], 0, S(3.5));
        Assert.Equal([Part(0, 3), Blank(0.5), Part(0, 2), Blank(0.5), Part(6, 10)], filled);
        Assert.Empty(left);
        Assert.Equal(2, index);

        // 4 s at the blank's start: the part after is pushed 1 s later
        (IReadOnlyList<VideoSegmentModel> pushed, _, int at) = VideoTracks.ToFirstTrack(segments, [Over(0, 4, 8)], 0, S(3));
        Assert.Equal([Part(0, 3), Part(0, 4), Part(6, 10)], pushed);
        Assert.Equal(1, at);
    }

    [Fact]
    public void ToFirstTrack_OnAPart_GoesBeforeIt_OrAfterItPastItsMiddle_AndPastTheEndAfterABlank()
    {
        IReadOnlyList<VideoOverlayModel> overlays = [Over(0, 1, 20)];

        Assert.Equal([Part(0, 3), Part(0, 1), Part(3, 6), Part(6, 10)], VideoTracks.ToFirstTrack(_threeParts, overlays, 0, S(3.5)).Segments);
        Assert.Equal([Part(0, 3), Part(3, 6), Part(0, 1), Part(6, 10)], VideoTracks.ToFirstTrack(_threeParts, overlays, 0, S(5)).Segments);
        Assert.Equal([.. _threeParts, Blank(2), Part(0, 1)], VideoTracks.ToFirstTrack(_threeParts, overlays, 0, S(12)).Segments);
    }

    [Fact]
    public void ShownAt_IsTheSecondTracksPart_ElseTheFirsts_AndNothingOverABlank()
    {
        IReadOnlyList<VideoSegmentModel> segments = [Part(0, 3), Blank(3), Part(6, 10)];
        IReadOnlyList<VideoOverlayModel> overlays = [new(Part(20, 22) with { File = "b.mp4" }, S(1))];

        Assert.Equal((Part(0, 3), S(0.5)), VideoTracks.ShownAt(segments, overlays, S(0.5)));
        Assert.Equal((Part(20, 22) with { File = "b.mp4" }, S(20.5)), VideoTracks.ShownAt(segments, overlays, S(1.5)));
        Assert.Null(VideoTracks.ShownAt(segments, overlays, S(4)));
        Assert.Equal((Part(6, 10), S(7)), VideoTracks.ShownAt(segments, overlays, S(7)));

        // At the end, the last frame, a millisecond before it; past it, nothing
        Assert.Equal((Part(6, 10), S(10) - TimeSpan.FromMilliseconds(1)), VideoTracks.ShownAt(segments, overlays, S(10)));
        Assert.Null(VideoTracks.ShownAt(segments, overlays, S(11)));
    }

    [Fact]
    public void Trimmed_TheStart_KeepsTheEnd_AndNeverGoesOverAnother()
    {
        IReadOnlyList<VideoOverlayModel> overlays = [Over(0, 2, 0), Over(10, 14, 4)];

        // The second's start 1 s later in its file: it starts 1 s later, ending as before
        Assert.Equal(Over(11, 14, 5), VideoTracks.Trimmed(overlays, 1, isStart: true, S(11), S(30))[1]);

        // 3 s sooner would reach the first: unchanged
        Assert.Same(overlays, VideoTracks.Trimmed(overlays, 1, isStart: true, S(7), S(30)));

        // Its end, 2 s further
        Assert.Equal(Over(10, 16, 4), VideoTracks.Trimmed(overlays, 1, isStart: false, S(16), S(30))[1]);
    }

    [Fact]
    public void Split_MakesTwoSideBySide_AndBetween_CutsAndShiftsThem()
    {
        IReadOnlyList<VideoOverlayModel> overlays = [Over(10, 14, 4)];

        Assert.Equal([Over(10, 11, 4), Over(11, 14, 5)], VideoTracks.Split(overlays, 0, S(5)));
        Assert.Same(overlays, VideoTracks.Split(overlays, 0, S(2)));

        // Kept from 5 s to 7 s: 11-13 of its file, at the start
        Assert.Equal([Over(11, 13, 0)], VideoTracks.Between(overlays, S(5), S(7)));
    }

    [Fact]
    public void LengthOf_IsTheLaterEnd_OfEitherTrack()
    {
        Assert.Equal(S(10), VideoTracks.LengthOf(_threeParts, [Over(0, 2, 3)]));
        Assert.Equal(S(14), VideoTracks.LengthOf(_threeParts, [Over(0, 4, 10)]));
    }

    [Fact]
    public void Flattened_PlaysTheSecondTrackWhereItHasAPart_AndTheFirstElsewhere()
    {
        VideoSegmentModel Other(double start, double end, double speed = 1) => new(S(start), S(end), speed) { File = @"C:\b.mp4" };

        // Nothing on the second track: the first as it is
        Assert.Same(_threeParts, VideoTracks.Flattened(_threeParts, []));

        // 2 s of another file at 4 s: the first track cut there (its parts going on in the file are one), 4-6 hidden
        Assert.Equal(
            [Part(0, 4), Other(0, 2), Part(6, 10)],
            VideoTracks.Flattened(_threeParts, [new VideoOverlayModel(Other(0, 2), S(4))]));

        // Past the first track's end: black up to it
        Assert.Equal(
            [Part(0, 2), Blank(2), Other(0, 1)],
            VideoTracks.Flattened([Part(0, 2)], [new VideoOverlayModel(Other(0, 1), S(4))]));

        // At twice its speed: 4 s of its file in 2 s, from 1 s, and the rest of the first track after it
        Assert.Equal(
            [Part(0, 1), Other(0, 4, 2), Part(3, 6)],
            VideoTracks.Flattened([Part(0, 6)], [new VideoOverlayModel(Other(0, 4, 2), S(1))]));

        // Over a blank: the blank's other pieces stay blank
        Assert.Equal(
            [Part(0, 3), Blank(1), Other(0, 1), Blank(1), Part(6, 10)],
            VideoTracks.Flattened([Part(0, 3), Blank(3), Part(6, 10)], [new VideoOverlayModel(Other(0, 1), S(4))]));
    }

    [Fact]
    public void Merged_JoinsBlanksSideBySide_AndDropsEmptyOnes()
    {
        Assert.Equal([Part(0, 1), Blank(3), Part(1, 2)], VideoTracks.Merged([Part(0, 1), Blank(1), Blank(2), Blank(0), Part(1, 2)]));
    }
}
