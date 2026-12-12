using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Diagramming;

public class DiagramNextShapeTests
{
    private static readonly DiagramStyleModel _style = new(Color.Empty, Color.Black, 2, false, Color.Black, 14);

    private static readonly Size _size = new(100, 50);

    private static DiagramShapeModel Shape(int id, int x, int y, int width = 100, int height = 50) =>
        new(id, DiagramShapeKind.Rectangle, new Rectangle(x, y, width, height), string.Empty, _style);

    private static DiagramConnectorModel Connector(int id, int from, int to) =>
        new(id, from, to, DiagramRouting.Straight, DiagramArrowHeads.End, string.Empty, _style);

    [Theory]
    [InlineData(DiagramSide.Right, 260, 100)]
    [InlineData(DiagramSide.Left, -60, 100)]
    [InlineData(DiagramSide.Bottom, 100, 210)]
    [InlineData(DiagramSide.Top, 100, -10)]
    public void PlaceOf_IsTheDefaultGapAway_OnTheMiddleLine(DiagramSide side, int x, int y)
    {
        // Arrange
        DiagramShapeModel from = Shape(1, 100, 100);

        // Act
        Rectangle place = DiagramNextShape.PlaceOf(new DiagramModel([from], []), from, side, _size);

        // Assert
        Assert.Equal(new Rectangle(x, y, 100, 50), place);
    }

    [Fact]
    public void PlaceOf_LinesUpTheMiddles_OfShapesOfOtherSizes()
    {
        // Arrange: 200 by 100, its middle at 200, 150
        DiagramShapeModel from = Shape(1, 100, 100, 200, 100);

        // Act
        Rectangle place = DiagramNextShape.PlaceOf(new DiagramModel([from], []), from, DiagramSide.Bottom, _size);

        // Assert
        Assert.Equal(new Rectangle(150, 260, 100, 50), place);
    }

    [Fact]
    public void PlaceOf_TakesTheGapOfTheNearestShapeConnectedThatWay()
    {
        // Arrange: connected 150 to the right and 40 below; another, not connected, 20 to the right
        DiagramShapeModel from = Shape(1, 100, 100);
        DiagramShapeModel right = Shape(2, 350, 100);
        DiagramShapeModel below = Shape(3, 100, 190);
        var diagram = new DiagramModel([from, right, below], [Connector(10, 1, 2), Connector(11, 3, 1)]);

        // Act: past the shape that's in the way, the same gap again
        Rectangle place = DiagramNextShape.PlaceOf(diagram, from, DiagramSide.Right, _size);
        Rectangle under = DiagramNextShape.PlaceOf(diagram, from, DiagramSide.Bottom, _size);

        // Assert
        Assert.Equal(new Rectangle(600, 100, 100, 50), place);
        Assert.Equal(new Rectangle(100, 280, 100, 50), under);
    }

    [Fact]
    public void PlaceOf_GoesPastShapesInTheWay_AndKeepsAMarginFromThem()
    {
        // Arrange: one where it would go, one just past its far edge
        DiagramShapeModel from = Shape(1, 100, 100);
        DiagramShapeModel inTheWay = Shape(2, 280, 120);
        DiagramShapeModel near = Shape(3, 425, 100);
        var diagram = new DiagramModel([from, inTheWay, near], []);

        // Act
        Rectangle place = DiagramNextShape.PlaceOf(diagram, from, DiagramSide.Right, _size);

        // Assert: 260 is taken, and 420 is within 10 of the next; 580 is free
        Assert.Equal(new Rectangle(580, 100, 100, 50), place);
    }

    [Fact]
    public void PlaceOf_ContainerAroundTheShape_IsNotInTheWay()
    {
        // Arrange
        DiagramShapeModel from = Shape(1, 100, 100);
        DiagramShapeModel container = Shape(2, 50, 50, 600, 300) with { Kind = DiagramShapeKind.Container };

        // Act
        Rectangle place = DiagramNextShape.PlaceOf(new DiagramModel([container, from], []), from, DiagramSide.Right, _size);

        // Assert
        Assert.Equal(new Rectangle(260, 100, 100, 50), place);
    }
}
