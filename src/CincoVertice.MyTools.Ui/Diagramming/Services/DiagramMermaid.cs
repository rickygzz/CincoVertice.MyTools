using System.Drawing;
using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     The Mermaid objects of a diagram (<see cref="DiagramShapeKind.Mermaid"/>): their text laid out
///     (<see cref="MermaidLayout"/>), fitted in their box, never larger than it's laid out, and centered in it. Every
///     renderer draws <see cref="Drawn"/>, in which each object is its box and the shapes and connectors it holds;
///     the editor picks and moves the object as one shape.
/// </summary>
public static partial class DiagramMermaid
{
    /// <summary>Room between an object's box and what it holds.</summary>
    public const int Padding = 16;

    /// <summary>The text a new object starts with.</summary>
    public const string Sample =
        "flowchart TD\n"
        + "    A[Start] --> B{Is it working?}\n"
        + "    B -->|Yes| C[Great]\n"
        + "    B -->|No| D[Fix it]\n"
        + "    D --> B";

    /// <summary>What an object with no text says, on the canvas.</summary>
    public const string EmptyText = "Double-click to write a Mermaid flowchart";

    // The ids of what an object holds when it's drawn: below zero, so they never meet a shape's
    private const int IdsPerObject = 100_000;

    private static readonly Color _frameColor = Color.FromArgb(150, 150, 150);
    private static readonly Color _problemColor = Color.FromArgb(200, 30, 30);
    private static readonly Dictionary<(string Text, DiagramStyleModel Style), MermaidLayoutModel?> _layouts = [];
    private static readonly Lock _lock = new();

    /// <summary>
    ///     The diagram as drawn: each Mermaid object its box, with the same id, so the connectors attached to it are
    ///     still drawn, then what it holds. On the canvas (<paramref name="withFrames"/>) the box is a dashed line;
    ///     in a file it shows only when the text can't be drawn, saying why.
    /// </summary>
    public static DiagramModel Drawn(DiagramModel diagram, bool withFrames)
    {
        if (!diagram.Shapes.Any(shape => shape.Kind == DiagramShapeKind.Mermaid))
        {
            return diagram;
        }

        List<DiagramShapeModel> shapes = [];
        List<DiagramConnectorModel> connectors = [.. diagram.Connectors];

        foreach (DiagramShapeModel shape in diagram.Shapes)
        {
            if (shape.Kind != DiagramShapeKind.Mermaid)
            {
                shapes.Add(shape);

                continue;
            }

            string? problem = ProblemOf(shape.Text);

            shapes.Add(FrameOf(shape, problem, withFrames));

            if (problem is null)
            {
                (IReadOnlyList<DiagramShapeModel> inside, IReadOnlyList<DiagramConnectorModel> links) =
                    ContentOf(shape, local => -((shape.Id * IdsPerObject) + local));

                shapes.AddRange(inside);
                connectors.AddRange(links);
            }
        }

        return diagram with { Shapes = shapes, Connectors = connectors };
    }

    /// <summary>Why an object's text can't be drawn; null when it can. An empty text can't either.</summary>
    public static string? ProblemOf(string text) =>
        text.Trim().Length == 0 ? EmptyText : MermaidParser.ProblemOf(text);

    /// <summary>The layout of a text in a style; null when it can't be read. Kept, as each paint asks again.</summary>
    public static MermaidLayoutModel? LayoutOf(string text, DiagramStyleModel style)
    {
        lock (_lock)
        {
            if (_layouts.TryGetValue((text, style), out MermaidLayoutModel? kept))
            {
                return kept;
            }

            MermaidLayoutModel? layout;

            try
            {
                layout = MermaidLayout.Layout(MermaidParser.Parse(text), style);
            }
            catch (MermaidException)
            {
                layout = null;
            }

            // A few at most: each change of the text or style while it's edited makes another
            if (_layouts.Count >= 32)
            {
                _layouts.Clear();
            }

            _layouts[(text, style)] = layout;

            return layout;
        }
    }

    /// <summary>How large an object's box is to hold its text at its own size: its layout and the padding.</summary>
    public static Size SizeFor(string text, DiagramStyleModel style) => LayoutOf(text, style) is { } layout
        && layout.Size.Width > 0
            ? new Size(layout.Size.Width + (2 * Padding), layout.Size.Height + (2 * Padding))
            : new Size(320, 120);

    /// <summary>
    ///     The shapes and connectors an object holds, where they're drawn in its box, smaller when it's smaller than
    ///     its layout, their fonts and lines too. Ids come from <paramref name="idOf"/>, given each one's in the layout.
    /// </summary>
    public static (IReadOnlyList<DiagramShapeModel> Shapes, IReadOnlyList<DiagramConnectorModel> Connectors) ContentOf(
        DiagramShapeModel shape,
        Func<int, int> idOf)
    {
        if (LayoutOf(shape.Text, shape.Style) is not { Size.Width: > 0 } layout)
        {
            return ([], []);
        }

        Rectangle box = shape.Bounds;
        float scale = Math.Min(
            1f,
            Math.Min(
                (box.Width - (2f * Padding)) / layout.Size.Width,
                (box.Height - (2f * Padding)) / Math.Max(1, layout.Size.Height)));

        if (scale <= 0.02f)
        {
            return ([], []);
        }

        float left = box.Left + ((box.Width - (layout.Size.Width * scale)) / 2);
        float top = box.Top + ((box.Height - (layout.Size.Height * scale)) / 2);

        Point At(Point point) => new(
            (int)Math.Round(left + (point.X * scale)),
            (int)Math.Round(top + (point.Y * scale)));

        DiagramStyleModel Scaled(DiagramStyleModel style) => style with
        {
            FontSize = Math.Max(1, (int)Math.Round(style.FontSize * scale)),
            LineWidth = style.LineWidth == 0 ? 0 : Math.Max(1, (int)Math.Round(style.LineWidth * scale)),
        };

        List<DiagramShapeModel> shapes =
        [
            .. layout.Shapes.Select(inside =>
            {
                Point topLeft = At(inside.Bounds.Location);
                Point bottomRight = At(new Point(inside.Bounds.Right, inside.Bounds.Bottom));

                return inside with
                {
                    Id = idOf(inside.Id),
                    Bounds = Rectangle.FromLTRB(topLeft.X, topLeft.Y, bottomRight.X, bottomRight.Y),
                    Style = Scaled(inside.Style),
                };
            }),
        ];
        List<DiagramConnectorModel> connectors =
        [
            .. layout.Connectors.Select(connector => connector with
            {
                Id = idOf(connector.Id),
                FromShapeId = connector.FromShapeId is int from ? idOf(from) : null,
                ToShapeId = connector.ToShapeId is int to ? idOf(to) : null,
                Bends = connector.Bends?.Select(At).ToList(),
                Style = Scaled(connector.Style),
            }),
        ];

        return (shapes, connectors);
    }

    /// <summary>
    ///     The Mermaid text in a file: all of a .mmd file, or the first ```mermaid block of a Markdown one, or all of
    ///     it when it has none.
    /// </summary>
    public static string TextOfFile(string content)
    {
        Match block = MarkdownBlockRegex().Match(content);

        return (block.Success ? block.Groups["text"].Value : content).Replace("\r\n", "\n", StringComparison.Ordinal)
            .Trim();
    }

    /// <summary>Whether a text pasted is a Mermaid flowchart, to make an object of.</summary>
    public static bool IsFlowchart(string text) =>
        text.Trim().Length > 0 && FirstLineRegex().IsMatch(text.TrimStart()) && MermaidParser.ProblemOf(text) is null;

    // The object's own box: its id, its style's lines dashed on the canvas, or none in a file, and why it can't be
    // drawn when it can't
    private static DiagramShapeModel FrameOf(DiagramShapeModel shape, string? problem, bool withFrames)
    {
        bool shows = withFrames || problem is not null;

        return new DiagramShapeModel(
            shape.Id,
            DiagramShapeKind.Rectangle,
            shape.Bounds,
            problem ?? string.Empty,
            new DiagramStyleModel(
                Color.Empty,
                _frameColor,
                shows ? 1 : 0,
                shows,
                problem == EmptyText ? _frameColor : _problemColor,
                Math.Max(10, shape.Style.FontSize - 2),
                shape.Style.FontFamily),
            CornerRadius: 0);
    }

    [GeneratedRegex(@"```mermaid[^\n]*\n(?<text>.*?)```", RegexOptions.Singleline)]
    private static partial Regex MarkdownBlockRegex();

    [GeneratedRegex(@"^(---|%%|flowchart\b|graph\b)", RegexOptions.IgnoreCase)]
    private static partial Regex FirstLineRegex();
}
