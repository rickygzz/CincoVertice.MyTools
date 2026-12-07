using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoSoundsTests
{
    private const string Music = @"C:\Music\beach.mp3";

    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    // 10 s of a 30 s file, from 2 s of the video and 5 s into the file
    private static readonly VideoSoundModel _sound = new(Music, S(2), S(12), S(5), S(30));

    [Fact]
    public void New_StartsAtThePlayhead_AndEndsWithTheFileOrTheVideo()
    {
        Assert.Equal(new VideoSoundModel(Music, S(4), S(10), S(0), S(30)), VideoSounds.New(Music, S(30), S(4), S(10)));
        Assert.Equal(new VideoSoundModel(Music, S(1), S(4), S(0), S(3)), VideoSounds.New(Music, S(3), S(1), S(10)));
        Assert.Equal(S(10) - VideoCuts.MinLength, VideoSounds.New(Music, S(3), S(10), S(10)).Start);
    }

    [Fact]
    public void Fitted_AStartDragged_KeepsWhatPlaysAtItsEnd_AndStopsAtTheFilesStart()
    {
        // 1 s earlier: 1 s earlier in the file too
        Assert.Equal(_sound with { Start = S(1), FileStart = S(4) }, VideoSounds.Fitted(_sound with { Start = S(1), FileStart = S(4) }, VideoTextEdge.Start, S(20)));

        // Further back than the file's start: there, 7 s before its end
        Assert.Equal(_sound with { Start = S(0), FileStart = S(3) }, VideoSounds.Fitted(_sound with { Start = S(-9), FileStart = S(-6) }, VideoTextEdge.Start, S(20)));

        // Past its end
        VideoSoundModel late = VideoSounds.Fitted(_sound with { Start = S(15), FileStart = S(18) }, VideoTextEdge.Start, S(20));
        Assert.Equal(S(12) - VideoCuts.MinLength, late.Start);
        Assert.Equal(S(15) - VideoCuts.MinLength, late.FileStart);
    }

    [Fact]
    public void Fitted_AnEndDragged_StaysInsideTheFileAndTheVideo()
    {
        // The file has 25 s from where it starts
        Assert.Equal(S(27), VideoSounds.Fitted(_sound with { End = S(40) }, VideoTextEdge.End, S(60)).End);
        Assert.Equal(S(15), VideoSounds.Fitted(_sound with { End = S(40) }, VideoTextEdge.End, S(15)).End);
        Assert.Equal(S(2) + VideoCuts.MinLength, VideoSounds.Fitted(_sound with { End = S(0) }, VideoTextEdge.End, S(15)).End);
    }

    [Fact]
    public void Fitted_MovedAsAWhole_KeepsItsLengthAndItsFile()
    {
        Assert.Equal(_sound with { Start = S(10), End = S(20) }, VideoSounds.Fitted(_sound with { Start = S(14), End = S(24) }, VideoTextEdge.None, S(20)));
        Assert.Equal(_sound with { Start = S(0), End = S(10) }, VideoSounds.Fitted(_sound with { Start = S(-3), End = S(7) }, VideoTextEdge.None, S(20)));
    }

    [Fact]
    public void Kept_LeavesOutWhatStartsAfterTheEnd_AndShortensWhatGoesPast()
    {
        IReadOnlyList<VideoSoundModel> kept = VideoSounds.Kept([_sound, _sound with { Start = S(9), End = S(11) }], S(8));

        Assert.Equal([_sound with { End = S(8) }], kept);
    }

    [Fact]
    public void Rows_PutSoundsAtTheSameTimeSideBySide()
    {
        Assert.Equal([0, 1, 0], VideoSounds.Rows([_sound, _sound with { Start = S(5) }, _sound with { Start = S(12), End = S(14) }]));
    }

    [Theory]
    [InlineData(1, "100%")]
    [InlineData(0.25, "25%")]
    [InlineData(0, "Off")]
    public void FormatVolume_WritesAPercentage_OrOff(double volume, string expected)
    {
        Assert.Equal(expected, VideoSounds.FormatVolume(volume));
    }
}
