using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoFadesTests
{
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    private static VideoSegmentModel Part(double start, double end, double fadeIn = 0, double fadeOut = 0) =>
        new(S(start), S(end)) { FadeIn = S(fadeIn), FadeOut = S(fadeOut) };

    [Fact]
    public void Of_TwoPartsThatMeet_DipToBlackBetweenThem_AndTheSoundIsntOneOfTheirs()
    {
        // Arrange: 0-4 fading out for a second, then 4-10 fading in for a second
        IReadOnlyList<VideoSegmentModel> segments = [Part(0, 4, fadeOut: 1), Part(4, 10, fadeIn: 1)];

        // Act
        IReadOnlyList<VideoFadeModel> fades = VideoFades.Of(segments, []);

        // Assert
        Assert.Equal(
            [new VideoFadeModel(S(3), S(4), S(3), S(4), false, false), new VideoFadeModel(S(4), S(5), S(4), S(5), true, false)],
            fades);
        Assert.Equal(0, VideoFades.DarknessAt(fades, S(2.9)));
        Assert.Equal(0.5, VideoFades.DarknessAt(fades, S(3.5)), 6);
        Assert.Equal(1, VideoFades.DarknessAt(fades, S(4)), 6);
        Assert.Equal(0.5, VideoFades.DarknessAt(fades, S(4.5)), 6);
        Assert.Equal(0, VideoFades.DarknessAt(fades, S(5)));
    }

    [Fact]
    public void Of_AtTheVideosStartAndEnd_FadesTheSoundsAddedToo()
    {
        IReadOnlyList<VideoFadeModel> fades = VideoFades.Of([Part(0, 10, fadeIn: 2, fadeOut: 3)], []);

        Assert.Equal(
            [new VideoFadeModel(S(0), S(2), S(0), S(2), true, true), new VideoFadeModel(S(7), S(10), S(7), S(10), false, true)],
            fades);
    }

    [Fact]
    public void Of_APartOfTheSecondTrackOverTheWholePicture_HidesTheFirstsFade_AndFadesItself()
    {
        // Arrange: the first track fades out from 6 to 10; the second covers 8-12 and fades in for a second; a small
        // part fades too, and hides nothing
        IReadOnlyList<VideoSegmentModel> segments = [Part(0, 10, fadeOut: 4)];
        IReadOnlyList<VideoOverlayModel> overlays =
        [
            new(Part(0, 4, fadeIn: 1), S(8)),
            new(Part(0, 1, fadeIn: 1), S(6.5)) { Inset = VideoInsetModel.Default },
        ];

        // Act
        IReadOnlyList<VideoFadeModel> fades = VideoFades.Of(segments, overlays);

        // Assert: the first track's fade keeps its ramp, so it's as dark as it would be at 7.9, then the second's
        Assert.Equal(
            [new VideoFadeModel(S(6), S(8), S(6), S(10), false, false), new VideoFadeModel(S(8), S(9), S(8), S(9), true, false)],
            fades);
        Assert.Equal(0.475, VideoFades.DarknessAt(fades, S(7.9)), 6);
        Assert.Equal(0.5, VideoFades.DarknessAt(fades, S(8.5)), 6);
        Assert.Equal(0, VideoFades.DarknessAt(fades, S(9.5)));
    }

    [Fact]
    public void LengthsOf_NeverMoreThanThePartPlays_TheFadeInFirst_AtItsSpeed()
    {
        Assert.Equal((S(1), S(0)), VideoFades.LengthsOf(Part(0, 1, fadeIn: 3, fadeOut: 3)));
        Assert.Equal((S(0.5), S(0.5)), VideoFades.LengthsOf(Part(0, 1, fadeIn: 0.5, fadeOut: 3)));
        Assert.Equal((S(2), S(0)), VideoFades.LengthsOf(Part(0, 4, fadeIn: 3) with { Speed = 2 }));
        Assert.Equal(S(1.5), VideoFades.Longest(Part(0, 2, fadeIn: 0.5), isIn: false));
    }

    [Fact]
    public void Steps_AFrameAtATime_AsDarkAsTheirMiddle_NoneWhereItIsntDark()
    {
        // Act: a second fading in
        IReadOnlyList<(TimeSpan Start, TimeSpan End, double Darkness)> steps =
            VideoFades.Steps(VideoFades.Of([Part(0, 10, fadeIn: 1)], []));

        // Assert
        Assert.Equal(30, steps.Count);
        Assert.Equal(TimeSpan.Zero, steps[0].Start);
        Assert.Equal(VideoFades.Step, steps[0].End);
        Assert.Equal(1 - 1.0 / 60, steps[0].Darkness, 3);
        Assert.Equal(1.0 / 60, steps[^1].Darkness, 3);
        Assert.All(steps.Zip(steps.Skip(1)), pair => Assert.True(pair.First.Darkness > pair.Second.Darkness));
        Assert.All(steps.Zip(steps.Skip(1)), pair => Assert.Equal(pair.First.End, pair.Second.Start));
    }

    [Fact]
    public void Piece_KeepsAFadeOnlyOnTheEndsItShares()
    {
        VideoSegmentModel part = Part(0, 10, fadeIn: 1, fadeOut: 2);

        Assert.Equal(Part(0, 4, fadeIn: 1), part.Piece(S(0), S(4)));
        Assert.Equal(Part(4, 10, fadeOut: 2), part.Piece(S(4), S(10)));
        Assert.Equal(Part(2, 8), part.Piece(S(2), S(8)));
    }

    [Fact]
    public void Split_ThePieces_KeepTheFadesOfTheirEnds()
    {
        IReadOnlyList<VideoSegmentModel> split = VideoCuts.Split([Part(0, 10, fadeIn: 1, fadeOut: 2)], S(5));

        Assert.Equal([Part(0, 5, fadeIn: 1), Part(5, 10, fadeOut: 2)], split);
    }
}
