using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     Reads a Mermaid flowchart (flowchart or graph): nodes with their shapes, links with their labels, chains
///     (A --> B --> C), several at once (A &amp; B --> C), subgraphs and comments. Styling lines (classDef, style,
///     linkStyle, click) are skipped: the diagram's own style draws it. Other kinds of Mermaid diagram are refused.
/// </summary>
public static partial class MermaidParser
{
    // The other kinds of Mermaid diagram, which can't be drawn as boxes and lines here
    private static readonly string[] _otherKinds =
    [
        "sequenceDiagram", "classDiagram", "stateDiagram", "stateDiagram-v2", "erDiagram", "gantt", "pie",
        "journey", "gitGraph", "mindmap", "timeline", "quadrantChart", "requirementDiagram", "C4Context",
        "sankey-beta", "xychart-beta", "block-beta", "packet-beta", "architecture-beta", "kanban",
    ];

    // A node's brackets, the longest openings first: (( before (, [( before [
    private static readonly (string Open, string[] Close, DiagramShapeKind Kind)[] _shapes =
    [
        ("(((", [")))"], DiagramShapeKind.Ellipse),
        ("((", ["))"], DiagramShapeKind.Ellipse),
        ("([", ["])"], DiagramShapeKind.RoundedRectangle),
        ("[[", ["]]"], DiagramShapeKind.Rectangle),
        ("[(", [")]"], DiagramShapeKind.Cylinder),
        ("{{", ["}}"], DiagramShapeKind.Hexagon),
        ("[/", ["/]", "\\]"], DiagramShapeKind.Parallelogram),
        ("[\\", ["\\]", "/]"], DiagramShapeKind.Parallelogram),
        (">", ["]"], DiagramShapeKind.Document),
        ("[", ["]"], DiagramShapeKind.Rectangle),
        ("(", [")"], DiagramShapeKind.RoundedRectangle),
        ("{", ["}"], DiagramShapeKind.Diamond),
    ];

    /// <exception cref="MermaidException">The text isn't a flowchart, or a line of it can't be read.</exception>
    public static MermaidGraphModel Parse(string text)
    {
        var reader = new Reader();
        string[] lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        bool isInFrontMatter = false;
        bool hasHeader = false;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            int number = i + 1;

            // A --- block at the very top holds settings, such as a title
            if (!hasHeader && line == "---")
            {
                isInFrontMatter = !isInFrontMatter;

                continue;
            }

            if (isInFrontMatter || line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            List<string> statements = SplitStatements(line);

            if (!hasHeader)
            {
                reader.Direction = HeaderOf(statements[0], number);
                hasHeader = true;
                statements.RemoveAt(0);
            }

            foreach (string statement in statements)
            {
                reader.Read(statement.Trim(), number);
            }
        }

        if (!hasHeader)
        {
            throw new MermaidException("A flowchart starts with flowchart TD, or graph LR.");
        }

        if (reader.OpenSubgraphs > 0)
        {
            throw new MermaidException($"Line {lines.Length}: a subgraph isn't closed with end.");
        }

        return reader.Graph();
    }

    /// <summary>Why a text can't be drawn; null when it can.</summary>
    public static string? ProblemOf(string text)
    {
        try
        {
            Parse(text);

            return null;
        }
        catch (MermaidException ex)
        {
            return ex.Message;
        }
    }

    private static MermaidDirection HeaderOf(string header, int number)
    {
        Match match = HeaderRegex().Match(header.Trim());

        if (match.Success)
        {
            return match.Groups["direction"].Value.ToUpperInvariant() switch
            {
                "BT" => MermaidDirection.BottomUp,
                "LR" => MermaidDirection.LeftRight,
                "RL" => MermaidDirection.RightLeft,
                _ => MermaidDirection.TopDown,
            };
        }

        string first = header.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? header;

        throw new MermaidException(_otherKinds.Contains(first, StringComparer.OrdinalIgnoreCase)
            ? $"Line {number}: only flowcharts can be drawn here, not a {first}."
            : $"Line {number}: a flowchart starts with flowchart TD, or graph LR.");
    }

    // At each ; outside quotes and brackets
    private static List<string> SplitStatements(string line)
    {
        List<string> statements = [];
        int depth = 0;
        bool isQuoted = false;
        int start = 0;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                isQuoted = !isQuoted;
            }
            else if (!isQuoted && c is '[' or '(' or '{')
            {
                depth++;
            }
            else if (!isQuoted && c is ']' or ')' or '}')
            {
                depth = Math.Max(0, depth - 1);
            }
            else if (!isQuoted && depth == 0 && c == ';')
            {
                statements.Add(line[start..i]);
                start = i + 1;
            }
        }

        statements.Add(line[start..]);

        List<string> kept = [.. statements.Where(statement => statement.Trim().Length > 0)];

        return kept.Count > 0 ? kept : [line];
    }

    /// <summary>A node's or a link's text as shown: without its quotes, &lt;br&gt; a new line, #quot; a quote.</summary>
    private static string Clean(string text)
    {
        string trimmed = text.Trim();

        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[^1] == '"')
        {
            trimmed = trimmed[1..^1];
        }

        if (trimmed.Length >= 2 && trimmed[0] == '`' && trimmed[^1] == '`')
        {
            trimmed = trimmed[1..^1];
        }

        // Font Awesome icons, as fa:fa-car: the editor has no icon font to draw them with
        trimmed = IconRegex().Replace(trimmed, string.Empty);

        return BreakRegex().Replace(trimmed, "\n")
            .Replace("#quot;", "\"", StringComparison.Ordinal)
            .Replace("#35;", "#", StringComparison.Ordinal)
            .Replace("&amp;", "&", StringComparison.Ordinal)
            .Replace("&lt;", "<", StringComparison.Ordinal)
            .Replace("&gt;", ">", StringComparison.Ordinal)
            .Trim();
    }

    [GeneratedRegex(@"^(flowchart|graph)(\s+(?<direction>TD|TB|BT|LR|RL))?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex HeaderRegex();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex BreakRegex();

    [GeneratedRegex(@"\b(fa|fab|fas|far|fal|fak):fa-[\w-]+\s*")]
    private static partial Regex IconRegex();

    // A node's name: letters, digits and _
    [GeneratedRegex(@"\G[\p{L}\p{N}_]+")]
    private static partial Regex IdRegex();

    // -->, --->, ---, ==>, ===, -.->, -.-, <-->, --o, --x, with a |label| after it or not
    [GeneratedRegex(
        @"\G(?<start><)?(?:(?<body>-{2,})(?<head>[>ox])|(?<body>-{3,})|(?<body>={2,})(?<head>[>ox])"
        + @"|(?<body>={3,})|(?<body>-\.+-)(?<head>[>ox])?)(?:\s*\|(?<label>[^|]*)\|)?")]
    private static partial Regex LinkRegex();

    // -- text -->, == text ==>, -. text .->
    [GeneratedRegex(
        @"\G(?<start><)?(?<open>--|==|-\.)\s*(?<label>[^-=.\s][^|]*?)\s*"
        + @"(?<close>-{2,}(?<head>[>ox])?|={2,}(?<head>[>ox])?|\.-+(?<head>[>ox])?)")]
    private static partial Regex LabeledLinkRegex();

    [GeneratedRegex(@"^subgraph(\s+|$)")]
    private static partial Regex SubgraphRegex();

    [GeneratedRegex(@"^(?<id>[\p{L}\p{N}_]+)\s*\[(?<title>.*)\]$")]
    private static partial Regex SubgraphTitleRegex();

    [GeneratedRegex(@"^(classDef|class|style|linkStyle|click|direction)\s")]
    private static partial Regex SkippedRegex();

    [GeneratedRegex(@"\G:::[\w-]+")]
    private static partial Regex ClassRegex();

    /// <summary>
    ///     What's read so far: nodes in the order they first appear, links, subgraphs and those still open.
    /// </summary>
    private sealed class Reader
    {
        private readonly List<string> _order = [];
        private readonly Dictionary<string, MermaidNodeModel> _nodes = new(StringComparer.Ordinal);
        private readonly List<MermaidEdgeModel> _edges = [];
        private readonly List<MermaidSubgraphModel> _subgraphs = [];
        private readonly Stack<string> _open = new();

        public MermaidDirection Direction { get; set; }

        public int OpenSubgraphs => _open.Count;

        public MermaidGraphModel Graph() =>
            new(Direction, [.. _order.Select(id => _nodes[id])], [.. _edges], [.. _subgraphs]);

        public void Read(string statement, int number)
        {
            if (statement.Length == 0 || SkippedRegex().IsMatch(statement))
            {
                return;
            }

            if (statement == "end")
            {
                if (_open.Count == 0)
                {
                    throw new MermaidException($"Line {number}: end, but no subgraph is open.");
                }

                _open.Pop();

                return;
            }

            if (SubgraphRegex().IsMatch(statement))
            {
                OpenSubgraph(statement["subgraph".Length..].Trim(), number);

                return;
            }

            ReadChain(statement, number);
        }

        private void OpenSubgraph(string rest, int number)
        {
            if (rest.Length == 0)
            {
                throw new MermaidException($"Line {number}: a subgraph needs a name.");
            }

            Match titled = SubgraphTitleRegex().Match(rest);
            string id = titled.Success ? titled.Groups["id"].Value : Clean(rest);
            string title = titled.Success ? Clean(titled.Groups["title"].Value) : Clean(rest);
            string unique = id;

            for (int i = 2; _subgraphs.Any(subgraph => subgraph.Id == unique); i++)
            {
                unique = $"{id}{i}";
            }

            _subgraphs.Add(new MermaidSubgraphModel(unique, title, _open.Count > 0 ? _open.Peek() : null));
            _open.Push(unique);
        }

        // Nodes, then a link and nodes, again and again: A & B --> C -->|yes| D
        private void ReadChain(string statement, int number)
        {
            int position = 0;
            List<string> from = ReadNodes(statement, ref position, number);

            while (true)
            {
                SkipSpaces(statement, ref position);

                if (position >= statement.Length)
                {
                    return;
                }

                (string label, DiagramArrowHeads heads, MermaidLineKind line) =
                    ReadLink(statement, ref position, number);
                List<string> to = ReadNodes(statement, ref position, number);

                foreach (string start in from)
                {
                    foreach (string end in to)
                    {
                        _edges.Add(new MermaidEdgeModel(start, end, label, heads, line));
                    }
                }

                from = to;
            }
        }

        private List<string> ReadNodes(string statement, ref int position, int number)
        {
            List<string> nodes = [ReadNode(statement, ref position, number)];

            while (true)
            {
                int after = position;

                SkipSpaces(statement, ref after);

                if (after >= statement.Length || statement[after] != '&')
                {
                    return nodes;
                }

                position = after + 1;
                nodes.Add(ReadNode(statement, ref position, number));
            }
        }

        private string ReadNode(string statement, ref int position, int number)
        {
            SkipSpaces(statement, ref position);

            Match id = IdRegex().Match(statement, position);

            if (!id.Success)
            {
                string rest = position < statement.Length ? statement[position..] : string.Empty;

                throw new MermaidException(rest.Length == 0
                    ? $"Line {number}: a link needs a node after it."
                    : $"Line {number}: a node's name was expected at \"{Shortened(rest)}\".");
            }

            position += id.Length;

            (string? text, DiagramShapeKind? kind) = ReadShape(statement, ref position, number);
            Match style = ClassRegex().Match(statement, position);

            if (style.Success)
            {
                position += style.Length;
            }

            Remember(id.Value, text, kind);

            return id.Value;
        }

        // The brackets right after a node's name, and the text in them; none when there are none
        private static (string? Text, DiagramShapeKind? Kind) ReadShape(string statement, ref int position, int number)
        {
            foreach ((string open, string[] close, DiagramShapeKind kind) in _shapes)
            {
                if (string.CompareOrdinal(statement, position, open, 0, open.Length) != 0)
                {
                    continue;
                }

                int start = position + open.Length;
                (int end, string closing) = CloseOf(statement, start, close);

                if (end < 0)
                {
                    throw new MermaidException($"Line {number}: {open} isn't closed with {close[0]}.");
                }

                position = end + closing.Length;

                return (Clean(statement[start..end]), kind);
            }

            return (null, null);
        }

        // Where the brackets close: after the closing quote when the text is quoted, so it may hold them
        private static (int End, string Closing) CloseOf(string statement, int start, string[] close)
        {
            if (start < statement.Length && statement[start] == '"')
            {
                int quote = statement.IndexOf('"', start + 1);

                if (quote > 0 && close.FirstOrDefault(c =>
                    string.CompareOrdinal(statement, quote + 1, c, 0, c.Length) == 0) is string afterQuote)
                {
                    return (quote + 1, afterQuote);
                }
            }

            return close
                .Select(c => (End: statement.IndexOf(c, start, StringComparison.Ordinal), Closing: c))
                .Where(found => found.End >= 0)
                .DefaultIfEmpty((End: -1, Closing: close[0]))
                .MinBy(found => found.End);
        }

        private static (string Label, DiagramArrowHeads Heads, MermaidLineKind Line) ReadLink(
            string statement,
            ref int position,
            int number)
        {
            Match link = LinkRegex().Match(statement, position);

            if (!link.Success)
            {
                link = LabeledLinkRegex().Match(statement, position);
            }

            if (!link.Success)
            {
                throw new MermaidException(
                    $"Line {number}: a link, as -->, was expected at \"{Shortened(statement[position..])}\".");
            }

            position += link.Length;

            string body = link.Groups["body"].Success ? link.Groups["body"].Value : link.Groups["open"].Value;
            bool hasStart = link.Groups["start"].Success;
            bool hasEnd = link.Groups["head"].Success;
            DiagramArrowHeads heads = (hasStart, hasEnd) switch
            {
                (true, true) => DiagramArrowHeads.Both,
                (true, false) => DiagramArrowHeads.Start,
                (false, true) => DiagramArrowHeads.End,
                _ => DiagramArrowHeads.None,
            };
            MermaidLineKind line = body.Contains('=') ? MermaidLineKind.Thick
                : body.Contains('.') ? MermaidLineKind.Dotted
                : MermaidLineKind.Solid;

            return (link.Groups["label"].Success ? Clean(link.Groups["label"].Value) : string.Empty, heads, line);
        }

        // A node is in the subgraph it was first written in, or the first it's written in after that
        private void Remember(string id, string? text, DiagramShapeKind? kind)
        {
            string? subgraph = _open.Count > 0 ? _open.Peek() : null;

            if (!_nodes.TryGetValue(id, out MermaidNodeModel? node))
            {
                _order.Add(id);
                _nodes[id] = new MermaidNodeModel(
                    id,
                    string.IsNullOrEmpty(text) ? id : text,
                    kind ?? DiagramShapeKind.Rectangle,
                    subgraph);

                return;
            }

            _nodes[id] = node with
            {
                Text = text is null ? node.Text : text.Length == 0 ? id : text,
                Kind = kind ?? node.Kind,
                SubgraphId = node.SubgraphId ?? subgraph,
            };
        }

        private static void SkipSpaces(string statement, ref int position)
        {
            while (position < statement.Length && char.IsWhiteSpace(statement[position]))
            {
                position++;
            }
        }

        private static string Shortened(string text) => text.Length <= 30 ? text : text[..27] + "...";
    }
}
