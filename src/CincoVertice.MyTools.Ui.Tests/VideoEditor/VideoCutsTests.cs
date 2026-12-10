using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoCutsTests
{
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    private static VideoSegmentModel Part(double start, double end) => new(S(start), S(end));

    // 0-4 and 6-10 of a 10 s file: 8 s, with 4-6 cut
    private static readonly IReadOnlyList<VideoSegmentModel> _twoParts = [Part(0, 4), Part(6, 10)];

    [Fact]
    public void Between_CutsThePartsAcrossEitherTime_AndDropsThoseOutside()
    {
        // 1 s to 5 s of the result: 1-4 of the first part, 6-7 of the second
        Assert.Equal([Part(1, 4), Part(6, 7)], VideoCuts.Between(_twoParts, S(1), S(5)));

        // Only inside the second part
        Assert.Equal([Part(7, 9)], VideoCuts.Between(_twoParts, S(5), S(7)));
    }

    [Fact]
    public void Gaps_AreWhatTheFileLeavesOut_BeforeBetweenAndAfterTheParts()
    {
        // 4-6 cut between the parts, at 4 s of the result
        Assert.Equal([new VideoGapModel(S(4), S(2))], VideoCuts.Gaps(_twoParts, S(10)));

        // 1 s before, 1.5 s between, 2 s after; a sped part's place is its time played
        IReadOnlyList<VideoSegmentModel> trimmed = [Part(1, 3) with { Speed = 2 }, Part(4.5, 8)];
        Assert.Equal(
            [new VideoGapModel(S(0), S(1)), new VideoGapModel(S(1), S(1.5)), new VideoGapModel(S(4.5), S(2))],
            VideoCuts.Gaps(trimmed, S(10)));

        // The whole file leaves nothing out
        Assert.Empty(VideoCuts.Gaps([Part(0, 10)], S(10)));
    }

    [Fact]
    public void Gaps_AreToldBetweenPartsOfTheSameFile_NotAcrossABlankOrAnotherFile()
    {
        // 0-4, a blank, 6-8, then 9-10 of another file: nothing across the blank or the other file
        IReadOnlyList<VideoSegmentModel> parts =
            [Part(0, 4), VideoSegmentModel.Blank(S(2)), Part(6, 8), Part(9, 10) with { File = "other.mp4" }];
        Assert.Empty(VideoCuts.Gaps(parts, S(10)));

        // The opened video's end after the last part, only when that part is of it
        Assert.Equal([new VideoGapModel(S(4), S(6))], VideoCuts.Gaps([Part(0, 4)], S(10)));
        Assert.Empty(VideoCuts.Gaps([Part(0, 4) with { File = "other.mp4" }], S(10)));
    }

    [Fact]
    public void WithSpeed_ABlank_HasNone()
    {
        IReadOnlyList<VideoSegmentModel> parts = [Part(0, 4), VideoSegmentModel.Blank(S(2))];

        Assert.Same(parts, VideoCuts.WithSpeed(parts, 1, 2));
    }

    [Theory]
    [InlineData(2.5, "2.50 s")]
    [InlineData(0.004, "0.00 s")]
    [InlineData(59.999, "1:00.00")]
    [InlineData(65.25, "1:05.25")]
    public void FormatLength_IsSecondsUnderAMinute(double seconds, string expected)
    {
        Assert.Equal(expected, VideoCuts.FormatLength(S(seconds)));
    }

    [Theory]
    [InlineData(0, "0:00.00")]
    [InlineData(65.25, "1:05.25")]
    [InlineData(3725.5, "1:02:05.50")]
    [InlineData(1.996, "0:02.00")]
    public void FormatPrecise_WritesHundredths(double seconds, string expected)
    {
        Assert.Equal(expected, VideoCuts.FormatPrecise(S(seconds)));
    }

    [Theory]
    [InlineData("65.5", 65.5)]
    [InlineData("1:05.25", 65.25)]
    [InlineData(" 1:05,25 ", 65.25)]
    [InlineData("1:02:05", 3725)]
    [InlineData("0:07", 7)]
    public void TryParse_ReadsSecondsMinutesAndHours(string text, double seconds)
    {
        Assert.True(VideoCuts.TryParse(text, out TimeSpan time));
        Assert.Equal(S(seconds), time);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-3")]
    [InlineData("1:75")]
    [InlineData("1:2:3:4")]
    [InlineData("1.5:00")]
    [InlineData("1::05")]
    public void TryParse_RefusesWhatIsntATime(string text)
    {
        Assert.False(VideoCuts.TryParse(text, out _));
    }

    [Fact]
    public void Between_TheWholeLength_IsTheSameList()
    {
        Assert.Same(_twoParts, VideoCuts.Between(_twoParts, S(0), S(8)));
    }

    [Fact]
    public void Between_DropsSliversShorterThanAPart_UnlessNothingElseIsLeft()
    {
        // 0.05 s of the first part, then 6-8 of the second
        Assert.Equal([Part(6, 8)], VideoCuts.Between(_twoParts, S(3.95), S(6)));
        Assert.Equal([Part(3, 3.05)], VideoCuts.Between(_twoParts, S(3), S(3.05)));
    }

    [Fact]
    public void Between_ReadsAFasterPartsTimesInTheFile()
    {
        // 0-8 of the file at 2x plays 4 s: 1 s to 3 s of it is 2-6 of the file
        IReadOnlyList<VideoSegmentModel> fast = [new VideoSegmentModel(S(0), S(8), 2)];

        Assert.Equal([new VideoSegmentModel(S(2), S(6), 2)], VideoCuts.Between(fast, S(1), S(3)));
    }

    [Fact]
    public void LengthAndStarts_AreThePartsOneAfterTheOther()
    {
        Assert.Equal(S(8), VideoCuts.LengthOf(_twoParts));
        Assert.Equal(S(0), VideoCuts.StartOf(_twoParts, 0));
        Assert.Equal(S(4), VideoCuts.StartOf(_twoParts, 1));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3, 0, 3)]
    [InlineData(4, 1, 6)]
    [InlineData(5, 1, 7)]
    [InlineData(8, 1, 10)]
    [InlineData(99, 1, 10)]
    [InlineData(-1, 0, 0)]
    public void At_GivesThePartPlaying_AndTheTimeInTheFile(double output, int index, double source)
    {
        Assert.Equal((index, S(source)), VideoCuts.At(_twoParts, S(output)));
    }

    [Fact]
    public void OutputOf_IsAtsOpposite()
    {
        Assert.Equal(S(5), VideoCuts.OutputOf(_twoParts, 1, S(7)));
        Assert.Equal(S(4), VideoCuts.OutputOf(_twoParts, 1, S(2)));
    }

    [Fact]
    public void Split_MakesThePartAtTheTimeTwo_There()
    {
        // Act: 5 s plays 7 s of the file
        IReadOnlyList<VideoSegmentModel> split = VideoCuts.Split(_twoParts, S(5));

        // Assert
        Assert.Equal([Part(0, 4), Part(6, 7), Part(7, 10)], split);
        Assert.Equal(VideoCuts.LengthOf(_twoParts), VideoCuts.LengthOf(split));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(4.05)]
    [InlineData(3.95)]
    [InlineData(8)]
    public void Split_AtAnEdge_OrNearerThanTheShortestPart_ChangesNothing(double output)
    {
        Assert.False(VideoCuts.CanSplit(_twoParts, S(output)));
        Assert.Same(_twoParts, VideoCuts.Split(_twoParts, S(output)));
    }

    [Fact]
    public void Delete_LeavesThePartOut_ButNeverTheLastOne()
    {
        Assert.Equal([Part(6, 10)], VideoCuts.Delete(_twoParts, 0));

        IReadOnlyList<VideoSegmentModel> one = [Part(0, 10)];
        Assert.Same(one, VideoCuts.Delete(one, 0));
    }

    [Fact]
    public void Trimmed_MovesAnEdge_BackOverWhatWasCutToo()
    {
        Assert.Equal([Part(1, 4), Part(6, 10)], VideoCuts.Trimmed(_twoParts, 0, true, S(1), S(10)));
        Assert.Equal([Part(0, 4), Part(5, 10)], VideoCuts.Trimmed(_twoParts, 1, true, S(5), S(10)));
        Assert.Equal([Part(0, 5), Part(6, 10)], VideoCuts.Trimmed(_twoParts, 0, false, S(5), S(10)));
    }

    [Fact]
    public void Trimmed_StaysInTheFile_AndNeverShorterThanTheShortestPart()
    {
        Assert.Equal(Part(0, 4), VideoCuts.Trimmed(_twoParts, 0, true, S(-3), S(10))[0]);
        Assert.Equal(Part(6, 10), VideoCuts.Trimmed(_twoParts, 1, false, S(12), S(10))[1]);
        Assert.Equal(new VideoSegmentModel(S(4) - VideoCuts.MinLength, S(4)),
            VideoCuts.Trimmed(_twoParts, 0, true, S(9), S(10))[0]);
        Assert.Equal(new VideoSegmentModel(S(6), S(6) + VideoCuts.MinLength),
            VideoCuts.Trimmed(_twoParts, 1, false, S(1), S(10))[1]);
    }

    // 0-4 as it is, then 6-10 twice as fast: 6 s
    private static readonly IReadOnlyList<VideoSegmentModel> _fastSecond = [Part(0, 4), new(S(6), S(10), 2)];

    [Fact]
    public void APartAtAnotherSpeed_PlaysInItsLengthOverItsSpeed()
    {
        Assert.Equal(S(6), VideoCuts.LengthOf(_fastSecond));
        Assert.Equal(S(4), _fastSecond[1].FileLength);
        Assert.Equal(S(2), _fastSecond[1].Duration);
        Assert.Equal(S(8), new VideoSegmentModel(S(0), S(2), 0.25).Duration);
    }

    [Theory]
    [InlineData(4, 1, 6)]
    [InlineData(5, 1, 8)]
    [InlineData(5.5, 1, 9)]
    [InlineData(6, 1, 10)]
    public void At_InAFasterPart_GoesThroughTheFileFaster(double output, int index, double source)
    {
        Assert.Equal((index, S(source)), VideoCuts.At(_fastSecond, S(output)));
        Assert.Equal(S(output), VideoCuts.OutputOf(_fastSecond, index, S(source)));
    }

    [Fact]
    public void Split_AndTrim_KeepThePartsSpeed()
    {
        // Act: 5 s plays 8 s of the file
        IReadOnlyList<VideoSegmentModel> split = VideoCuts.Split(_fastSecond, S(5));
        IReadOnlyList<VideoSegmentModel> trimmed = VideoCuts.Trimmed(_fastSecond, 1, true, S(5), S(10));

        // Assert
        Assert.Equal([Part(0, 4), new(S(6), S(8), 2), new(S(8), S(10), 2)], split);
        Assert.Equal(new VideoSegmentModel(S(5), S(10), 2), trimmed[1]);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3, 3, 0)]
    [InlineData(5, 6, 1)]
    [InlineData(6, 8, 1)]
    public void UnspedOf_IsTheTimeWithEveryPartAtItsOwnSpeed_AndOutputOfUnspedItsOpposite(double output, double unsped, int index)
    {
        // 0-4 as it is, then 6-10 twice as fast: 4 s of the second part take 2
        Assert.Equal(S(unsped), VideoCuts.UnspedOf(_fastSecond, S(output)));
        Assert.Equal((index, S(output)), VideoCuts.OutputOfUnsped(_fastSecond, S(unsped)));
    }

    [Fact]
    public void OutputOfUnsped_PastTheEnd_IsTheEnd()
    {
        Assert.Equal((1, S(6)), VideoCuts.OutputOfUnsped(_fastSecond, S(20)));
    }

    [Fact]
    public void WithSpeed_TakesOnlyTheSpeedsOffered()
    {
        Assert.Equal([Part(0, 4), new(S(6), S(10), 4)], VideoCuts.WithSpeed(_fastSecond, 1, 4));
        Assert.Same(_fastSecond, VideoCuts.WithSpeed(_fastSecond, 1, 2));
        Assert.Same(_fastSecond, VideoCuts.WithSpeed(_fastSecond, 1, 3));
        Assert.Same(_fastSecond, VideoCuts.WithSpeed(_fastSecond, 5, 4));
    }

    [Theory]
    [InlineData(2, "2×")]
    [InlineData(1.5, "1.5×")]
    [InlineData(0.25, "0.25×")]
    public void FormatSpeed_WritesTheTimes(double speed, string expected)
    {
        Assert.Equal(expected, VideoCuts.FormatSpeed(speed));
    }

    [Theory]
    [InlineData(0, "0:00.0")]
    [InlineData(9.96, "0:09.9")]
    [InlineData(65.34, "1:05.3")]
    [InlineData(3725.5, "1:02:05.5")]
    public void Format_WritesMinutesSecondsAndTenths(double seconds, string expected)
    {
        Assert.Equal(expected, VideoCuts.Format(S(seconds)));
    }
}
