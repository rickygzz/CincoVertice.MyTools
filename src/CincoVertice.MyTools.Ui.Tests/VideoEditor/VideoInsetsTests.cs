using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoInsetsTests
{
    [Fact]
    public void BoxOf_IsInItsCorner_AMarginFromTheEdges_InThePartsOwnProportions()
    {
        // A 16:9 part a third as wide as a 1920 by 1080 picture, at the bottom right: 32.4 pixels in from both edges
        (double x, double y, double width, double height) = VideoInsets.BoxOf(
            new VideoInsetModel(VideoCorner.BottomRight, VideoInsetModel.Medium), 1920, 1080, 1280, 720);
        Assert.Equal(640, width, 3);
        Assert.Equal(360, height, 3);
        Assert.Equal(1920 - 32.4 - 640, x, 3);
        Assert.Equal(1080 - 32.4 - 360, y, 3);

        // At the top left: the margin from the top and the left
        (x, y, _, _) = VideoInsets.BoxOf(new VideoInsetModel(VideoCorner.TopLeft, VideoInsetModel.Small), 1920, 1080, 1280, 720);
        Assert.Equal((32.4, 32.4), (Math.Round(x, 3), Math.Round(y, 3)));

        // A standing part half as wide would be higher than the picture: as high as it has room for, narrower
        (_, y, width, height) = VideoInsets.BoxOf(
            new VideoInsetModel(VideoCorner.TopRight, VideoInsetModel.Large), 1920, 1080, 720, 1280);
        Assert.Equal(1080 - 2 * 32.4, height, 3);
        Assert.Equal(height * 720 / 1280, width, 3);
        Assert.Equal(32.4, y, 3);
    }
}
