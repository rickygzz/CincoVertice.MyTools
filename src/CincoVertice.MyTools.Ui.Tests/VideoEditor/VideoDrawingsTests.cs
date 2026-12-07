using System.Drawing;
using CincoVertice.MyTools.Ui.Snipping.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoDrawingsTests
{
    private static readonly IReadOnlyList<AnnotationModel> _arrow =
        [new ArrowAnnotationModel(new Point(10, 20), new Point(110, 70), Color.Red, 4)];

    private static readonly VideoDrawingModel _drawing = new(_arrow, S(2), S(5));

    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void New_IsAtThePlayheadForThreeSeconds_FromEarlierNearTheEnd()
    {
        Assert.Equal(new VideoDrawingModel(_arrow, S(4), S(7)), VideoDrawings.New(_arrow, S(4), S(10)));
        Assert.Equal(new VideoDrawingModel(_arrow, S(7), S(10)), VideoDrawings.New(_arrow, S(9), S(10)));
        Assert.Equal(new VideoDrawingModel(_arrow, S(0), S(2)), VideoDrawings.New(_arrow, S(1), S(2)));
    }

    [Fact]
    public void Fitted_KeepsItInTheVideo_AndItsEndsApart()
    {
        Assert.Equal((S(0), S(5)), Times(VideoDrawings.Fitted(_drawing with { Start = S(-1) }, VideoTextEdge.Start, S(10))));
        Assert.Equal(S(5) - VideoCuts.MinLength, VideoDrawings.Fitted(_drawing with { Start = S(8) }, VideoTextEdge.Start, S(10)).Start);
        Assert.Equal(S(10), VideoDrawings.Fitted(_drawing with { End = S(30) }, VideoTextEdge.End, S(10)).End);
        Assert.Equal((S(7), S(10)), Times(VideoDrawings.Fitted(_drawing with { Start = S(9), End = S(12) }, VideoTextEdge.None, S(10))));
    }

    [Fact]
    public void Moved_MovesWhatIsDrawn_AndKeepsItsTimes()
    {
        VideoDrawingModel moved = VideoDrawings.Moved(_drawing, new Size(5, -10));

        Assert.Equal(new ArrowAnnotationModel(new Point(15, 10), new Point(115, 60), Color.Red, 4), moved.Annotations[0]);
        Assert.Equal((S(2), S(5)), Times(moved));
    }

    [Fact]
    public void VisibleAtAndRows_FollowTheirTimes()
    {
        IReadOnlyList<VideoDrawingModel> drawings = [_drawing, _drawing with { Start = S(4), End = S(6) }];

        Assert.Equal([0], VideoDrawings.VisibleAt(drawings, S(3)));
        Assert.Equal([0, 1], VideoDrawings.VisibleAt(drawings, S(4.5)));
        Assert.Empty(VideoDrawings.VisibleAt(drawings, S(6)));
        Assert.Equal([0, 1], VideoDrawings.Rows(drawings));
    }

    [Fact]
    public void Kept_LeavesOutTheEmptyAndThoseAfterTheEnd_AndShortensWhatGoesPast()
    {
        IReadOnlyList<VideoDrawingModel> kept = VideoDrawings.Kept(
            [_drawing, _drawing with { Annotations = [] }, _drawing with { Start = S(9), End = S(12) }],
            S(4));

        Assert.Equal([_drawing with { End = S(4) }], kept);
    }

    private static (TimeSpan Start, TimeSpan End) Times(VideoDrawingModel drawing) => (drawing.Start, drawing.End);
}
