using System.Drawing;

namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>
///     The arrows around the one shape selected, each adding the next shape of a flow on its side, connected.
/// </summary>
/// <param name="Centers">Where each side's arrow is, in diagram pixels.</param>
/// <param name="Highlighted">The arrow under the mouse; null for none.</param>
public sealed record DiagramAddArrowsModel(IReadOnlyDictionary<DiagramSide, PointF> Centers, DiagramSide? Highlighted);
