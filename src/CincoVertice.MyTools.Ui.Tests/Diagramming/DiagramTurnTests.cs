using System.Drawing;
using System.Xml.Linq;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Diagramming;

public sealed class DiagramTurnTests
{
    private static readonly DiagramStyleModel _style = new(
        Color.White, Color.FromArgb(64, 64, 64), 2, false, Color.Black, 14);

    private static DiagramShapeModel Shape(DiagramShapeKind kind, int width = 100, int height = 50) =>
        new(1, kind, new Rectangle(0, 0, width, height), "Text", _style);

    [Fact]
    public void Rotated_SwapsTheBoxAroundItsMiddle_AndFourTimesIsWhereItStarted()
    {
        // Arrange
        DiagramShapeModel shape = Shape(DiagramShapeKind.Parallelogram, 101, 50);

        // Act
        DiagramShapeModel once = DiagramTurn.Rotated(shape, clockwise: true);
        DiagramShapeModel four = Enumerable.Range(0, 3).Aggregate(once, (turned, _) => DiagramTurn.Rotated(turned, true));
        DiagramShapeModel back = DiagramTurn.Rotated(once, clockwise: false);

        // Assert
        Assert.Equal((new Rectangle(25, -25, 50, 101), 1), (once.Bounds, once.QuarterTurns));
        Assert.Equal(shape, four);
        Assert.Equal(shape, back);
    }

    [Fact]
    public void Flips_TwiceAreNone_AndBothAreAHalfTurn()
    {
        // Arrange
        DiagramShapeModel shape = Shape(DiagramShapeKind.Document);

        // Act
        DiagramShapeModel twice = DiagramTurn.Flipped(DiagramTurn.Flipped(shape, true), true);
        DiagramShapeModel both = DiagramTurn.Flipped(DiagramTurn.Flipped(shape, true), false);
        DiagramShapeModel half = DiagramTurn.Rotated(DiagramTurn.Rotated(shape, true), true);

        // Assert
        Assert.Equal(shape, twice);
        Assert.Equal((half.QuarterTurns, half.IsMirrored, half.Bounds), (both.QuarterTurns, both.IsMirrored, both.Bounds));
    }

    [Fact]
    public void AFlipAfterARotation_LooksAsTheRotationTheOtherWayAfterTheFlip()
    {
        // Arrange
        DiagramShapeModel shape = Shape(DiagramShapeKind.Parallelogram);

        // Act
        DiagramShapeModel first = DiagramTurn.Flipped(DiagramTurn.Rotated(shape, true), true);
        DiagramShapeModel second = DiagramTurn.Rotated(DiagramTurn.Flipped(shape, true), false);

        // Assert
        Assert.Equal(first, second);
        Assert.Equal(DiagramFigures.PolygonOf(first), DiagramFigures.PolygonOf(second));
    }

    [Fact]
    public void PolygonOf_ATurnedParallelogram_HasItsSlantedSidesAtTheTopAndBottom()
    {
        // Arrange: upright, its corners are (25, 0), (100, 0), (75, 50), (0, 50)
        DiagramShapeModel shape = DiagramTurn.Rotated(Shape(DiagramShapeKind.Parallelogram), clockwise: true);

        // Act
        IReadOnlyList<PointF> corners = DiagramFigures.PolygonOf(shape)!;

        // Assert: turned a quarter clockwise around (50, 25)
        Assert.Equal([new PointF(75, 0), new PointF(75, 75), new PointF(25, 50), new PointF(25, -25)], corners);
    }

    [Fact]
    public void PolygonOf_AMirroredParallelogram_LeansTheOtherWay()
    {
        // Act
        IReadOnlyList<PointF> corners = DiagramFigures.PolygonOf(DiagramTurn.Flipped(Shape(DiagramShapeKind.Parallelogram), true))!;

        // Assert
        Assert.Equal([new PointF(75, 0), new PointF(0, 0), new PointF(25, 50), new PointF(100, 50)], corners);
    }

    [Theory]
    [InlineData(DiagramShapeKind.Cylinder)]
    [InlineData(DiagramShapeKind.Document)]
    [InlineData(DiagramShapeKind.Hexagon)]
    [InlineData(DiagramShapeKind.Rectangle)]
    public void Figures_OfATurnedShape_StayInItsBox(DiagramShapeKind kind)
    {
        // Arrange
        DiagramShapeModel shape = DiagramTurn.Flipped(DiagramTurn.Rotated(Shape(kind), true), false);
        RectangleF box = shape.Bounds;
        box.Inflate(0.01f, 0.01f);

        // Act: where each part ends; a curve's control points may be outside, as they are upright
        IEnumerable<PointF> points = DiagramFigures.Of(shape)
            .SelectMany(f => f.Segments)
            .Where(s => s.Points.Count > 0)
            .Select(s => s.Points[^1]);

        // Assert
        Assert.All(points, point => Assert.True(box.Contains(point), $"{point} outside {box}"));
    }

    [Fact]
    public void TextArea_OfATurnedCylinder_IsBesideItsRim_AndLevel()
    {
        // Arrange: upright, its text is under the rim at the top; turned right, the rim is at the right
        DiagramShapeModel upright = Shape(DiagramShapeKind.Cylinder, 60, 120);
        DiagramShapeModel turned = DiagramTurn.Rotated(upright, clockwise: true);

        // Act
        RectangleF area = DiagramFigures.TextArea(turned);

        // Assert
        RectangleF uprightArea = DiagramFigures.TextArea(upright);
        Assert.Equal((uprightArea.Height, uprightArea.Width), (area.Width, area.Height));
        Assert.True(turned.Bounds.Right - area.Right > area.Left - turned.Bounds.Left);
    }

    [Fact]
    public void TheFile_KeepsTheTurns_ButNotOnShapesThatCantBeTurned()
    {
        // Arrange
        DiagramShapeModel turned = DiagramTurn.Flipped(DiagramTurn.Rotated(Shape(DiagramShapeKind.Hexagon), true), true);
        DiagramShapeModel text = Shape(DiagramShapeKind.Text) with { Id = 2, QuarterTurns = 1, IsMirrored = true };

        // Act
        DiagramModel read = DiagramJson.Read(DiagramJson.Write(new DiagramModel([turned, text], [])));

        // Assert
        Assert.Equal((turned.QuarterTurns, turned.IsMirrored), (read.Shapes[0].QuarterTurns, read.Shapes[0].IsMirrored));
        Assert.Equal((0, false), (read.Shapes[1].QuarterTurns, read.Shapes[1].IsMirrored));
    }

    [Fact]
    public void TheSvgFile_TurnsAnImage_InItsUprightBox()
    {
        // Arrange
        var image = new DiagramShapeModel(
            1,
            DiagramShapeKind.Image,
            new Rectangle(0, 0, 80, 40),
            string.Empty,
            _style,
            Image: "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 2 1\"><rect width=\"1\" height=\"1\"/></svg>");
        DiagramShapeModel turned = DiagramTurn.Rotated(image, clockwise: true);

        // Act
        XElement svg = XDocument.Parse(DiagramSvg.Write(new DiagramModel([turned], []))).Root!;
        XElement drawn = svg.Descendants().Single(element => element.Name.LocalName == "image");

        // Assert: drawn 80 by 40, as uploaded, and turned onto its 40 by 80 box
        Assert.Equal(("80", "40"), ((string)drawn.Attribute("width")!, (string)drawn.Attribute("height")!));
        Assert.Equal("matrix(0 1 -1 0 60 -20)", (string)drawn.Attribute("transform")!);
    }
}
