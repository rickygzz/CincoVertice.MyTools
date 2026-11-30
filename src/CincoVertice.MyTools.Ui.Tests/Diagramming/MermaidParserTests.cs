using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Diagramming;

public class MermaidParserTests
{
    [Theory]
    [InlineData("flowchart TD", MermaidDirection.TopDown)]
    [InlineData("graph TB", MermaidDirection.TopDown)]
    [InlineData("flowchart", MermaidDirection.TopDown)]
    [InlineData("graph LR", MermaidDirection.LeftRight)]
    [InlineData("flowchart RL", MermaidDirection.RightLeft)]
    [InlineData("FLOWCHART bt", MermaidDirection.BottomUp)]
    public void TheFirstLine_SaysWhichWayItGoes(string header, MermaidDirection expected)
    {
        Assert.Equal(expected, MermaidParser.Parse(header + "\n  A --> B").Direction);
    }

    [Theory]
    [InlineData("A[Square]", DiagramShapeKind.Rectangle, "Square")]
    [InlineData("A(Round)", DiagramShapeKind.RoundedRectangle, "Round")]
    [InlineData("A([Stadium])", DiagramShapeKind.RoundedRectangle, "Stadium")]
    [InlineData("A[[Subroutine]]", DiagramShapeKind.Rectangle, "Subroutine")]
    [InlineData("A[(Database)]", DiagramShapeKind.Cylinder, "Database")]
    [InlineData("A((Circle))", DiagramShapeKind.Ellipse, "Circle")]
    [InlineData("A(((Double)))", DiagramShapeKind.Ellipse, "Double")]
    [InlineData("A>Flag]", DiagramShapeKind.Document, "Flag")]
    [InlineData("A{Choice}", DiagramShapeKind.Diamond, "Choice")]
    [InlineData("A{{Hexagon}}", DiagramShapeKind.Hexagon, "Hexagon")]
    [InlineData("A[/Input/]", DiagramShapeKind.Parallelogram, "Input")]
    [InlineData("A[\\Output\\]", DiagramShapeKind.Parallelogram, "Output")]
    [InlineData("A[/Trapezoid\\]", DiagramShapeKind.Parallelogram, "Trapezoid")]
    [InlineData("A[\"Quoted (with) [brackets]\"]", DiagramShapeKind.Rectangle, "Quoted (with) [brackets]")]
    [InlineData("A[Two<br>lines]", DiagramShapeKind.Rectangle, "Two\nlines")]
    [InlineData("A[\"Say #quot;hi#quot;\"]", DiagramShapeKind.Rectangle, "Say \"hi\"")]
    [InlineData("A", DiagramShapeKind.Rectangle, "A")]
    [InlineData("A[fa:fa-car Car]", DiagramShapeKind.Rectangle, "Car")]
    [InlineData("A(fab:fa-twitter Tweet fa:fa-heart)", DiagramShapeKind.RoundedRectangle, "Tweet")]
    public void ANode_HasTheShapeOfItsBrackets_AndTheirText(string node, DiagramShapeKind kind, string text)
    {
        // Act
        MermaidNodeModel parsed = Assert.Single(MermaidParser.Parse("flowchart TD\n  " + node).Nodes);

        // Assert
        Assert.Equal(("A", kind, text), (parsed.Id, parsed.Kind, parsed.Text));
    }

    [Theory]
    [InlineData("A --> B", DiagramArrowHeads.End, MermaidLineKind.Solid, "")]
    [InlineData("A-->B", DiagramArrowHeads.End, MermaidLineKind.Solid, "")]
    [InlineData("A ---> B", DiagramArrowHeads.End, MermaidLineKind.Solid, "")]
    [InlineData("A --- B", DiagramArrowHeads.None, MermaidLineKind.Solid, "")]
    [InlineData("A <--> B", DiagramArrowHeads.Both, MermaidLineKind.Solid, "")]
    [InlineData("A -.-> B", DiagramArrowHeads.End, MermaidLineKind.Dotted, "")]
    [InlineData("A -.- B", DiagramArrowHeads.None, MermaidLineKind.Dotted, "")]
    [InlineData("A ==> B", DiagramArrowHeads.End, MermaidLineKind.Thick, "")]
    [InlineData("A === B", DiagramArrowHeads.None, MermaidLineKind.Thick, "")]
    [InlineData("A --o B", DiagramArrowHeads.End, MermaidLineKind.Solid, "")]
    [InlineData("A -->|yes| B", DiagramArrowHeads.End, MermaidLineKind.Solid, "yes")]
    [InlineData("A -->|\"quoted\"| B", DiagramArrowHeads.End, MermaidLineKind.Solid, "quoted")]
    [InlineData("A -- go ahead --> B", DiagramArrowHeads.End, MermaidLineKind.Solid, "go ahead")]
    [InlineData("A -- go-ahead --- B", DiagramArrowHeads.None, MermaidLineKind.Solid, "go-ahead")]
    [InlineData("A -. maybe .-> B", DiagramArrowHeads.End, MermaidLineKind.Dotted, "maybe")]
    [InlineData("A == sure ==> B", DiagramArrowHeads.End, MermaidLineKind.Thick, "sure")]
    public void ALink_HasItsHeads_ItsLine_AndItsLabel(
        string link,
        DiagramArrowHeads heads,
        MermaidLineKind line,
        string label)
    {
        // Act
        MermaidGraphModel graph = MermaidParser.Parse("flowchart TD\n  " + link);

        // Assert
        Assert.Equal(new MermaidEdgeModel("A", "B", label, heads, line), Assert.Single(graph.Edges));
    }

    [Fact]
    public void Chains_AndSeveralNodesAtOnce_MakeALinkForEachPair()
    {
        // Act
        MermaidGraphModel graph = MermaidParser.Parse("graph LR; A --> B & C --> D");

        // Assert
        Assert.Equal(["A", "B", "C", "D"], graph.Nodes.Select(node => node.Id));
        Assert.Equal(
            ["A>B", "A>C", "B>D", "C>D"],
            graph.Edges.Select(edge => $"{edge.From}>{edge.To}"));
    }

    [Fact]
    public void ANodeWrittenAgain_KeepsItsText_UnlessGivenAnother()
    {
        // Act
        MermaidGraphModel graph = MermaidParser.Parse("flowchart TD\n A[First] --> B\n A --> C\n B{Later}");

        // Assert
        Assert.Equal(
            ["A First Rectangle", "B Later Diamond", "C C Rectangle"],
            graph.Nodes.Select(node => $"{node.Id} {node.Text} {node.Kind}"));
    }

    [Fact]
    public void Subgraphs_HoldTheNodesWrittenInThem_InsideEachOther()
    {
        // Act
        MermaidGraphModel graph = MermaidParser.Parse(
            "flowchart TD\n"
            + "  x --> a1\n"
            + "  subgraph one [Front end]\n"
            + "    a1 --> a2\n"
            + "    subgraph inner\n"
            + "      direction LR\n"
            + "      i1\n"
            + "    end\n"
            + "  end\n"
            + "  subgraph \"Back end\"\n"
            + "    b1\n"
            + "  end\n"
            + "  a2 --> b1");

        // Assert: x was outside; a1 is in the first subgraph it's written in
        Assert.Equal(
            ["one Front end ", "inner inner one", "Back end Back end "],
            graph.Subgraphs.Select(s => $"{s.Id} {s.Title} {s.ParentId}"));
        Assert.Equal(
            ["x ", "a1 one", "a2 one", "i1 inner", "b1 Back end"],
            graph.Nodes.Select(node => $"{node.Id} {node.SubgraphId}"));
    }

    [Fact]
    public void Comments_SettingsAtTheTop_AndStyling_AreSkipped()
    {
        // Act
        MermaidGraphModel graph = MermaidParser.Parse(
            "---\ntitle: Mine\n---\n"
            + "%% a comment\n"
            + "flowchart TD\n"
            + "  A:::warm --> B\n"
            + "  classDef warm fill:#f96\n"
            + "  style B fill:#bbf\n"
            + "  linkStyle 0 stroke:#ff3\n"
            + "  click A \"https://example.com\"\n"
            + "  %% another\n");

        // Assert
        Assert.Equal(["A", "B"], graph.Nodes.Select(node => node.Id));
        Assert.Single(graph.Edges);
    }

    [Theory]
    [InlineData("sequenceDiagram\n  A->>B: hi", "Line 1: only flowcharts can be drawn here, not a sequenceDiagram.")]
    [InlineData("hello", "Line 1: a flowchart starts with flowchart TD, or graph LR.")]
    [InlineData("", "A flowchart starts with flowchart TD, or graph LR.")]
    [InlineData("flowchart TD\n  A[open --> B", "Line 2: [ isn't closed with ].")]
    [InlineData("flowchart TD\n  A -->", "Line 2: a link needs a node after it.")]
    [InlineData("flowchart TD\n  A --> B C", "Line 2: a link, as -->, was expected at \"C\".")]
    [InlineData("flowchart TD\n  subgraph one\n  A", "Line 3: a subgraph isn't closed with end.")]
    [InlineData("flowchart TD\n  A\n  end", "Line 3: end, but no subgraph is open.")]
    public void WhatCantBeRead_SaysWhereAndWhy(string text, string problem)
    {
        // Act
        var thrown = Assert.Throws<MermaidException>(() => MermaidParser.Parse(text));

        // Assert
        Assert.Equal(problem, thrown.Message);
        Assert.Equal(problem, MermaidParser.ProblemOf(text));
    }
}
