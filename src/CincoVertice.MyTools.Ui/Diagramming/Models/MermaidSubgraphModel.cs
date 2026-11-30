namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>A subgraph of a Mermaid flowchart: a box with a title around the nodes written in it.</summary>
/// <param name="ParentId">The subgraph it's written in; null for none.</param>
public sealed record MermaidSubgraphModel(string Id, string Title, string? ParentId = null);
