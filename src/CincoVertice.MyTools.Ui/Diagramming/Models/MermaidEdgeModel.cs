namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>A link of a Mermaid flowchart, from one node to another.</summary>
/// <param name="Label">Its text, as in A -->|yes| B; empty for none.</param>
/// <param name="Heads">Where it has arrowheads: --> at its end, --- none, &lt;--> both.</param>
public sealed record MermaidEdgeModel(
    string From,
    string To,
    string Label,
    DiagramArrowHeads Heads,
    MermaidLineKind Line = MermaidLineKind.Solid);
