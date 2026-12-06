namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>
///     What the user can ask for from the toolbar or the keyboard.
/// </summary>
public enum DiagramCommand
{
    New,
    Open,
    Save,
    SaveAs,

    /// <summary>Writes a copy of the diagram as a PDF file, which can't be opened here again.</summary>
    ExportPdf,

    /// <summary>Asks where, and how large, then writes the diagram as a PNG picture.</summary>
    ExportPng,

    /// <summary>Asks for a Mermaid file (.mmd, or Markdown with a mermaid block), and adds it as an object.</summary>
    ImportMermaid,

    /// <summary>
    ///     Writes what's selected, or the whole diagram, as a Mermaid flowchart file; a Mermaid object alone, its text.
    /// </summary>
    ExportMermaid,

    /// <summary>Makes each selected Mermaid object the shapes and connectors it shows, grouped.</summary>
    ConvertMermaid,

    /// <summary>Opens the text of the selected Mermaid object, as a double-click on it does.</summary>
    EditMermaid,
    Undo,
    Redo,
    Cut,
    Copy,

    /// <summary>Puts a picture of what's selected, or of the whole diagram, on the clipboard.</summary>
    CopyPicture,
    Paste,
    Duplicate,

    /// <summary>Asks for SVG images, such as icons, and adds them where the mouse was last.</summary>
    InsertImage,

    /// <summary>Keeps the style of what's selected, for <see cref="PasteStyle"/>.</summary>
    CopyStyle,

    /// <summary>Gives what's selected, and what comes next, the style kept by <see cref="CopyStyle"/>.</summary>
    PasteStyle,
    Delete,
    SelectAll,
    Group,
    Ungroup,
    BringToFront,
    SendToBack,

    /// <summary>Turns the selected shapes and images a quarter clockwise, each around its middle.</summary>
    RotateRight,

    /// <summary>Turns the selected shapes and images a quarter back.</summary>
    RotateLeft,

    /// <summary>Mirrors the selected shapes and images left to right, in their boxes.</summary>
    FlipHorizontal,

    /// <summary>Mirrors the selected shapes and images top to bottom, in their boxes.</summary>
    FlipVertical,

    /// <summary>After asking, puts the style of new shapes, the theme, the routing, the heads and the panel back to their defaults.</summary>
    ResetSettings,

    /// <summary>Makes the selected connectors work out their own corners again.</summary>
    ResetRoute,

    /// <summary>Lines up the left edges of the selected shapes with the leftmost; a group moves as one.</summary>
    AlignLeft,

    /// <summary>Lines up the middles of the selected shapes, left to right, with the middle of all of them.</summary>
    AlignCenter,

    AlignRight,

    AlignTop,

    /// <summary>Lines up the middles of the selected shapes, top to bottom, with the middle of all of them.</summary>
    AlignMiddle,

    AlignBottom,

    /// <summary>The same space between each two of the selected shapes, side by side; the outer two stay.</summary>
    DistributeHorizontally,

    /// <summary>The same space between each two of the selected shapes, top to bottom; the outer two stay.</summary>
    DistributeVertically,

    /// <summary>
    ///     Makes the whole text of what's selected bold, or no longer bold when all of it is; while typing, the text
    ///     box does it for what's selected in it.
    /// </summary>
    Bold,

    /// <summary>As <see cref="Bold"/>, for italic.</summary>
    Italic,

    /// <summary>Gives the selected images the size they were inserted at, with their own proportions.</summary>
    ResetSize,
    ZoomIn,
    ZoomOut,
    ZoomReset,

    /// <summary>Esc: ends what's in progress, or else goes back to the select tool and clears the selection.</summary>
    Cancel,
}
