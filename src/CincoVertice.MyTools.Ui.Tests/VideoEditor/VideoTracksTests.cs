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

    [Fact]
    public void Reordered_PutsThePartBeforeTheFirstWhoseMiddleIsPastItsOwn_AndShowsWhere()
    {
        // The first part, its start let go at 7 s (its middle at 8.5 s): past the others' middles, so last
        Assert.Equal((2, S(10)), VideoTracks.ReorderPlace(_threeParts, 0, S(7)));
        AssertReordered([Part(3, 6), Part(6, 10), Part(0, 3)], 2, VideoTracks.Reordered(_threeParts, 0, S(7)));

        // The last part at the start (its middle at 2 s): after the first, whose middle is at 1.5 s
        Assert.Equal((1, S(3)), VideoTracks.ReorderPlace(_threeParts, 2, S(0)));
        AssertReordered([Part(0, 3), Part(6, 10), Part(3, 6)], 1, VideoTracks.Reordered(_threeParts, 2, S(0)));

        // Not far enough to pass a middle: the same list
        Assert.Same(_threeParts, VideoTracks.Reordered(_threeParts, 1, S(2)).Segments);

        // Blanks that meet once it's gone are one, and it's found after them
        IReadOnlyList<VideoSegmentModel> withBlanks = [Blank(2), Part(0, 3), Blank(1), Part(3, 6)];
        AssertReordered([Blank(3), Part(0, 3), Part(3, 6)], 1, VideoTracks.Reordered(withBlanks, 1, S(5)));

        // A blank doesn't move
        Assert.Same(withBlanks, VideoTracks.Reordered(withBlanks, 0, S(8)).Segments);
    }

    [Fact]
    public void Flattened_LeavesTheFirstTrackUnderAPartPlayedOverIt_MutedWhenThePartHasItsOwnSoundOnly()
    {
        VideoSegmentModel Other(double start, double end) => new(S(start), S(end)) { File = @"C:\b.mp4" };
        var small = new VideoOverlayModel(Other(0, 2), S(4)) { Inset = VideoInsetModel.Default };

        // Small with its own sound: the first track plays on, silent under it
        Assert.Equal(
            [Part(0, 4), Part(4, 6) with { IsMuted = true }, Part(6, 10)],
            VideoTracks.Flattened(_threeParts, [small]));

        // Small with both sounds, or over the whole picture with the first track's: the first track as it is (its parts
        // going on in the file are one)
        Assert.Equal([Part(0, 10)], VideoTracks.Flattened(_threeParts, [small with { Sound = VideoOverlaySound.Both }]));
        Assert.Equal(
            [Part(0, 10)],
            VideoTracks.Flattened(_threeParts, [new VideoOverlayModel(Other(0, 2), S(4)) { Sound = VideoOverlaySound.FirstTrack }]));

        // Past the first track's end: black under it
        Assert.Equal([Part(0, 2), Blank(4)], VideoTracks.Flattened([Part(0, 2)], [small]));
    }

    [Fact]
    public void ShownAt_GivesTheFirstTrackUnderAPartShownSmall_WhichInsetAtGives()
    {
        var small = new VideoOverlayModel(Part(20, 22), S(4)) { Inset = VideoInsetModel.Default };

        Assert.Equal((Part(3, 6), S(5)), VideoTracks.ShownAt(_threeParts, [small], S(5)));
        Assert.Equal((small, S(21)), VideoTracks.InsetAt([small], S(5), S(10)));
        Assert.Null(VideoTracks.InsetAt([small], S(7), S(10)));

        // Over the whole picture, it's what is shown, and nothing is small
        VideoOverlayModel whole = small with { Inset = null };
        Assert.Equal((whole.Part, S(21)), VideoTracks.ShownAt(_threeParts, [whole], S(5)));
        Assert.Null(VideoTracks.InsetAt([whole], S(5), S(10)));
    }

    [Fact]
    public void EditsOfAPartOfTheSecondTrack_KeepHowItIsSeenAndHeard()
    {
        var small = new VideoOverlayModel(Part(0, 4), S(2))
        {
            Inset = new VideoInsetModel(VideoCorner.TopLeft, VideoInsetModel.Large),
            Sound = VideoOverlaySound.Both,
        };

        Assert.All(VideoTracks.Split([small], 0, S(3)), part => Assert.Equal((small.Inset, small.Sound), (part.Inset, part.Sound)));
        Assert.Equal(small.Inset, VideoTracks.Trimmed([small], 0, true, S(1), S(10))[0].Inset);
        Assert.Equal(small.Inset, VideoTracks.Moved([small], 0, S(8)).Overlays[0].Inset);
        Assert.Equal(small.Sound, VideoTracks.Between([small], S(1), S(5))[0].Sound);
        Assert.Equal(small.Inset, VideoTracks.WithSpeed([small], 0, 2)[0].Inset);
    }

    private static void AssertReordered(
        IReadOnlyList<VideoSegmentModel> segments,
        int index,
        (IReadOnlyList<VideoSegmentModel> Segments, int Index) reordered)
    {
        Assert.Equal(segments, reordered.Segments);
        Assert.Equal(index, reordered.Index);
    }
}
