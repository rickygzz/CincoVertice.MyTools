using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Diagramming;

public class MermaidWriterTests
{
    private static readonly DiagramStyleModel _style = new(
        Color.White, Color.FromArgb(64, 64, 64), 2, false, Color.Black, 14);

    private static DiagramShapeModel Shape(
        int id,
        DiagramShapeKind kind,
        int x,
        int y,
        string text,
        string? name = null) =>
        new(id, kind, new Rectangle(x, y, 100, 50), text, _style, Name: name);

    private static DiagramConnectorModel Link(
        int id,
        int from,
        int to,
        DiagramArrowHeads heads = DiagramArrowHeads.End,
        string label = "",
        bool dashed = false) =>
        new(id, from, to, DiagramRouting.Elbow, heads, label, _style with { Dashed = dashed });

    [Fact]
    public void Shapes_AndConnectors_AreNodesAndLinks_ThatReadBackTheSame()
    {
        // Arrange
        var diagram = new DiagramModel(
            [
                Shape(1, DiagramShapeKind.Rectangle, 0, 0, "Start \"here\"", name: "Start"),
                Shape(2, DiagramShapeKind.Diamond, 0, 150, "Two\nlines"),
                Shape(3, DiagramShapeKind.Cylinder, 0, 300, "Data"),
                Shape(4, DiagramShapeKind.Text, 300, 0, "A note"),
            ],
            [
                Link(5, 1, 2, label: "go"),
                Link(6, 2, 3, DiagramArrowHeads.None, dashed: true),
                Link(7, 2, 3, DiagramArrowHeads.Start),
                Link(8, 1, 3, DiagramArrowHeads.Both),
            ]);

        // Act
        string text = MermaidWriter.Write(diagram);
        MermaidGraphModel read = MermaidParser.Parse(text);

        // Assert: the text has no node; a head only at the start is written the other way around
        Assert.Equal(MermaidDirection.TopDown, read.Direction);
        Assert.Equal(
            ["Start Rectangle Start \"here\"", "n2 Diamond Two\nlines", "n3 Cylinder Data"],
            read.Nodes.Select(node => $"{node.Id} {node.Kind} {node.Text}"));
        Assert.Equal(
            [
                new MermaidEdgeModel("Start", "n2", "go", DiagramArrowHeads.End),
                new MermaidEdgeModel("n2", "n3", string.Empty, DiagramArrowHeads.None, MermaidLineKind.Dotted),
                new MermaidEdgeModel("n3", "n2", string.Empty, DiagramArrowHeads.End),
                new MermaidEdgeModel("Start", "n3", string.Empty, DiagramArrowHeads.Both),
            ],
            read.Edges);
    }

    [Fact]
    public void Containers_AreSubgraphs_AroundTheShapesInThem_AndItGoesLeftToRightWhenTheLinksDo()
    {
        // Arrange
        var diagram = new DiagramModel(
            [
                new DiagramShapeModel(1, DiagramShapeKind.Container, new Rectangle(-20, -50, 400, 120), "Group", _style),
                Shape(2, DiagramShapeKind.Rectangle, 0, 0, "A"),
                Shape(3, DiagramShapeKind.Rectangle, 250, 0, "B"),
                Shape(4, DiagramShapeKind.Rectangle, 600, 0, "C"),
            ],
            [Link(5, 2, 3), Link(6, 3, 4)]);

        // Act
        MermaidGraphModel read = MermaidParser.Parse(MermaidWriter.Write(diagram));

        // Assert
        Assert.Equal(MermaidDirection.LeftRight, read.Direction);
        Assert.Equal("Group", Assert.Single(read.Subgraphs).Title);
        Assert.Equal(
            ["A s1", "B s1", "C "],
            read.Nodes.OrderBy(node => node.Text).Select(node => $"{node.Text} {node.SubgraphId}"));
    }

    [Fact]
    public void OnlyTheShapesAskedFor_WithTheConnectorsBetweenThem()
    {
        // Arrange
        var diagram = new DiagramModel(
            [Shape(1, DiagramShapeKind.Rectangle, 0, 0, "A"), Shape(2, DiagramShapeKind.Rectangle, 0, 100, "B"),
                Shape(3, DiagramShapeKind.Rectangle, 0, 200, "C")],
            [Link(4, 1, 2), Link(5, 2, 3)]);

        // Act
        MermaidGraphModel read = MermaidParser.Parse(MermaidWriter.Write(diagram, new HashSet<int> { 1, 2 }));

        // Assert
        Assert.Equal(["A", "B"], read.Nodes.Select(node => node.Text));
        Assert.Single(read.Edges);
    }

    [Fact]
    public void AMermaidObject_IsWrittenAsWhatItHolds()
    {
        // Arrange
        var mermaid = new DiagramShapeModel(
            1,
            DiagramShapeKind.Mermaid,
            new Rectangle(0, 0, 600, 600),
            "flowchart TD\n  A[One] --> B((Two))",
            _style);

        // Act
        MermaidGraphModel read = MermaidParser.Parse(MermaidWriter.Write(new DiagramModel([mermaid], [])));

        // Assert
        Assert.Equal(["One Rectangle", "Two Ellipse"], read.Nodes.Select(node => $"{node.Text} {node.Kind}"));
        Assert.Single(read.Edges);
    }
}
