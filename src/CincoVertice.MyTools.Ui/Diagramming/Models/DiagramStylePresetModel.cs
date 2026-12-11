using System.Drawing;

namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>A ready-made look from the diagram's theme: the colors it gives what's selected, all at once.</summary>
/// <param name="Name">What the menu calls it.</param>
/// <param name="Fill">The inside; <see cref="Color.Empty"/> for no fill.</param>
/// <param name="Line">The border, or a connector's line.</param>
/// <param name="TextColor">The text.</param>
public sealed record DiagramStylePresetModel(string Name, Color Fill, Color Line, Color TextColor);
