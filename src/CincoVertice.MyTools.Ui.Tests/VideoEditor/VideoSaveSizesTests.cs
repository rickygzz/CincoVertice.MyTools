using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoSaveSizesTests
{
    private static readonly VideoInfoModel _recording = new(@"C:\Videos\trip.mp4", TimeSpan.FromSeconds(95), 1484, 708, 20)
    {
        Bytes = 2_831_155,
        Bitrate = 2_000_000,
    };

    private static readonly VideoInfoModel _fullHd = new(@"C:\Videos\lake.mp4", TimeSpan.FromSeconds(60), 1920, 1080, 30);

    private static readonly VideoSaveChoicesModel _choices = VideoSaveChoicesModel.Default;

    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void DialogOf_AnMp4_OffersTheVideosOwnSizeAndRate_ThenSmallerOnesOnly()
    {
        // Act
        VideoSaveDialogModel dialog = VideoSaveSizes.DialogOf(_recording, _choices, S(95));

        // Assert: heights under 708, widths in proportion and even
        Assert.Equal(
            [(0, "Original (1484 × 708)"), (480, "1006 × 480"), (360, "754 × 360"), (240, "504 × 240")],
            dialog.Sizes);
        Assert.Equal([(0, "Original (20 fps)"), (15, "15 fps"), (10, "10 fps")], dialog.FrameRates);
        Assert.Contains(dialog.Qualities, quality => quality.Value == VideoSaveQuality.LikeOriginal);
        Assert.Equal("trip.mp4 is 2.7 MB. What you save plays 1:35.00.", dialog.About);
    }

    [Fact]
    public void DialogOf_OffersAGifItsOwnWidthsAndRates_AndKeepsTheFormatChosen()
    {
        // Act
        VideoSaveDialogModel dialog = VideoSaveSizes.DialogOf(_recording, _choices with { IsGif = true }, S(95));

        // Assert
        Assert.True(dialog.Choices.IsGif);
        Assert.Equal([0, 1280, 960, 800, 640, 480, 320], dialog.GifSizes.Select(size => size.Value));
        Assert.Equal("800 × 382", dialog.GifSizes.Single(size => size.Value == 800).Label);
        Assert.Equal([20, 15, 12, 10, 8, 5], dialog.GifFrameRates.Select(rate => rate.Value));
        Assert.Equal(800, dialog.Choices.GifWidth);
    }

    [Fact]
    public void DialogOf_ChoicesThisVideoDoesntHave_GoBackToItsOwn()
    {
        // Arrange: chosen for a larger video, and like the original of one whose rate was known
        VideoSaveChoicesModel choices =
            _choices with { Height = 1080, FramesPerSecond = 30, Quality = VideoSaveQuality.LikeOriginal, GifFramesPerSecond = 7 };

        // Act: a video smaller, slower, and without a rate it says
        VideoSaveDialogModel dialog = VideoSaveSizes.DialogOf(_recording with { Bitrate = 0 }, choices, S(95));

        // Assert
        Assert.Equal(0, dialog.Choices.Height);
        Assert.Equal(0, dialog.Choices.FramesPerSecond);
        Assert.Equal(VideoSaveQuality.Best, dialog.Choices.Quality);
        Assert.Equal(10, dialog.Choices.GifFramesPerSecond);
        Assert.DoesNotContain(dialog.Qualities, quality => quality.Value == VideoSaveQuality.LikeOriginal);
    }

    [Fact]
    public void OptionsOf_Best_IsWindowsOwnRateForTheHeight_AsSavesWereBefore()
    {
        // Act
        VideoSaveOptionsModel own = VideoSaveSizes.OptionsOf(_fullHd, _choices, S(60));
        VideoSaveOptionsModel smaller = VideoSaveSizes.OptionsOf(_fullHd, _choices with { Height = 720 }, S(60));

        // Assert
        Assert.Equal(new VideoSaveOptionsModel(1920, 1080, 0, 18_000_000, 192_000), own);
        Assert.Equal(new VideoSaveOptionsModel(1280, 720, 0, 9_000_000, 192_000), smaller);
    }

    [Fact]
    public void OptionsOf_EachQualityDown_TakesFewerBits_AndALowerRateFewerStill()
    {
        // Act
        long Bitrate(VideoSaveQuality quality, int rate = 0) =>
            VideoSaveSizes.OptionsOf(_fullHd, _choices with { Quality = quality, FramesPerSecond = rate }, S(60)).VideoBitrate;

        // Assert
        Assert.True(Bitrate(VideoSaveQuality.Best) > Bitrate(VideoSaveQuality.High));
        Assert.True(Bitrate(VideoSaveQuality.High) > Bitrate(VideoSaveQuality.Medium));
        Assert.True(Bitrate(VideoSaveQuality.Medium) > Bitrate(VideoSaveQuality.Small));
        Assert.Equal(Bitrate(VideoSaveQuality.Medium) / 2, Bitrate(VideoSaveQuality.Medium, 15));
        Assert.Equal(15, VideoSaveSizes.OptionsOf(_fullHd, _choices with { FramesPerSecond = 15 }, S(60)).FramesPerSecond);
    }

    [Fact]
    public void OptionsOf_LikeTheOriginal_IsItsRate_ForTheSizeAndRateChosen()
    {
        // Act
        VideoSaveOptionsModel same = VideoSaveSizes.OptionsOf(
            _recording, _choices with { Quality = VideoSaveQuality.LikeOriginal }, S(95));
        VideoSaveOptionsModel half = VideoSaveSizes.OptionsOf(
            _recording, _choices with { Quality = VideoSaveQuality.LikeOriginal, FramesPerSecond = 10 }, S(95));

        // Assert
        Assert.Equal(2_000_000, same.VideoBitrate);
        Assert.Equal(1_000_000, half.VideoBitrate);
    }

    [Fact]
    public void OptionsOf_FitInASize_TakesAtMostThatSize_WithItsSound()
    {
        // Arrange
        VideoSaveChoicesModel choices = _choices with { Quality = VideoSaveQuality.FitSize, TargetMegabytes = 25 };

        // Act
        VideoSaveOptionsModel options = VideoSaveSizes.OptionsOf(_fullHd, choices, S(100));
        long most = VideoSaveSizes.MostBytes(options, S(100), withAudio: true);

        // Assert: a little under, for the file's own data
        Assert.InRange(most, 24 * VideoSaveSizes.Megabyte, 25 * VideoSaveSizes.Megabyte);
        Assert.Null(VideoSaveSizes.TooSmall(choices, S(100)));
    }

    [Fact]
    public void TooSmall_SaysTheLeastThatFits()
    {
        // Arrange: a megabyte for ten minutes
        VideoSaveChoicesModel choices = _choices with { Quality = VideoSaveQuality.FitSize, TargetMegabytes = 1 };

        // Act
        double? least = VideoSaveSizes.TooSmall(choices, S(600));

        // Assert: the fewest bits a second, and the sound's
        Assert.Equal(14.5, least);
        Assert.Null(VideoSaveSizes.TooSmall(choices with { TargetMegabytes = 14.5 }, S(600)));
        Assert.Null(VideoSaveSizes.TooSmall(choices with { Quality = VideoSaveQuality.Small }, S(600)));
    }

    [Fact]
    public void OptionsOf_AGif_IsItsWidthAndRate_NeverWiderThanTheVideo()
    {
        // Act
        VideoSaveOptionsModel narrower = VideoSaveSizes.OptionsOf(_fullHd, _choices with { IsGif = true, GifWidth = 800, GifFramesPerSecond = 12 }, S(60));
        VideoSaveOptionsModel own = VideoSaveSizes.OptionsOf(_fullHd, _choices with { IsGif = true, GifWidth = 0 }, S(60));
        VideoSaveOptionsModel wider = VideoSaveSizes.OptionsOf(_recording, _choices with { IsGif = true, GifWidth = 1920 }, S(60));

        // Assert
        Assert.Equal(new VideoSaveOptionsModel(800, 450, 12, 0, 0), narrower);
        Assert.Equal((1920, 1080), (own.Width, own.Height));
        Assert.Equal((1484, 708), (wider.Width, wider.Height));
    }

    [Fact]
    public void Estimate_IsTheSampleARateForTheLength_AndTheSoundAllItsBits()
    {
        // Arrange
        var options = new VideoSaveOptionsModel(1280, 720, 0, 9_000_000, 192_000);

        // Act
        long withSound = VideoSaveSizes.Estimate(options, S(10), withAudio: true, bytesPerSecond: 100_000);
        long silent = VideoSaveSizes.Estimate(options, S(10), withAudio: false, bytesPerSecond: 100_000);

        // Assert
        Assert.Equal(1_240_000, withSound);
        Assert.Equal(1_000_000, silent);
        Assert.Equal(11_490_000, VideoSaveSizes.MostBytes(options, S(10), withAudio: true));
    }

    [Theory]
    [InlineData(500, "1 KB")]
    [InlineData(850 * 1024, "850 KB")]
    [InlineData(13_002_342, "12.4 MB")]
    [InlineData(157_286_400, "150 MB")]
    [InlineData(2_147_483_648, "2.0 GB")]
    public void FormatSize_WritesItAsExplorerDoes(long bytes, string expected) =>
        Assert.Equal(expected, VideoSaveSizes.FormatSize(bytes));

    [Fact]
    public void Samples_OfAShortVideo_AreItsPiecesWhole_WithoutBlanks()
    {
        // Arrange
        VideoSegmentModel[] pieces =
        [
            new(S(0), S(2)),
            new(S(0), S(1)) { IsBlank = true },
            new(S(5), S(8)),
        ];

        // Act
        IReadOnlyList<(int Piece, TimeSpan Start, TimeSpan End)> samples = VideoSaveSizes.Samples(pieces);

        // Assert
        Assert.Equal([(0, S(0), S(2)), (2, S(5), S(8))], samples);
    }

    [Fact]
    public void Samples_OfALongerOne_AreThreeStretches_FromItsStartMiddleAndEnd_InTheirFiles()
    {
        // Arrange: 30 s played, the second part twice as fast
        VideoSegmentModel[] pieces =
        [
            new(S(0), S(10)),
            new(S(20), S(40), 2),
            new(S(50), S(60)),
        ];

        // Act
        IReadOnlyList<(int Piece, TimeSpan Start, TimeSpan End)> samples = VideoSaveSizes.Samples(pieces);

        // Assert: at 5, 15 and 25 s of what plays; 15 s is 5 s into the fast part, 10 s into its file
        Assert.Equal([(0, S(4), S(6)), (1, S(29), S(31)), (2, S(54), S(56))], samples);
    }

    [Fact]
    public void Samples_NearAPiecesEdge_StayInsideIt()
    {
        // Arrange: 7 s played, the middle third's middle half a second into a short part
        VideoSegmentModel[] pieces =
        [
            new(S(0), S(3)),
            new(S(10), S(11.5)),
            new(S(20), S(22.5)),
        ];

        // Act
        IReadOnlyList<(int Piece, TimeSpan Start, TimeSpan End)> samples = VideoSaveSizes.Samples(pieces);

        // Assert: at 1.17, 3.5 and 5.83 s of what plays; the second's stretch starts where its part does, being shorter
        Assert.Equal(
            [(0, 167, 2167), (1, 10_000, 11_500), (2, 20_333, 22_333)],
            samples.Select(sample => (sample.Piece, (long)Math.Round(sample.Start.TotalMilliseconds), (long)Math.Round(sample.End.TotalMilliseconds))));
    }
}
