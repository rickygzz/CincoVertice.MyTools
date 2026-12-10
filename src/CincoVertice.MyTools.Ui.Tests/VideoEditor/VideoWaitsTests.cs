using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoWaitsTests
{
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    private static VideoSegmentModel Part(double start, double end, double speed = 1) => new(S(start), S(end), speed);

    // A sample of one grey
    private static byte[] Grey(byte value) => [value, value, value, value];

    [Fact]
    public void SampleTimes_StepThroughThePartsOfTheVideoOpened_AtTheirOwnSpeed_ToTheirLastFrame()
    {
        IReadOnlyList<VideoSegmentModel> segments =
        [
            Part(0, 1.2),
            Part(2, 3, 2),
            VideoSegmentModel.Blank(S(1)),
            new VideoSegmentModel(S(0), S(1)) { File = @"C:\b.mp4" },
            Part(5, 5.5),
        ];

        Assert.Equal(
            [(0, S(0)), (0, S(0.5)), (0, S(1)), (0, S(1.199)), (4, S(5)), (4, S(5.499))],
            VideoWaits.SampleTimes(segments));
    }

    [Fact]
    public void IsSame_AllowsTheEncodersNoise_ButNotAPixelChanged()
    {
        Assert.True(VideoWaits.IsSame([10, 200, 30], [30, 180, 30]));
        Assert.False(VideoWaits.IsSame([10, 200, 30], [10, 200, 90]));
        Assert.False(VideoWaits.IsSame([10, 200], [10, 200, 30]));
    }

    [Fact]
    public void Find_GivesEachRunOfTheSamePicture_InItsPart()
    {
        // Part 0: changes, then still from 1 s to 3 s; part 1: still across all of it, but apart from part 0
        IReadOnlyList<(int, TimeSpan)> samples =
        [
            (0, S(0)), (0, S(0.5)), (0, S(1)), (0, S(1.5)), (0, S(2)), (0, S(2.5)), (0, S(3)),
            (1, S(10)), (1, S(10.5)), (1, S(11)),
        ];
        IReadOnlyList<byte[]> pictures =
        [
            Grey(0), Grey(100), Grey(200), Grey(200), Grey(210), Grey(200), Grey(200),
            Grey(200), Grey(200), Grey(200),
        ];

        Assert.Equal(
            [new VideoWaitModel(0, S(1), S(3)), new VideoWaitModel(1, S(10), S(11))],
            VideoWaits.Find(samples, pictures));
    }

    [Fact]
    public void Applied_SpeedsUpTheWaits_KeepingTheirEnds_FromTheLast()
    {
        // Two waits in the one part: 2-6 s and 10-20 s of 0-30 s
        IReadOnlyList<VideoSegmentModel> segments = [Part(0, 30)];
        IReadOnlyList<VideoWaitModel> waits = [new(0, S(2), S(6)), new(0, S(10), S(20))];

        IReadOnlyList<VideoSegmentModel> sped = VideoWaits.Applied(segments, waits, VideoWaitOptionsModel.Default);

        Assert.Equal(
            [Part(0, 2.5), Part(2.5, 5.5, 8), Part(5.5, 10.5), Part(10.5, 19.5, 8), Part(19.5, 30)],
            sped);
    }

    [Fact]
    public void Applied_Cuts_LeavesShortWaitsAlone_AndTakesAPieceTooShortWithTheWait()
    {
        // 0.5-3 s (2.5 s), 4-5 s (too short to change) and 8-10.45 s, half a second of each end kept
        IReadOnlyList<VideoSegmentModel> segments = [Part(0, 10.5)];
        IReadOnlyList<VideoWaitModel> waits = [new(0, S(0.5), S(3)), new(0, S(4), S(5)), new(0, S(8), S(10.45))];
        VideoWaitOptionsModel cut = VideoWaitOptionsModel.Default with { Cut = true };

        Assert.Equal([Part(0, 1), Part(2.5, 8.5), Part(9.95, 10.5)], VideoWaits.Applied(segments, waits, cut));

        // Nothing kept: the 0.05 s after the last is too short to stay, and goes with it
        Assert.Equal(
            [Part(0, 0.5), Part(3, 8)],
            VideoWaits.Applied(segments, waits, cut with { Keep = TimeSpan.Zero }));
    }

    [Fact]
    public void Applied_NeverCutsTheWholeVideo()
    {
        IReadOnlyList<VideoSegmentModel> segments = [Part(0, 10)];
        VideoWaitOptionsModel cut = VideoWaitOptionsModel.Default with { Cut = true, Keep = TimeSpan.Zero };

        Assert.Same(segments, VideoWaits.Applied(segments, [new(0, S(0), S(10))], cut));
    }

    [Fact]
    public void OutputOf_And_Describe_UseTheTimeline()
    {
        IReadOnlyList<VideoSegmentModel> segments = [Part(0, 4), Part(10, 30)];
        IReadOnlyList<VideoWaitModel> waits = [new(1, S(12), S(22))];

        Assert.Equal((S(6), S(16)), VideoWaits.OutputOf(segments, waits[0]));
        Assert.Equal(
            "1 wait, 10.00 s in all: the video gets 7.88 s shorter.",
            VideoWaits.Describe(segments, waits, VideoWaitOptionsModel.Default));
        Assert.Equal(
            "No wait of 20.00 s or more.",
            VideoWaits.Describe(segments, waits, VideoWaitOptionsModel.Default with { MinLength = S(20) }));
    }
}
