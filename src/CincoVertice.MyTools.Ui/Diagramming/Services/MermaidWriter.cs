using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     Writes shapes and the connectors between them as a Mermaid flowchart: each shape a node with its text and the
///     brackets of its kind, each connector a link with its label, and containers subgraphs around the shapes inside
///     them. A Mermaid object is written as the shapes it holds. Texts, images and lines on their own have no
///     Mermaid node, so they're left out. It goes left to right when the links mostly do, else top down.
/// </summary>
public static partial class MermaidWriter
{
    private const string Indent = "    ";

    /// <param name="diagram">What to write.</param>
    /// <param name="shapeIds">The shapes to write, with the connectors between them; null for all.</param>
    public static string Write(DiagramModel diagram, IReadOnlySet<int>? shapeIds = null)
    {
        DiagramModel converted = Converted(diagram, shapeIds);
        List<DiagramShapeModel> nodes = [.. converted.Shapes.Where(IsNode)];
        List<DiagramShapeModel> containers =
            [.. converted.Shapes.Where(shape => shape.Kind == DiagramShapeKind.Container)];
        Dictionary<int, string> names = NamesOf(nodes, containers);
        List<DiagramConnectorModel> links =
        [
            .. converted.Connectors.Where(connector => connector.FromShapeId is int from && names.ContainsKey(from)
                && connector.ToShapeId is int to && names.ContainsKey(to)
                && nodes.Any(node => node.Id == from) && nodes.Any(node => node.Id == to)),
        ];

        var text = new StringBuilder();

        text.Append("flowchart ").Append(DirectionOf(links, converted)).Append('\n');

        // Each shape in the smallest container around it; each container in the smallest one around it
        Dictionary<int, int?> parentOf = [];

        foreach (DiagramShapeModel shape in nodes.Concat(containers))
        {
            parentOf[shape.Id] = containers
                .Where(container => container.Id != shape.Id && Contains(container.Bounds, shape.Bounds))
                .OrderBy(container => container.Bounds.Width * container.Bounds.Height)
                .FirstOrDefault()?.Id;
        }

        void WriteIn(int? parent, int depth)
        {
            string indent = string.Concat(Enumerable.Repeat(Indent, depth));

            foreach (DiagramShapeModel node in nodes.Where(node => parentOf[node.Id] == parent))
            {
                text.Append(indent).Append(names[node.Id]).Append(NodeText(node)).Append('\n');
            }

            foreach (DiagramShapeModel container in containers.Where(container => parentOf[container.Id] == parent))
            {
                text.Append(indent).Append("subgraph ").Append(names[container.Id])
                    .Append("[\"").Append(Escaped(container.Text.Length > 0 ? container.Text : " ")).Append("\"]\n");
                WriteIn(container.Id, depth + 1);
                text.Append(indent).Append("end\n");
            }
        }

        WriteIn(null, 1);

        foreach (DiagramConnectorModel link in links)
        {
            text.Append(Indent).Append(LinkText(link, names)).Append('\n');
        }

        return text.ToString();
    }

    // Mermaid objects as what they hold; only the shapes asked for, the containers around them, the connectors
    // between them
    private static DiagramModel Converted(DiagramModel diagram, IReadOnlySet<int>? shapeIds)
    {
        DiagramModel visible = diagram.Visible();
        IEnumerable<DiagramShapeModel> asked = shapeIds is null
            ? visible.Shapes
            : visible.Shapes.Where(shape => shapeIds.Contains(shape.Id));
        List<DiagramShapeModel> shapes = [];
        List<DiagramConnectorModel> connectors = [.. visible.Connectors];
        int next = diagram.NextId;

        foreach (DiagramShapeModel shape in asked)
        {
            if (shape.Kind != DiagramShapeKind.Mermaid)
            {
                shapes.Add(shape);

                continue;
            }

            int first = next;
            (IReadOnlyList<DiagramShapeModel> inside, IReadOnlyList<DiagramConnectorModel> links) =
                DiagramMermaid.ContentOf(shape, local => first + local);

            shapes.AddRange(inside);
            connectors.AddRange(links);
            next = first + inside.Count + links.Count + 1;
        }

        return visible with { Shapes = shapes, Connectors = connectors };
    }

    private static bool IsNode(DiagramShapeModel shape) =>
        shape.Kind is not (DiagramShapeKind.Text or DiagramShapeKind.Image or DiagramShapeKind.Container
            or DiagramShapeKind.Mermaid or DiagramShapeKind.Table);

    // A shape's name in the layers panel when it can be a node's, else n1, n2...; s1, s2... for containers
    private static Dictionary<int, string> NamesOf(List<DiagramShapeModel> nodes, List<DiagramShapeModel> containers)
    {
        Dictionary<int, string> names = [];
        HashSet<string> taken = new(StringComparer.Ordinal) { "end", "subgraph", "graph", "flowchart" };

        void Name(DiagramShapeModel shape, string prefix, int index)
        {
            string name = shape.Name is string own && NameRegex().IsMatch(own) && !taken.Contains(own)
                ? own
                : $"{prefix}{index}";

            while (!taken.Add(name))
            {
                name += "_";
            }

            names[shape.Id] = name;
        }

        for (int i = 0; i < nodes.Count; i++)
        {
            Name(nodes[i], "n", i + 1);
        }

        for (int i = 0; i < containers.Count; i++)
        {
            Name(containers[i], "s", i + 1);
        }

        return names;
    }

    private static string NodeText(DiagramShapeModel shape)
    {
        string text = $"\"{Escaped(shape.Text.Length > 0 ? shape.Text : " ")}\"";

        return shape.Kind switch
        {
            DiagramShapeKind.RoundedRectangle => $"({text})",
            DiagramShapeKind.Ellipse => $"(({text}))",
            DiagramShapeKind.Diamond => $"{{{text}}}",
            DiagramShapeKind.Hexagon => $"{{{{{text}}}}}",
            DiagramShapeKind.Parallelogram => $"[/{text}/]",
            DiagramShapeKind.Cylinder => $"[({text})]",
            DiagramShapeKind.Document => $">{text}]",
            _ => $"[{text}]",
        };
    }

    // Start-only heads are written the other way around, as Mermaid has no <--
    private static string LinkText(DiagramConnectorModel link, Dictionary<int, string> names)
    {
        bool isTurned = link.Heads == DiagramArrowHeads.Start;
        string from = names[isTurned ? link.ToShapeId!.Value : link.FromShapeId!.Value];
        string to = names[isTurned ? link.FromShapeId!.Value : link.ToShapeId!.Value];
        bool hasEnd = link.Heads is DiagramArrowHeads.End or DiagramArrowHeads.Start or DiagramArrowHeads.Both;
        string line = (link.Style.Dashed, hasEnd) switch
        {
            (true, true) => "-.->",
            (true, false) => "-.-",
            (false, true) => "-->",
            _ => "---",
        };

        if (link.Heads == DiagramArrowHeads.Both)
        {
            line = "<" + line;
        }

        string label = link.Label.Length > 0 ? $"|\"{Escaped(link.Label)}\"|" : string.Empty;

        return $"{from} {line}{label} {to}";
    }

    // Left to right when the links go more across than down, as the shapes are laid out
    private static string DirectionOf(List<DiagramConnectorModel> links, DiagramModel diagram)
    {
        float across = 0;
        float down = 0;

        foreach (DiagramConnectorModel link in links)
        {
            Rectangle from = diagram.Shapes.First(shape => shape.Id == link.FromShapeId).Bounds;
            Rectangle to = diagram.Shapes.First(shape => shape.Id == link.ToShapeId).Bounds;

            across += Math.Abs((to.Left + to.Right - from.Left - from.Right) / 2f);
            down += Math.Abs((to.Top + to.Bottom - from.Top - from.Bottom) / 2f);
        }

        return across > down ? "LR" : "TD";
    }

    private static bool Contains(Rectangle outer, Rectangle inner) =>
        outer.Contains(inner) && outer != inner;

    // Quotes as Mermaid writes them, new lines as <br>
    private static string Escaped(string text) => text
        .Replace("\"", "#quot;", StringComparison.Ordinal)
        .Replace("\r\n", "<br>", StringComparison.Ordinal)
        .Replace("\n", "<br>", StringComparison.Ordinal);

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex NameRegex();
}
