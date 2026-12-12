using System.Drawing;

namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>Ctrl+Alt+Arrow: add the next shape on that side of the one selected, connected to it.</summary>
/// <param name="Side">The side it goes on.</param>
/// <param name="CanvasSize">The canvas's size, to bring the new shape into view.</param>
public sealed record DiagramAddConnectedModel(DiagramSide Side, Size CanvasSize);
