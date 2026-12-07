using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoTextsTests
{
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    private static VideoTextModel Text(double start, double end, string text = "Beach") =>
        new(text, S(start), S(end), 0.5, 0.5, 0.07, "#FFFFFF", true);

    [Fact]
    public void New_IsAtThePlayhead_ForThreeSeconds_OrAsLongAsTheVideo()
    {
        Assert.Equal((S(1), S(4)), Times(VideoTexts.New(S(1), S(10))));
        Assert.Equal((S(7), S(10)), Times(VideoTexts.New(S(9), S(10))));
        Assert.Equal((S(0), S(2)), Times(VideoTexts.New(S(1), S(2))));
    }

    [Fact]
    public void Fitted_KeepsTimesInsideTheVideo_AndTheMiddleInThePicture()
    {
        Assert.Equal((S(0), S(3)), Times(VideoTexts.Fitted(Text(-2, 1), VideoTextEdge.None, S(10))));
        Assert.Equal((S(0), S(10)), Times(VideoTexts.Fitted(Text(2, 20), VideoTextEdge.None, S(10))));
        Assert.Equal((S(2.9), S(3)), Times(VideoTexts.Fitted(Text(5, 3), VideoTextEdge.Start, S(10))));
        Assert.Equal((S(2), S(10)), Times(VideoTexts.Fitted(Text(2, 30), VideoTextEdge.End, S(10))));

        VideoTextModel outside = VideoTexts.Fitted(Text(0, 1) with { X = -1, Y = 2, Size = 9 }, VideoTextEdge.None, S(10));
        Assert.Equal((0, 1, VideoTexts.MaxSize), (outside.X, outside.Y, outside.Size));
    }

    [Fact]
    public void VisibleAt_IsFromItsStart_UntilJustBeforeItsEnd()
    {
        VideoTextModel[] texts = [Text(0, 2), Text(1, 3), Text(5, 6)];

        Assert.Equal([0, 1], VideoTexts.VisibleAt(texts, S(1)));
        Assert.Equal([1], VideoTexts.VisibleAt(texts, S(2)));
        Assert.Empty(VideoTexts.VisibleAt(texts, S(4)));
    }

    [Fact]
    public void Rows_PutTextsShowingTogetherSideBySide_AndReuseARowOnceFree()
    {
        VideoTextModel[] texts = [Text(4, 6), Text(0, 2), Text(1, 5), Text(2, 3)];

        Assert.Equal([0, 0, 1, 0], VideoTexts.Rows(texts));
    }

    [Fact]
    public void Kept_LeavesOutEmptyTextsAndThosePastTheEnd_AndShortensThoseGoingPastIt()
    {
        VideoTextModel[] texts = [Text(0, 2), Text(1, 2, " "), Text(3, 8), Text(6, 7)];

        Assert.Equal([Text(0, 2), Text(3, 5)], VideoTexts.Kept(texts, S(5)));
    }

    private static (TimeSpan, TimeSpan) Times(VideoTextModel text) => (text.Start, text.End);
}
