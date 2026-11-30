using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Diagramming;

public class DiagramMermaidTests
{
    private static readonly DiagramStyleModel _style = new(
        Color.White, Color.FromArgb(64, 64, 64), 2, false, Color.Black, 14);

    private static DiagramShapeModel Mermaid(string text, Rectangle bounds, int id = 7) =>
        new(id, DiagramShapeKind.Mermaid, bounds, text, _style);

    [Fact]
    public void Drawn_TheObjectIsItsBoxWithItsId_ThenWhatItHolds_DashedOnlyOnTheCanvas()
    {
        // Arrange: a connector attached to the object
        Size size = DiagramMermaid.SizeFor(DiagramMermaid.Sample, _style);
        DiagramShapeModel mermaid = Mermaid(DiagramMermaid.Sample, new Rectangle(new Point(100, 100), size));
        var other = new DiagramShapeModel(1, DiagramShapeKind.Rectangle, new Rectangle(0, 0, 50, 50), "x", _style);
        var attached = new DiagramConnectorModel(
            2, 1, 7, DiagramRouting.Straight, DiagramArrowHeads.End, string.Empty, _style);
        var diagram = new DiagramModel([other, mermaid], [attached]);

        // Act
        DiagramModel canvas = DiagramMermaid.Drawn(diagram, withFrames: true);
        DiagramModel file = DiagramMermaid.Drawn(diagram, withFrames: false);

        // Assert: the sample's four nodes, and its four links besides the one attached
        DiagramShapeModel frame = canvas.Shapes[1];

        Assert.Equal((7, DiagramShapeKind.Rectangle, mermaid.Bounds), (frame.Id, frame.Kind, frame.Bounds));
        Assert.True(frame.Style.Dashed && frame.Style.LineWidth > 0 && frame.Style.Fill.IsEmpty);
        Assert.Equal(0, file.Shapes[1].Style.LineWidth);
        Assert.Equal(6, canvas.Shapes.Count);
        Assert.Equal(5, canvas.Connectors.Count);
        Assert.All(canvas.Shapes.Skip(2), shape => Assert.True(shape.Id < 0 && mermaid.Bounds.Contains(shape.Bounds)));
        Assert.DoesNotContain(canvas.Shapes, shape => shape.Kind == DiagramShapeKind.Mermaid);
        Assert.NotNull(DiagramRouter.PathOf(attached, canvas));
    }

    [Theory]
    [InlineData("", DiagramMermaid.EmptyText)]
    [InlineData("sequenceDiagram", "Line 1: only flowcharts can be drawn here, not a sequenceDiagram.")]
    public void Drawn_ATextThatCantBeDrawn_SaysWhy_InTheFileToo(string text, string problem)
    {
        // Act
        DiagramModel file = DiagramMermaid.Drawn(
            new DiagramModel([Mermaid(text, new Rectangle(0, 0, 300, 100))], []),
            withFrames: false);

        // Assert
        DiagramShapeModel frame = Assert.Single(file.Shapes);

        Assert.Equal(problem, frame.Text);
        Assert.True(frame.Style.LineWidth > 0);
    }

    [Fact]
    public void Content_InASmallerBox_IsSmallerToFit_AndInALargerOne_KeepsItsSizeInTheMiddle()
    {
        // Arrange
        Size natural = DiagramMermaid.SizeFor(DiagramMermaid.Sample, _style);
        var small = new Rectangle(0, 0, natural.Width / 2, natural.Height / 2);
        var large = new Rectangle(0, 0, natural.Width * 2, natural.Height * 2);

        // Act
        var smaller = DiagramMermaid.ContentOf(Mermaid(DiagramMermaid.Sample, small), id => id);
        var larger = DiagramMermaid.ContentOf(Mermaid(DiagramMermaid.Sample, large), id => id);
        var exact = new Rectangle(Point.Empty, natural);
        var same = DiagramMermaid.ContentOf(Mermaid(DiagramMermaid.Sample, exact), id => id);

        // Assert
        Assert.All(smaller.Shapes, shape => Assert.True(small.Contains(shape.Bounds)));
        Assert.True(smaller.Shapes[0].Style.FontSize < _style.FontSize);
        Assert.Equal(same.Shapes.Select(s => s.Bounds.Size), larger.Shapes.Select(s => s.Bounds.Size));
        Assert.Equal(_style.FontSize, larger.Shapes[0].Style.FontSize);
        Rectangle all = larger.Shapes.Select(s => s.Bounds).Aggregate(Rectangle.Union);
        Assert.InRange(all.Left + (all.Width / 2), large.Width / 2 - 2, large.Width / 2 + 2);
    }

    [Fact]
    public void AnObject_IsKeptInTheFile_WithItsText()
    {
        // Arrange
        var diagram = new DiagramModel([Mermaid(DiagramMermaid.Sample, new Rectangle(10, 20, 300, 400))], []);

        // Act
        DiagramModel read = DiagramSvg.Read(DiagramSvg.Write(diagram));

        // Assert
        DiagramShapeModel shape = Assert.Single(read.Shapes);
        Assert.Equal((DiagramShapeKind.Mermaid, DiagramMermaid.Sample), (shape.Kind, shape.Text));
    }

    [Theory]
    [InlineData("flowchart TD\n A --> B", "flowchart TD\n A --> B")]
    [InlineData("# Title\n\n```mermaid\ngraph LR\n  A --> B\n```\n\nMore", "graph LR\n  A --> B")]
    [InlineData("\r\nflowchart TD\r\n A\r\n", "flowchart TD\n A")]
    public void TheTextOfAFile_IsAllOfIt_OrItsMermaidBlock(string content, string expected)
    {
        Assert.Equal(expected, DiagramMermaid.TextOfFile(content));
    }

    [Theory]
    [InlineData("flowchart TD\n A --> B", true)]
    [InlineData("  graph LR; A --> B", true)]
    [InlineData("flowchart TD\n A -->", false)]
    [InlineData("Some text", false)]
    [InlineData("<svg/>", false)]
    public void APastedText_IsAFlowchart_OnlyWhenItCanBeDrawn(string text, bool expected)
    {
        Assert.Equal(expected, DiagramMermaid.IsFlowchart(text));
    }
}
