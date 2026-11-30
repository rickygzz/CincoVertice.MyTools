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
    public void Content_InASmallerBox_IsSmallerToFit_AndInALargerOne_SpreadsToFillIt_KeepingItsSize()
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
        Rectangle room = Rectangle.Inflate(large, -DiagramMermaid.Padding, -DiagramMermaid.Padding);
        Rectangle atItsSize = same.Shapes.Select(s => s.Bounds).Aggregate(Rectangle.Union);
        Assert.True(room.Contains(all));
        Assert.True(all.Width > atItsSize.Width * 1.5);
        Assert.InRange(all.Height, room.Height - 4, room.Height);
    }

    [Fact]
    public void Content_ALinkStraightDown_StaysStraight_InABoxOfAnySize()
    {
        // Arrange: boxes of different widths, one under the other
        const string Text = "flowchart TD\n  A[Christmas] -->|Get money| B(Go shopping)";
        Size natural = DiagramMermaid.SizeFor(Text, _style);

        foreach (Size size in new[] { natural, new Size(natural.Width + 37, natural.Height * 3 + 11) })
        {
            // Act
            var content = DiagramMermaid.ContentOf(Mermaid(Text, new Rectangle(new Point(3, 5), size)), id => id);
            DiagramConnectorPathModel path = DiagramRouter.PathOf(
                content.Connectors[0],
                new DiagramModel(content.Shapes, content.Connectors))!;

            // Assert
            Assert.Equal(2, path.Points.Count);
            Assert.Equal(path.Points[0].X, path.Points[1].X);
        }
    }

    [Fact]
    public void Content_LinksLeavingABoxTogether_HaveTheirLabelsAboveWhereTheyGo_ApartFromEachOther()
    {
        // Arrange
        const string Text =
            "flowchart TD\n  C{Think} -->|One| D[Laptop]\n  C -->|Two| E[iPhone]\n  C -->|Three| F[Car]";
        DiagramShapeModel shape = Mermaid(Text, new Rectangle(Point.Empty, DiagramMermaid.SizeFor(Text, _style)));

        // Act
        var content = DiagramMermaid.ContentOf(shape, id => id);
        var drawn = new DiagramModel(content.Shapes, content.Connectors);
        List<RectangleF> labels =
        [
            .. content.Connectors.Select(c =>
                DiagramTextLayout.OfLabel(c, DiagramRouter.PathOf(c, drawn)!.LabelCenter).Bounds),
        ];

        // Assert: each over its target, just above it, and none over another
        for (int i = 0; i < labels.Count; i++)
        {
            Rectangle target = content.Shapes.Single(s => s.Id == content.Connectors[i].ToShapeId).Bounds;

            Assert.InRange(labels[i].Left + (labels[i].Width / 2), target.Left, target.Right);
            Assert.InRange(labels[i].Bottom, target.Top - 40, target.Top);

            for (int j = i + 1; j < labels.Count; j++)
            {
                Assert.False(labels[i].IntersectsWith(labels[j]));
            }
        }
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
