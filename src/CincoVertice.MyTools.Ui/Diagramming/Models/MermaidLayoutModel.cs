using System.Drawing;

namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>
///     A Mermaid flowchart laid out: shapes and connectors from (0, 0), the subgraphs' containers first so they're
///     behind their nodes. Ids count from 1, in this layout only.
/// </summary>
/// <param name="Size">How large it all is.</param>
public sealed record MermaidLayoutModel(
    Size Size,
    IReadOnlyList<DiagramShapeModel> Shapes,
    IReadOnlyList<DiagramConnectorModel> Connectors);
