using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Diagramming;

public class MermaidLayoutTests
{
    private static readonly DiagramStyleModel _style = new(
        Color.White, Color.FromArgb(64, 64, 64), 2, false, Color.Black, 14);

    private static MermaidLayoutModel Layout(string text) => MermaidLayout.Layout(MermaidParser.Parse(text), _style);

    private static Rectangle BoxOf(MermaidLayoutModel layout, string text) =>
        layout.Shapes.Single(shape => shape.Text == text && shape.Kind != DiagramShapeKind.Container).Bounds;

    private static Point Middle(Rectangle box) => new(box.X + (box.Width / 2), box.Y + (box.Height / 2));

    [Fact]
    public void TopDown_EachNodeIsBelowTheNodesLinkingToIt_AndNoneOverlap()
    {
        // Act
        MermaidLayoutModel layout = Layout(DiagramMermaid.Sample);

        // Assert
        Rectangle start = BoxOf(layout, "Start");
        Rectangle choice = BoxOf(layout, "Is it working?");
        Rectangle great = BoxOf(layout, "Great");
        Rectangle fix = BoxOf(layout, "Fix it");

        Assert.True(start.Bottom < choice.Top);
        Assert.True(choice.Bottom < great.Top);
        Assert.Equal(great.Top, fix.Top);
        Assert.True(great.Right < fix.Left || fix.Right < great.Left);
        Assert.Equal(Point.Empty, layout.Shapes.Select(s => s.Bounds.Location).Aggregate(
            (a, b) => new Point(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y))));
        Assert.Equal(DiagramShapeKind.Diamond, layout.Shapes.Single(s => s.Text == "Is it working?").Kind);
    }

    [Theory]
    [InlineData("flowchart LR", 1, 0)]
    [InlineData("flowchart RL", -1, 0)]
    [InlineData("flowchart TD", 0, 1)]
    [InlineData("flowchart BT", 0, -1)]
    public void EachDirection_PutsTheNextRankThatWay(string header, int x, int y)
    {
        // Act
        MermaidLayoutModel layout = Layout(header + "\n A --> B");

        // Assert
        Point a = Middle(BoxOf(layout, "A"));
        Point b = Middle(BoxOf(layout, "B"));

        Assert.Equal((x, y), (Math.Sign(b.X - a.X), Math.Sign(b.Y - a.Y)));
    }

    [Fact]
    public void ALinkToTheNodeAfterNext_BendsBesideTheNodeBetween()
    {
        // Act
        MermaidLayoutModel layout = Layout("flowchart TD\n A --> B --> C\n A --> C");

        // Assert: its corners are clear of B
        Rectangle b = BoxOf(layout, "B");
        DiagramConnectorModel longLink = layout.Connectors.Single(c =>
            c.FromShapeId == layout.Shapes.Single(s => s.Text == "A").Id
            && c.ToShapeId == layout.Shapes.Single(s => s.Text == "C").Id);

        Assert.NotNull(longLink.Bends);
        Assert.All(longLink.Bends!, corner => Assert.False(b.Contains(corner)));
        Assert.All(longLink.Bends!, corner => Assert.True(corner.X > b.Right || corner.X < b.Left));
    }

    [Fact]
    public void ALoop_IsLaidOut_ItsLinkBackGoingAroundBySidesOfItsOwn()
    {
        // Act
        MermaidLayoutModel layout = Layout("flowchart TD\n A --> B --> C --> A\n C --> C");

        // Assert: the link to itself has no room in a rank, so it's left out
        Assert.Equal(3, layout.Connectors.Count);
        DiagramConnectorModel back = layout.Connectors.Single(c => c.Label.Length == 0
            && c.FromShapeId == layout.Shapes.Single(s => s.Text == "C").Id);

        Assert.Null(back.FromSide);
        Assert.Null(back.ToSide);
        Assert.True(BoxOf(layout, "A").Bottom < BoxOf(layout, "C").Top);
    }

    [Fact]
    public void Subgraphs_AreContainers_AroundTheirNodes_BehindThem_AndApart()
    {
        // Act
        MermaidLayoutModel layout = Layout(
            "flowchart TD\n subgraph one [Front]\n a1 --> a2\n end\n subgraph two [Back]\n b1 --> b2\n end\n a1 --> b1");

        // Assert
        List<DiagramShapeModel> containers = [.. layout.Shapes.Where(s => s.Kind == DiagramShapeKind.Container)];
        Rectangle front = containers.Single(c => c.Text == "Front").Bounds;
        Rectangle back = containers.Single(c => c.Text == "Back").Bounds;

        Assert.Equal(DiagramShapeKind.Container, layout.Shapes[0].Kind);
        Assert.True(front.Contains(BoxOf(layout, "a1")) && front.Contains(BoxOf(layout, "a2")));
        Assert.True(back.Contains(BoxOf(layout, "b1")) && back.Contains(BoxOf(layout, "b2")));
        Assert.False(front.IntersectsWith(back));
    }

    [Fact]
    public void Links_KeepTheirLabels_AndDottedOrThickLines()
    {
        // Act
        MermaidLayoutModel layout = Layout("flowchart TD\n A -.->|maybe| B\n B ==> C");

        // Assert
        Assert.Equal("maybe", layout.Connectors[0].Label);
        Assert.True(layout.Connectors[0].Style.Dashed);
        Assert.True(layout.Connectors[1].Style.LineWidth > _style.LineWidth);
        Assert.Equal(DiagramSide.Bottom, layout.Connectors[1].FromSide);
        Assert.Equal(DiagramSide.Top, layout.Connectors[1].ToSide);
    }
}
