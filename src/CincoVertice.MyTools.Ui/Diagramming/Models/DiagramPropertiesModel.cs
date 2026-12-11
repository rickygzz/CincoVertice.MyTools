using System.Drawing;

namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>
///     What the properties panel shows about the selection. A null value is one that doesn't apply to it, so its field
///     is hidden.
/// </summary>
/// <param name="Title">What's selected.</param>
/// <param name="Bounds">Where the selected shapes are, all of them together.</param>
/// <param name="CornerRadius">How round the corners are, in pixels; only rectangles have this.</param>
/// <param name="Fill">The inside of the shapes; <see cref="Color.Empty"/> for no fill.</param>
/// <param name="Line">The border of the shapes, or the line of a connector.</param>
/// <param name="LineWidth">In pixels.</param>
/// <param name="Dashed">True for a dashed line.</param>
/// <param name="TextColor">The color of the text.</param>
/// <param name="FontSize">In pixels.</param>
/// <param name="Text">A shape's text or a connector's label, when only one is selected.</param>
/// <param name="Routing">How the selected connectors go between shapes.</param>
/// <param name="Heads">Which of their ends have a head.</param>
/// <param name="FontFamily">The font of the text.</param>
/// <param name="TextOutlineWidth">The edge around the text's letters, in pixels; 0 for none.</param>
/// <param name="TextOutlineColor">The color of that edge.</param>
/// <param name="Locks">The locks every selected shape has, so a locked field can't be typed in.</param>
/// <param name="LineDirection">Which way the selected lines on their own may point.</param>
/// <param name="BottomCornerRadius">How round the bottom corners are; the top ones' is the corner radius.</param>
/// <param name="TitleFill">
///     A selected container's title band, or a table's header; <see cref="Color.Empty"/> for none.
/// </param>
/// <param name="HasHeader">Whether a selected table's first row is a header; null when no table is selected.</param>
/// <param name="TextFormat">
///     The formats every selected text has all of (bold, italic), which Bold and Italic take away; null when nothing
///     selected has text.
/// </param>
/// <param name="TextAlignment">Where the lines of the text go.</param>
/// <param name="HasImages">True when images are selected, whose size can be reset.</param>
/// <param name="Name">
///     The name of the one shape or connector selected, empty for none; null when not exactly one is selected.
/// </param>
public sealed record DiagramPropertiesModel(
    string Title,
    Rectangle? Bounds = null,
    int? CornerRadius = null,
    Color? Fill = null,
    Color? Line = null,
    int? LineWidth = null,
    bool? Dashed = null,
    Color? TextColor = null,
    int? FontSize = null,
    string? Text = null,
    DiagramRouting? Routing = null,
    DiagramArrowHeads? Heads = null,
    string? FontFamily = null,
    int? TextOutlineWidth = null,
    Color? TextOutlineColor = null,
    DiagramLock? Locks = null,
    DiagramLineDirection? LineDirection = null,
    bool HasImages = false,
    DiagramTextAlignment? TextAlignment = null,
    Color? TitleFill = null,
    int? BottomCornerRadius = null,
    string? Name = null,
    bool? HasHeader = null,
    DiagramTextFormat? TextFormat = null);
