using System.Drawing;

namespace CincoVertice.MyTools.Ui.Diagramming.Models;

/// <summary>
///     A shape on the canvas.
/// </summary>
/// <param name="Id">Unique in its diagram; connectors refer to it.</param>
/// <param name="Kind">Which shape it is.</param>
/// <param name="Bounds">Where it is, in diagram pixels.</param>
/// <param name="Text">The text inside it, which can have several lines.</param>
/// <param name="Style">How it looks.</param>
/// <param name="GroupId">
///     The shapes with the same value are selected and moved together; null for no group. It's the outermost group
///     the shape is in.
/// </param>
/// <param name="CornerRadius">How round a rectangle's corners are, in pixels; null for its kind's usual ones.</param>
/// <param name="Locks">What of <paramref name="Bounds"/> stays as it is when the shape is moved or scaled.</param>
/// <param name="BottomCornerRadius">
///     How round a rectangle's or a container's bottom corners are; null, in a diagram from before they had their
///     own, for as round as its top ones, <paramref name="CornerRadius"/>. Editing either sets both.
/// </param>
/// <param name="Image">
///     The SVG markup an image shows, as <see cref="Services.DiagramSvgImage.Prepare"/> gives it; null for other kinds.
/// </param>
/// <param name="InnerGroupIds">
///     The groups inside <paramref name="GroupId"/> the shape is also in, from the innermost to the one just inside
///     it: ungrouping makes the last one its group again. Null when there are none.
/// </param>
/// <param name="TextSpans">The parts of <paramref name="Text"/> in bold or italic; null or none for plain text.</param>
/// <param name="Name">What the user calls it, shown in the layers panel; null for none.</param>
/// <param name="IsHidden">True when it isn't drawn, on the canvas or in a file, nor picked by a click.</param>
/// <param name="IsLocked">
///     True when clicks on the canvas go through it, so it can't be picked or moved there; unlike
///     <paramref name="Locks"/>, which keep its place and size as it's moved.
/// </param>
/// <param name="Table">A table's rows and columns; null for other kinds.</param>
/// <param name="QuarterTurns">
///     How many quarter turns, clockwise, its outline or image is turned in its box, 0 to 3; its text stays level.
///     <paramref name="Bounds"/> is the box as turned (<see cref="Services.DiagramTurn"/>).
/// </param>
/// <param name="IsMirrored">True when its outline or image is mirrored left to right, before it's turned.</param>
public sealed record DiagramShapeModel(
    int Id,
    DiagramShapeKind Kind,
    Rectangle Bounds,
    string Text,
    DiagramStyleModel Style,
    int? GroupId = null,
    int? CornerRadius = null,
    DiagramLock Locks = DiagramLock.None,
    string? Image = null,
    int? BottomCornerRadius = null,
    IReadOnlyList<int>? InnerGroupIds = null,
    IReadOnlyList<DiagramTextSpanModel>? TextSpans = null,
    string? Name = null,
    bool IsHidden = false,
    bool IsLocked = false,
    DiagramTableModel? Table = null,
    int QuarterTurns = 0,
    bool IsMirrored = false);
