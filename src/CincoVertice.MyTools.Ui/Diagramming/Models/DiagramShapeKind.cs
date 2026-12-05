namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>
///     The shapes a diagram can have. A text and an image have no outline of their own.
/// </summary>
public enum DiagramShapeKind
{
    Rectangle,
    RoundedRectangle,
    Ellipse,
    Diamond,
    Parallelogram,
    Hexagon,
    Cylinder,
    Document,
    Text,

    /// <summary>An SVG image, such as an icon, drawn to fit the shape; its text goes under it.</summary>
    Image,

    /// <summary>
    ///     A box with a title band, drawn behind what's in it, which goes along when it's moved; e.g. a resource
    ///     group or a network around their icons.
    /// </summary>
    Container,

    /// <summary>
    ///     A Mermaid flowchart, whose text is the shape's <see cref="DiagramShapeModel.Text"/>: drawn laid out inside
    ///     its box (<see cref="Services.DiagramMermaid"/>), as nodes and links that can be made shapes of their own.
    /// </summary>
    Mermaid,

    /// <summary>
    ///     Rows and columns of text, in the shape's <see cref="DiagramShapeModel.Table"/>: drawn as a box of cells
    ///     (<see cref="Services.DiagramTable"/>), edited in a grid of its own.
    /// </summary>
    Table,
}
