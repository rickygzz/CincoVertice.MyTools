using System.Drawing;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     A diagram as JSON: what's kept inside its SVG file to open it again, and what's on the clipboard between copy
///     and paste.
/// </summary>
public static class DiagramJson
{
    private const string FormatName = "mytools-diagram";
    private const int MinFontSize = 6;
    private const int MaxFontSize = 400;
    private const int MaxLineWidth = 100;

    // What every text used before a font could be chosen, so older diagrams keep their look
    private const string OlderFilesFontFamily = "Segoe UI";

    // A title fill of none, a see-through band
    private const string NoColor = "none";

    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Write(DiagramModel diagram)
    {
        var file = new DiagramFile(
            FormatName,
            1,
            [.. diagram.Shapes.Select(shape => new ShapeFile(
                shape.Id,
                shape.Kind,
                shape.Bounds.X,
                shape.Bounds.Y,
                shape.Bounds.Width,
                shape.Bounds.Height,
                shape.Text,
                StyleFile.From(shape.Style),
                shape.GroupId,
                shape.CornerRadius,
                shape.Locks == DiagramLock.None ? null : shape.Locks,
                shape.Image,
                shape.BottomCornerRadius,
                shape.InnerGroupIds is { Count: > 0 } inner ? [.. inner] : null,
                SpanFile.From(shape.TextSpans),
                NameOrNull(shape.Name),
                shape.IsHidden ? true : null,
                shape.IsLocked ? true : null,
                TableFile.From(shape.Table),
                shape.QuarterTurns % 4 == 0 ? null : shape.QuarterTurns % 4,
                shape.IsMirrored ? true : null))],
            [.. diagram.Connectors.Select(connector => new ConnectorFile(
                connector.Id,
                connector.FromShapeId,
                connector.ToShapeId,
                connector.Routing,
                connector.Heads,
                connector.Label,
                StyleFile.From(connector.Style),
                connector.FromSide,
                connector.ToSide,
                connector.Bends?.Select(bend => new PointFile(bend.X, bend.Y)).ToList(),
                connector.FromPoint is Point from ? new PointFile(from.X, from.Y) : null,
                connector.ToPoint is Point to ? new PointFile(to.X, to.Y) : null,
                connector.Direction == DiagramLineDirection.Free ? null : connector.Direction,
                SpanFile.From(connector.LabelSpans),
                NameOrNull(connector.Name),
                connector.IsHidden ? true : null,
                connector.IsLocked ? true : null,
                connector.LabelPosition))],
            NameOrNull(diagram.Theme));

        return JsonSerializer.Serialize(file, _options);
    }

    /// <summary>
    ///     Reads a diagram. Sizes and fonts out of range are brought into range; a connector without both of its
    ///     shapes, and a line without both of its points or of no length, are left out.
    /// </summary>
    /// <exception cref="InvalidDataException">The text isn't a diagram.</exception>
    public static DiagramModel Read(string json)
    {
        DiagramFile? file;

        try
        {
            file = JsonSerializer.Deserialize<DiagramFile>(json, _options);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("This isn't a diagram.", ex);
        }

        if (file?.Format != FormatName || !HasOnlyKnownEntries(file))
        {
            throw new InvalidDataException("This isn't a diagram.");
        }

        List<DiagramShapeModel> shapes = [.. (file.Shapes ?? []).Select(ToShape)];
        List<int> ids = [.. shapes.Select(shape => shape.Id), .. (file.Connectors ?? []).Select(c => c.Id)];

        if (ids.Count != ids.Distinct().Count())
        {
            throw new InvalidDataException("This diagram has two parts with the same id.");
        }

        HashSet<int> shapeIds = [.. shapes.Select(shape => shape.Id)];
        List<DiagramConnectorModel> connectors = [];

        foreach (ConnectorFile c in file.Connectors ?? [])
        {
            if (c is { FromShapeId: null, ToShapeId: null, FromPoint: { } from, ToPoint: { } to })
            {
                // A line of no length has no direction for its heads
                if (from != to)
                {
                    DiagramConnectorModel line = DiagramConnectorModel.Line(
                        c.Id,
                        new Point(from.X, from.Y),
                        new Point(to.X, to.Y),
                        c.Heads,
                        ToStyle(c.Style)) with
                    {
                        Label = c.Label ?? string.Empty,
                        Direction = DirectionOf(c),
                        LabelSpans = SpanFile.ToSpans(c.LabelSpans, c.Label ?? string.Empty),
                        Name = NameOrNull(c.Name),
                        IsHidden = c.Hidden == true,
                        IsLocked = c.Locked == true,
                        LabelPosition = LabelPositionOf(c.LabelPosition),
                    };

                    connectors.Add(line.Aligned());
                }
            }
            else if (c is { FromShapeId: int fromId, ToShapeId: int toId }
                && fromId != toId
                && shapeIds.Contains(fromId)
                && shapeIds.Contains(toId))
            {
                connectors.Add(new DiagramConnectorModel(
                    c.Id,
                    fromId,
                    toId,
                    c.Routing,
                    c.Heads,
                    c.Label ?? string.Empty,
                    ToStyle(c.Style),
                    c.FromSide,
                    c.ToSide,
                    c.Bends is { Count: > 0 } bends ? [.. bends.Select(bend => new Point(bend.X, bend.Y))] : null,
                    LabelSpans: SpanFile.ToSpans(c.LabelSpans, c.Label ?? string.Empty),
                    Name: NameOrNull(c.Name),
                    IsHidden: c.Hidden == true,
                    IsLocked: c.Locked == true,
                    LabelPosition: LabelPositionOf(c.LabelPosition)));
            }
        }

        return new DiagramModel(shapes, connectors, NameOrNull(file.Theme));
    }

    /// <summary>
    ///     JSON can have null in a list, and a number for a value no kind has, which the code after this doesn't expect:
    ///     a form's list of arrows, for one, throws on an index it doesn't have.
    /// </summary>
    private static bool HasOnlyKnownEntries(DiagramFile file) =>
        (file.Shapes ?? []).All(shape => shape is not null
            && Enum.IsDefined(shape.Kind)
            && (shape.TextSpans ?? []).All(span => span is not null))
        && (file.Connectors ?? []).All(connector => connector is not null
            && Enum.IsDefined(connector.Routing)
            && Enum.IsDefined(connector.Heads)
            && (connector.FromSide is not DiagramSide from || Enum.IsDefined(from))
            && (connector.ToSide is not DiagramSide to || Enum.IsDefined(to))
            && (connector.Bends ?? []).All(bend => bend is not null)
            && (connector.LabelSpans ?? []).All(span => span is not null));

    /// <summary>A label's place from a file written by hand, brought onto its line.</summary>
    private static float? LabelPositionOf(float? position) =>
        position is float value && float.IsFinite(value) ? Math.Clamp(value, 0, 1) : null;

    /// <summary>A name of only spaces is none.</summary>
    private static string? NameOrNull(string? name) => string.IsNullOrWhiteSpace(name) ? null : name.Trim();

    /// <summary>A value no direction has, from a file written by hand, leaves the line free.</summary>
    private static DiagramLineDirection DirectionOf(ConnectorFile connector) =>
        connector.Direction is DiagramLineDirection direction && Enum.IsDefined(direction)
            ? direction
            : DiagramLineDirection.Free;

    private static DiagramShapeModel ToShape(ShapeFile shape) => new(
        shape.Id,
        shape.Kind,
        new Rectangle(shape.X, shape.Y, Math.Max(shape.Width, 1), Math.Max(shape.Height, 1)),
        shape.Text ?? string.Empty,
        ToStyle(shape.Style),
        shape.GroupId,
        shape.CornerRadius is int radius ? Math.Max(radius, 0) : null,

        // Values no lock has, from a file written by hand, are left out
        (shape.Locks ?? DiagramLock.None) & DiagramLock.All,
        shape.Kind == DiagramShapeKind.Image ? shape.Image ?? string.Empty : null,
        shape.BottomCornerRadius is int bottom ? Math.Max(bottom, 0) : null,

        // Groups inside one only mean something in a group
        shape.GroupId is not null && shape.InnerGroupIds is { Count: > 0 } inner ? [.. inner] : null,
        SpanFile.ToSpans(shape.TextSpans, shape.Text ?? string.Empty),
        NameOrNull(shape.Name),
        shape.Hidden == true,
        shape.Locked == true,

        // A table always has one: a file written by hand without it gets the new table's
        shape.Kind == DiagramShapeKind.Table ? DiagramTable.Normalized(shape.Table?.ToTable() ?? DiagramTable.Default) : null,

        // Only shapes that can be turned are, a quarter at a time, from a file written by hand too
        DiagramTurn.CanTurn(shape.Kind) ? (((shape.QuarterTurns ?? 0) % 4) + 4) % 4 : 0,
        DiagramTurn.CanTurn(shape.Kind) && shape.Mirrored == true);

    /// <summary>A style read from a file, with values out of range brought into range.</summary>
    internal static DiagramStyleModel ToStyle(StyleFile? style) => new(
        ParseColor(style?.Fill, Color.Empty),
        ParseColor(style?.Line, Color.Black),
        Math.Clamp(style?.LineWidth ?? 2, 0, MaxLineWidth),
        style?.Dashed ?? false,
        ParseColor(style?.TextColor, Color.Black),
        Math.Clamp(style?.FontSize ?? 14, MinFontSize, MaxFontSize),
        string.IsNullOrWhiteSpace(style?.FontFamily) ? OlderFilesFontFamily : style.FontFamily,
        Math.Clamp(style?.TextOutlineWidth ?? 0, 0, DiagramStyleModel.MaxTextOutlineWidth),
        ParseColor(style?.TextOutlineColor, DiagramStyleModel.DefaultTextOutlineColor),

        // Centered in a file from before it could be chosen, or with a value no alignment has
        style?.TextAlignment is DiagramTextAlignment alignment && Enum.IsDefined(alignment)
            ? alignment
            : DiagramTextAlignment.Center,
        ParseTitleFill(style?.TitleFill));

    /// <summary>None, a see-through title band, is "none": a color has no way to say so.</summary>
    private static string? FormatTitleFill(Color color) =>
        color is { IsEmpty: false, A: 0 } ? NoColor : FormatColor(color);

    private static Color ParseTitleFill(string? text) =>
        string.Equals(text, NoColor, StringComparison.OrdinalIgnoreCase)
            ? DiagramStyleModel.NoTitleFill
            : ParseColor(text, Color.Empty);

    private static string? FormatColor(Color color) =>
        color.IsEmpty ? null : $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private static Color ParseColor(string? text, Color fallback)
    {
        if (text is not { Length: 7 } || text[0] != '#'
            || !int.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int rgb))
        {
            return fallback;
        }

        return Color.FromArgb(255, Color.FromArgb(rgb));
    }

    private sealed record DiagramFile(
        string? Format,
        int Version,
        List<ShapeFile>? Shapes,
        List<ConnectorFile>? Connectors,
        string? Theme = null);

    private sealed record ShapeFile(
        int Id,
        DiagramShapeKind Kind,
        int X,
        int Y,
        int Width,
        int Height,
        string? Text,
        StyleFile? Style,
        int? GroupId,
        int? CornerRadius,
        DiagramLock? Locks = null,
        string? Image = null,
        int? BottomCornerRadius = null,
        List<int>? InnerGroupIds = null,
        List<SpanFile>? TextSpans = null,
        string? Name = null,
        bool? Hidden = null,
        bool? Locked = null,
        TableFile? Table = null,
        int? QuarterTurns = null,
        bool? Mirrored = null);

    /// <summary>A table's cells, row by row; its header written only when it has none, its sizes once dragged.</summary>
    private sealed record TableFile(
        List<List<string?>?>? Rows,
        bool? Header = null,
        List<int>? ColumnWidths = null,
        List<int>? RowHeights = null)
    {
        public static TableFile? From(DiagramTableModel? table) => table is null
            ? null
            : new TableFile(
                [.. table.Rows.Select(row => (List<string?>?)[.. row])],
                table.HasHeader ? null : false,
                table.ColumnWidths is { } widths ? [.. widths] : null,
                table.RowHeights is { } heights ? [.. heights] : null);

        public DiagramTableModel ToTable() => new(
            [.. (Rows ?? []).Select(row => (IReadOnlyList<string>)[.. (row ?? []).Select(cell => cell ?? string.Empty)])],
            Header ?? true,
            ColumnWidths,
            RowHeights);
    }

    private sealed record ConnectorFile(
        int Id,
        int? FromShapeId,
        int? ToShapeId,
        DiagramRouting Routing,
        DiagramArrowHeads Heads,
        string? Label,
        StyleFile? Style,
        DiagramSide? FromSide,
        DiagramSide? ToSide,
        List<PointFile>? Bends,
        PointFile? FromPoint = null,
        PointFile? ToPoint = null,
        DiagramLineDirection? Direction = null,
        List<SpanFile>? LabelSpans = null,
        string? Name = null,
        bool? Hidden = null,
        bool? Locked = null,
        float? LabelPosition = null);

    private sealed record PointFile(int X, int Y);

    /// <summary>A part of a text in bold or italic, as it's written in a file.</summary>
    private sealed record SpanFile(int Start, int Length, DiagramTextFormat Format)
    {
        public static List<SpanFile>? From(IReadOnlyList<DiagramTextSpanModel>? spans) => spans is { Count: > 0 }
            ? [.. spans.Select(span => new SpanFile(span.Start, span.Length, span.Format))]
            : null;

        /// <summary>Cut to the text and merged, since a file written by hand can have them any way.</summary>
        public static IReadOnlyList<DiagramTextSpanModel>? ToSpans(List<SpanFile>? spans, string text) =>
            DiagramRichText.OrNull(DiagramRichText.Valid(
                text,
                [.. (spans ?? []).Select(span => new DiagramTextSpanModel(span.Start, span.Length, span.Format))]));
    }

    /// <summary>A style as it's written in a file.</summary>
    internal sealed record StyleFile(
        string? Fill,
        string? Line,
        int LineWidth,
        bool Dashed,
        string? TextColor,
        int FontSize,
        string? FontFamily,
        int TextOutlineWidth = 0,
        string? TextOutlineColor = null,
        DiagramTextAlignment? TextAlignment = null,
        string? TitleFill = null)
    {
        public static StyleFile From(DiagramStyleModel style) => new(
            FormatColor(style.Fill),
            FormatColor(style.Line),
            style.LineWidth,
            style.Dashed,
            FormatColor(style.TextColor),
            style.FontSize,
            style.FontFamily,
            style.TextOutlineWidth,
            FormatColor(style.TextOutlineColor),

            // Written only when not centered, so older diagrams' files are as they were
            style.TextAlignment == DiagramTextAlignment.Center ? null : style.TextAlignment,
            FormatTitleFill(style.TitleFill));
    }
}
