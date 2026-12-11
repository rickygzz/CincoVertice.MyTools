using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Diagramming;

public sealed class DiagramQuickBarTests
{
    private static readonly DiagramStyleModel _style = new(Color.Empty, Color.Black, 2, false, Color.Black, 14);

    // Two shapes side by side, a connector between them
    private static readonly DiagramModel _diagram = new(
        [
            new DiagramShapeModel(1, DiagramShapeKind.Rectangle, new Rectangle(100, 100, 100, 50), string.Empty, _style),
            new DiagramShapeModel(2, DiagramShapeKind.Rectangle, new Rectangle(400, 100, 100, 50), string.Empty, _style),
        ],
        [new DiagramConnectorModel(10, 1, 2, DiagramRouting.Straight, DiagramArrowHeads.None, string.Empty, _style)]);

    // At 200%, the diagram's (0, 0) 10 pixels right and 20 down
    private static DiagramSceneModel Scene(IReadOnlySet<int> shapes, IReadOnlySet<int> connectors, Rectangle? band = null) =>
        new(_diagram, shapes, connectors, new DiagramViewportModel(2, new Point(10, 20)), null, [], band, null, null);

    [Fact]
    public void SelectionOnCanvas_IsTheBoxAroundTheSelectedShapes_AtTheZoom()
    {
        Assert.Equal(Rectangle.FromLTRB(210, 220, 410, 320), DiagramQuickBar.SelectionOnCanvas(Scene(new HashSet<int> { 1 }, new HashSet<int>())));
        Assert.Equal(Rectangle.FromLTRB(210, 220, 1010, 320), DiagramQuickBar.SelectionOnCanvas(Scene(new HashSet<int> { 1, 2 }, new HashSet<int>())));
    }

    [Fact]
    public void SelectionOnCanvas_OfAConnector_IsAroundItsLine()
    {
        // From the right side of the first to the left of the second, at their middle height: 125
        Rectangle box = DiagramQuickBar.SelectionOnCanvas(Scene(new HashSet<int>(), new HashSet<int> { 10 }))!.Value;

        Assert.Equal(270, box.Top);
        Assert.InRange(box.Left, 405, 415);
        Assert.InRange(box.Right, 800, 815);
    }

    [Fact]
    public void SelectionOnCanvas_IsNone_WithNothingSelected_OrWhileABandIsDragged()
    {
        Assert.Null(DiagramQuickBar.SelectionOnCanvas(Scene(new HashSet<int>(), new HashSet<int>())));
        Assert.Null(DiagramQuickBar.SelectionOnCanvas(Scene(new HashSet<int> { 1 }, new HashSet<int>(), new Rectangle(0, 0, 50, 50))));
    }

    [Fact]
    public void Place_AboveTheSelection_AtItsLeft()
    {
        Point? at = DiagramQuickBar.Place(new Rectangle(200, 300, 100, 50), new Size(240, 30), new Size(1000, 800), 8);

        Assert.Equal(new Point(200, 262), at);
    }

    [Fact]
    public void Place_UnderIt_WithoutRoomAbove_AndAtTheTopOverOneTallerThanTheCanvas()
    {
        Assert.Equal(new Point(200, 78), DiagramQuickBar.Place(new Rectangle(200, 20, 100, 50), new Size(240, 30), new Size(1000, 800), 8));
        Assert.Equal(new Point(200, 0), DiagramQuickBar.Place(new Rectangle(200, 10, 100, 900), new Size(240, 30), new Size(1000, 800), 8));
    }

    [Fact]
    public void Place_StaysInsideTheCanvas_AndIsNoneForASelectionOutOfSight()
    {
        Assert.Equal(new Point(760, 262), DiagramQuickBar.Place(new Rectangle(900, 300, 100, 50), new Size(240, 30), new Size(1000, 800), 8));
        Assert.Equal(new Point(0, 262), DiagramQuickBar.Place(new Rectangle(-50, 300, 100, 50), new Size(240, 30), new Size(1000, 800), 8));
        Assert.Null(DiagramQuickBar.Place(new Rectangle(1200, 300, 100, 50), new Size(240, 30), new Size(1000, 800), 8));

        // A level line has no height, but shows
        Assert.NotNull(DiagramQuickBar.Place(new Rectangle(200, 300, 100, 0), new Size(240, 30), new Size(1000, 800), 8));
    }
}
