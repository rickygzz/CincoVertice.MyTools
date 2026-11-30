namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>
///     A Mermaid flowchart as read from its text: its nodes in the order they first appear, links, subgraphs.
/// </summary>
public sealed record MermaidGraphModel(
    MermaidDirection Direction,
    IReadOnlyList<MermaidNodeModel> Nodes,
    IReadOnlyList<MermaidEdgeModel> Edges,
    IReadOnlyList<MermaidSubgraphModel> Subgraphs);
