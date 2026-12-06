using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using CincoVertice.MyTools.Ui.Win.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Diagramming;

public sealed class DiagramTurnRendererTests
{
    // Twice as wide as high, its left half black
    private const string HalfBlack =
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 2 1\"><rect width=\"1\" height=\"1\" fill=\"#000\"/></svg>";

    private static readonly DiagramStyleModel _style = new(Color.Empty, Color.Black, 0, false, Color.Black, 14);

    private static DiagramShapeModel Image() => new(
        1,
        DiagramShapeKind.Image,
        new Rectangle(20, 40, 80, 40),
        string.Empty,
        _style,
        Image: DiagramSvgImage.Prepare(HalfBlack));

    private static bool IsDark(Bitmap image, int x, int y) => image.GetPixel(x, y).GetBrightness() < 0.5f;

    private static Bitmap Drawn(DiagramShapeModel shape)
    {
        var image = new Bitmap(140, 140);

        using Graphics graphics = Graphics.FromImage(image);
        graphics.Clear(Color.White);
        DiagramRenderer.DrawDiagram(graphics, new DiagramModel([shape], []), new HashSet<int>(), 1);

        return image;
    }

    [Fact]
    public void AnImage_Mirrored_HasItsBlackHalfOnTheRight()
    {
        // Act
        using Bitmap upright = Drawn(Image());
        using Bitmap mirrored = Drawn(DiagramTurn.Flipped(Image(), horizontally: true));

        // Assert
        Assert.Equal((true, false), (IsDark(upright, 35, 60), IsDark(upright, 85, 60)));
        Assert.Equal((false, true), (IsDark(mirrored, 35, 60), IsDark(mirrored, 85, 60)));
    }

    [Fact]
    public void AnImage_RotatedRight_StandsUp_WithItsBlackHalfAtTheTop()
    {
        // Arrange: its box is now 40 by 80, from (40, 20)
        DiagramShapeModel turned = DiagramTurn.Rotated(Image(), clockwise: true);

        // Act
        using Bitmap drawn = Drawn(turned);

        // Assert
        Assert.Equal(new Rectangle(40, 20, 40, 80), turned.Bounds);
        Assert.Equal((true, false), (IsDark(drawn, 60, 35), IsDark(drawn, 60, 85)));
        Assert.False(IsDark(drawn, 30, 60));
    }
}
