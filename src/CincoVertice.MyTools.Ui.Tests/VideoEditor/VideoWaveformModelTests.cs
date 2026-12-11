using CincoVertice.MyTools.Ui.VideoEditor.Models;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoWaveformModelTests
{
    // Ten slots a second: 0.0 to 0.1 s is 0, 0.1 to 0.2 s is 51, ...
    private static readonly VideoWaveformModel _wave = new(10, [0, 51, 255, 102, 0]);

    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Theory]
    [InlineData(0.0, 0.1, 0.0)]
    [InlineData(0.1, 0.2, 0.2)]
    [InlineData(0.0, 0.5, 1.0)]
    [InlineData(0.3, 0.5, 0.4)]
    public void PeakBetween_IsTheLoudestSlotOfTheStretch(double from, double to, double expected) =>
        Assert.Equal(expected, _wave.PeakBetween(S(from), S(to)), 3);

    [Fact]
    public void PeakBetween_AStretchShorterThanASlot_IsTheSlotItStartsIn() =>
        Assert.Equal(1.0, _wave.PeakBetween(S(0.21), S(0.22)), 3);

    [Fact]
    public void PeakBetween_OutsideTheFile_IsSilent()
    {
        Assert.Equal(0, _wave.PeakBetween(S(2), S(3)));
        Assert.Equal(0, _wave.PeakBetween(S(-1), S(-0.5)));
    }
}
