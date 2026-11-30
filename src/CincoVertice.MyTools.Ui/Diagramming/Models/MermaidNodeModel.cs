namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>A node of a Mermaid flowchart.</summary>
/// <param name="Id">As the text names it, e.g. A in A[Start].</param>
/// <param name="Text">What it shows; its id when it has no text. Lines are split by \n.</param>
/// <param name="Kind">The shape it's drawn as, from its brackets: [ ] a rectangle, ( ) rounded, { } a diamond...</param>
/// <param name="SubgraphId">The innermost subgraph it was first written in; null for none.</param>
public sealed record MermaidNodeModel(string Id, string Text, DiagramShapeKind Kind, string? SubgraphId = null);
