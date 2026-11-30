using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     Lays out a Mermaid flowchart in ranks, as Mermaid does: each node a rank after the nodes linking to it (links
///     that go back, closing a loop, don't count), the nodes of a rank ordered so links cross as little as they can,
///     and placed near the nodes they link to. A link over several ranks bends around the nodes between. Subgraphs
///     are containers around their nodes.
/// </summary>
public static class MermaidLayout
{
    private const int NodeGap = 40;
    private const int PlaceholderGap = 16;
    private const int RankGap = 56;
    private const int LabelRoom = 28;
    private const int SubgraphRoom = 40;
    private const int SubgraphPadding = 16;
    private const int TextPaddingX = 16;
    private const int TextPaddingY = 10;
    private const int Sweeps = 8;

    /// <param name="style">The nodes' and links' style; subgraphs get a lighter fill.</param>
    public static MermaidLayoutModel Layout(MermaidGraphModel graph, DiagramStyleModel style)
    {
        int count = graph.Nodes.Count;
        Dictionary<string, int> indexOf = graph.Nodes
            .Select((node, index) => (node.Id, index))
            .ToDictionary(pair => pair.Id, pair => pair.index, StringComparer.Ordinal);
        bool isAcross = graph.Direction is MermaidDirection.LeftRight or MermaidDirection.RightLeft;
        Size[] sizes = [.. graph.Nodes.Select(node => SizeOf(node, style.FontSize))];

        // Along the ranks and across them
        float[] across = [.. sizes.Select(size => (float)(isAcross ? size.Height : size.Width))];
        float[] along = [.. sizes.Select(size => (float)(isAcross ? size.Width : size.Height))];

        List<(int From, int To, int Edge)> links = [];

        for (int i = 0; i < graph.Edges.Count; i++)
        {
            MermaidEdgeModel edge = graph.Edges[i];

            if (indexOf[edge.From] != indexOf[edge.To])
            {
                links.Add((indexOf[edge.From], indexOf[edge.To], i));
            }
        }

        HashSet<int> reversed = BackLinks(count, links);
        List<(int From, int To, int Edge)> forward =
        [
            .. links.Select(link => reversed.Contains(link.Edge) ? (link.To, link.From, link.Edge) : link),
        ];
        int[] rank = Ranks(count, forward);
        var layers = new Layers(rank, across, forward);

        layers.Order(graph);
        float[] position = layers.Place();

        // Each rank's band: as deep as its deepest node, with room between for labels and subgraphs' titles
        int ranks = count == 0 ? 0 : rank.Max() + 1;
        float[] depth = new float[ranks];

        for (int i = 0; i < count; i++)
        {
            depth[rank[i]] = Math.Max(depth[rank[i]], along[i]);
        }

        float[] start = new float[ranks];
        float gap = RankGap + (graph.Subgraphs.Count > 0 ? SubgraphRoom : 0);

        for (int r = 1; r < ranks; r++)
        {
            bool hasLabel = forward.Any(link => graph.Edges[link.Edge].Label.Length > 0
                && rank[link.From] < r && rank[link.To] >= r);

            start[r] = start[r - 1] + depth[r - 1] + gap + (hasLabel ? LabelRoom : 0);
        }

        float total = ranks == 0 ? 0 : start[^1] + depth[^1];
        bool isReversed = graph.Direction is MermaidDirection.BottomUp or MermaidDirection.RightLeft;

        PointF At(float cross, float alongRanks)
        {
            float alongAt = isReversed ? total - alongRanks : alongRanks;

            return isAcross ? new PointF(alongAt, cross) : new PointF(cross, alongAt);
        }

        PointF CenterOf(float crossCenter, int r) => At(crossCenter, start[r] + (depth[r] / 2));

        var boxes = new Rectangle[count];

        for (int i = 0; i < count; i++)
        {
            PointF center = CenterOf(position[i], rank[i]);

            boxes[i] = new Rectangle(
                (int)Math.Round(center.X - (sizes[i].Width / 2f)),
                (int)Math.Round(center.Y - (sizes[i].Height / 2f)),
                sizes[i].Width,
                sizes[i].Height);
        }

        // Each link's corners: where its placeholders are, one in each rank it goes over, in the gaps before and
        // after that rank, so it turns between ranks and runs beside the nodes, never through one
        var bends = new Dictionary<int, List<Point>>();

        foreach ((int from, int to, int edge) in forward)
        {
            List<Point> points = [];

            foreach (int item in layers.PlaceholdersOf(edge))
            {
                int r = layers.RankOf(item);
                Point before = Point.Round(At(position[item], (start[r - 1] + depth[r - 1] + start[r]) / 2));
                Point after = Point.Round(At(position[item], (start[r] + depth[r] + start[r + 1]) / 2));

                if (points.Count == 0 || points[^1] != before)
                {
                    points.Add(before);
                }

                points.Add(after);
            }

            if (reversed.Contains(edge))
            {
                points.Reverse();
            }

            bends[edge] = points;
        }

        return Assemble(graph, style, indexOf, boxes, bends, reversed, isAcross, isReversed);
    }

    /// <summary>
    ///     How large a node is drawn: its text with some room, more for shapes whose text area is smaller.
    /// </summary>
    public static Size SizeOf(MermaidNodeModel node, int fontSize)
    {
        string[] lines = node.Text.Split('\n');
        float width = lines.Max(line => DiagramTextLayout.WidthOf(line, fontSize)) + (2 * TextPaddingX);
        float height = (lines.Length * DiagramTextLayout.LineHeightOf(fontSize)) + (2 * TextPaddingY);

        (width, height) = node.Kind switch
        {
            DiagramShapeKind.Diamond => (width * 1.6f, Math.Max(height * 1.6f, width * 0.6f)),
            DiagramShapeKind.Ellipse => (width * 1.3f, height * 1.3f),
            DiagramShapeKind.Hexagon or DiagramShapeKind.Parallelogram => (width + 30, height),
            DiagramShapeKind.Cylinder => (width, height + 20),
            DiagramShapeKind.Document => (width, height + 10),
            DiagramShapeKind.RoundedRectangle => (width + 10, height),
            _ => (width, height),
        };

        // Even, so a box's middle is on a whole pixel, as the next one's: a link between them is then straight
        return new Size(Even(Math.Max(width, 60)), Even(Math.Max(height, 36)));
    }

    /// <summary>The even number of pixels at least as large.</summary>
    public static int Even(float pixels)
    {
        int whole = (int)Math.Ceiling(pixels);

        return whole + (whole % 2);
    }

    // The links that close a loop, found walking the links from each node in turn: they're laid out turned around
    private static HashSet<int> BackLinks(int count, List<(int From, int To, int Edge)> links)
    {
        var state = new int[count];
        HashSet<int> back = [];

        void Visit(int node)
        {
            state[node] = 1;

            foreach ((int _, int to, int edge) in links.Where(link => link.From == node))
            {
                if (state[to] == 1)
                {
                    back.Add(edge);
                }
                else if (state[to] == 0)
                {
                    Visit(to);
                }
            }

            state[node] = 2;
        }

        for (int i = 0; i < count; i++)
        {
            if (state[i] == 0)
            {
                Visit(i);
            }
        }

        return back;
    }

    // Each node a rank after the nodes linking to it; a node that only links to others, just before the first of them
    private static int[] Ranks(int count, List<(int From, int To, int Edge)> forward)
    {
        var rank = new int[count];
        var incoming = new int[count];

        foreach ((int _, int to, int _) in forward)
        {
            incoming[to]++;
        }

        var left = (int[])incoming.Clone();
        var ready = new Queue<int>(Enumerable.Range(0, count).Where(i => incoming[i] == 0));

        while (ready.Count > 0)
        {
            int node = ready.Dequeue();

            foreach ((int _, int to, int _) in forward.Where(link => link.From == node))
            {
                rank[to] = Math.Max(rank[to], rank[node] + 1);

                if (--left[to] == 0)
                {
                    ready.Enqueue(to);
                }
            }
        }

        for (int i = 0; i < count; i++)
        {
            List<int> next = [.. forward.Where(link => link.From == i).Select(link => rank[link.To])];

            if (incoming[i] == 0 && next.Count > 0)
            {
                rank[i] = Math.Max(rank[i], next.Min() - 1);
            }
        }

        return rank;
    }

    private static MermaidLayoutModel Assemble(
        MermaidGraphModel graph,
        DiagramStyleModel style,
        Dictionary<string, int> indexOf,
        Rectangle[] boxes,
        Dictionary<int, List<Point>> bends,
        HashSet<int> reversed,
        bool isAcross,
        bool isReversed)
    {
        Dictionary<string, Rectangle> subgraphBoxes = SubgraphBoxes(graph, indexOf, boxes, style.FontSize);

        // The subgraphs first, outer ones before the ones in them, so each is behind what's in it
        List<MermaidSubgraphModel> subgraphs =
        [
            .. graph.Subgraphs
                .Where(subgraph => subgraphBoxes.ContainsKey(subgraph.Id))
                .OrderBy(subgraph => DepthOf(graph, subgraph)),
        ];
        int nextId = 1;
        List<DiagramShapeModel> shapes = [];
        DiagramStyleModel subgraphStyle = style with { Fill = Blend(style.Fill, style.Line, 0.08f) };

        foreach (MermaidSubgraphModel subgraph in subgraphs)
        {
            shapes.Add(new DiagramShapeModel(
                nextId++,
                DiagramShapeKind.Container,
                subgraphBoxes[subgraph.Id],
                subgraph.Title,
                subgraphStyle));
        }

        int firstNode = nextId;

        for (int i = 0; i < graph.Nodes.Count; i++)
        {
            shapes.Add(new DiagramShapeModel(nextId++, graph.Nodes[i].Kind, boxes[i], graph.Nodes[i].Text, style));
        }

        // Out of the side facing the next rank, into the side facing the one before
        (DiagramSide Out, DiagramSide In) sides = (isAcross, isReversed) switch
        {
            (false, false) => (DiagramSide.Bottom, DiagramSide.Top),
            (false, true) => (DiagramSide.Top, DiagramSide.Bottom),
            (true, false) => (DiagramSide.Right, DiagramSide.Left),
            _ => (DiagramSide.Left, DiagramSide.Right),
        };
        List<DiagramConnectorModel> connectors = [];

        for (int i = 0; i < graph.Edges.Count; i++)
        {
            MermaidEdgeModel edge = graph.Edges[i];

            if (!bends.TryGetValue(i, out List<Point>? corners))
            {
                // A node linked to itself: there's no room to draw it in a rank
                continue;
            }

            bool isBack = reversed.Contains(i);

            connectors.Add(new DiagramConnectorModel(
                nextId++,
                firstNode + indexOf[edge.From],
                firstNode + indexOf[edge.To],
                DiagramRouting.Elbow,
                edge.Heads,
                edge.Label,
                StyleOf(edge.Line, style),
                isBack ? null : sides.Out,
                isBack ? null : sides.In,
                corners.Count > 0 ? corners : null));
        }

        return Normalized(shapes, connectors);
    }

    private static DiagramStyleModel StyleOf(MermaidLineKind line, DiagramStyleModel style) => line switch
    {
        MermaidLineKind.Dotted => style with { Dashed = true },
        MermaidLineKind.Thick => style with { LineWidth = Math.Max(3, style.LineWidth * 2) },
        _ => style,
    };

    private static int DepthOf(MermaidGraphModel graph, MermaidSubgraphModel subgraph)
    {
        int depth = 0;

        for (string? parent = subgraph.ParentId; parent is not null; depth++)
        {
            parent = graph.Subgraphs.FirstOrDefault(other => other.Id == parent)?.ParentId;
        }

        return depth;
    }

    // Around the nodes in each subgraph and the subgraphs in it, with room for its title on top
    private static Dictionary<string, Rectangle> SubgraphBoxes(
        MermaidGraphModel graph,
        Dictionary<string, int> indexOf,
        Rectangle[] boxes,
        int fontSize)
    {
        Dictionary<string, Rectangle> result = new(StringComparer.Ordinal);
        int title = (int)Math.Ceiling(Math.Max(32, DiagramTextLayout.LineHeightOf(fontSize) + 12));

        foreach (MermaidSubgraphModel subgraph in graph.Subgraphs.OrderByDescending(s => DepthOf(graph, s)))
        {
            List<Rectangle> inside =
            [
                .. graph.Nodes.Where(node => node.SubgraphId == subgraph.Id).Select(node => boxes[indexOf[node.Id]]),
                .. graph.Subgraphs
                    .Where(child => child.ParentId == subgraph.Id && result.ContainsKey(child.Id))
                    .Select(child => result[child.Id]),
            ];

            if (inside.Count == 0)
            {
                continue;
            }

            Rectangle around = inside.Aggregate(Rectangle.Union);

            around.Inflate(SubgraphPadding, SubgraphPadding);

            // As wide as its title, too
            int titleWidth = (int)Math.Ceiling(DiagramTextLayout.WidthOf(subgraph.Title, fontSize))
                + (2 * SubgraphPadding);
            int grow = Math.Max(0, titleWidth - around.Width);

            result[subgraph.Id] = Rectangle.FromLTRB(
                around.Left - (grow / 2),
                around.Top - title,
                around.Right + (grow - (grow / 2)),
                around.Bottom);
        }

        return result;
    }

    // Moved so the top left of everything, bends included, is at (0, 0)
    private static MermaidLayoutModel Normalized(List<DiagramShapeModel> shapes, List<DiagramConnectorModel> connectors)
    {
        List<Rectangle> parts =
        [
            .. shapes.Select(shape => shape.Bounds),
            .. connectors
                .SelectMany(connector => connector.Bends ?? [])
                .Select(point => new Rectangle(point, Size.Empty)),
        ];

        if (parts.Count == 0)
        {
            return new MermaidLayoutModel(Size.Empty, [], []);
        }

        Rectangle all = parts.Aggregate(Rectangle.Union);
        var by = new Size(-all.Left, -all.Top);

        return new MermaidLayoutModel(
            all.Size,
            [
                .. shapes.Select(shape => shape with
                {
                    Bounds = shape.Bounds with { Location = shape.Bounds.Location + by },
                }),
            ],
            [
                .. connectors.Select(connector => connector with
                {
                    Bends = connector.Bends?.Select(point => point + by).ToList(),
                }),
            ]);
    }

    private static Color Blend(Color color, Color with, float amount) => Color.FromArgb(
        color.A,
        (int)Math.Round((color.R * (1 - amount)) + (with.R * amount)),
        (int)Math.Round((color.G * (1 - amount)) + (with.G * amount)),
        (int)Math.Round((color.B * (1 - amount)) + (with.B * amount)));

    /// <summary>
    ///     The nodes and the placeholders of long links, rank by rank, and where each is across its rank.
    /// </summary>
    private sealed class Layers
    {
        private readonly List<int> _rank = [];
        private readonly List<float> _size = [];
        private readonly List<int?> _node = [];
        private readonly List<List<int>> _up = [];
        private readonly List<List<int>> _down = [];
        private readonly Dictionary<int, List<int>> _placeholders = [];
        private List<List<int>> _layers = [];
        private string?[] _clusterOf = [];

        public Layers(int[] rank, float[] across, List<(int From, int To, int Edge)> forward)
        {
            for (int i = 0; i < rank.Length; i++)
            {
                Add(rank[i], across[i], i);
            }

            foreach ((int from, int to, int edge) in forward)
            {
                int previous = from;
                List<int> chain = [];

                for (int r = rank[from] + 1; r < rank[to]; r++)
                {
                    int placeholder = Add(r, 0, null);

                    chain.Add(placeholder);
                    Join(previous, placeholder);
                    previous = placeholder;
                }

                Join(previous, to);
                _placeholders[edge] = chain;
            }

            int ranks = rank.Length == 0 ? 0 : rank.Max() + 1;

            _layers =
            [
                .. Enumerable.Range(0, ranks)
                    .Select(r => Enumerable.Range(0, _rank.Count).Where(i => _rank[i] == r).ToList()),
            ];
        }

        public int RankOf(int item) => _rank[item];

        public IReadOnlyList<int> PlaceholdersOf(int edge) => _placeholders.GetValueOrDefault(edge) ?? [];

        /// <summary>
        ///     Orders each rank by where its items' neighbours are, down the ranks then up, again and again, keeping the
        ///     order with the fewest crossings; a subgraph's nodes stay side by side.
        /// </summary>
        public void Order(MermaidGraphModel graph)
        {
            string?[] clusterOf = [.. _node.Select(node => node is int n ? TopSubgraphOf(graph, graph.Nodes[n]) : null)];
            List<List<int>> best = Copy(_layers);
            int fewest = Crossings();

            for (int sweep = 0; sweep < Sweeps; sweep++)
            {
                bool isDown = sweep % 2 == 0;
                IEnumerable<int> order = isDown
                    ? Enumerable.Range(1, Math.Max(0, _layers.Count - 1))
                    : Enumerable.Range(0, Math.Max(0, _layers.Count - 1)).Reverse();

                foreach (int r in order)
                {
                    List<int> reference = _layers[isDown ? r - 1 : r + 1];
                    Dictionary<int, float> placeOf = reference.Select((item, index) => (item, index))
                        .ToDictionary(pair => pair.item, pair => (float)pair.index);
                    List<int> layer = _layers[r];
                    Dictionary<int, float> key = [];

                    for (int i = 0; i < layer.Count; i++)
                    {
                        List<float> neighbours =
                            [.. (isDown ? _up : _down)[layer[i]].Where(placeOf.ContainsKey).Select(n => placeOf[n])];

                        key[layer[i]] = neighbours.Count > 0 ? neighbours.Average() : i;
                    }

                    _layers[r] = Clustered([.. layer.OrderBy(item => key[item])], clusterOf);
                }

                int crossings = Crossings();

                if (crossings < fewest)
                {
                    fewest = crossings;
                    best = Copy(_layers);
                }
            }

            _layers = best;
            _clusterOf = clusterOf;

            // The subgraphs in the same order in every rank, where they are on average, so their boxes can be apart
            Dictionary<string, float> where = [];

            foreach (string cluster in clusterOf.OfType<string>().Distinct())
            {
                where[cluster] = _layers
                    .SelectMany(layer => layer.Select((item, index) => (item, index, layer.Count)))
                    .Where(found => clusterOf[found.item] == cluster)
                    .Average(found => (found.index + 0.5f) / found.Count);
            }

            _layers = [.. _layers.Select(layer => InClusterOrder(layer, clusterOf, where))];
        }

        // The subgraphs' places in the rank kept, each given to the subgraphs in their order
        private static List<int> InClusterOrder(List<int> layer, string?[] clusterOf, Dictionary<string, float> where)
        {
            Queue<string> order = new(layer.Select(item => clusterOf[item]).OfType<string>().Distinct()
                .OrderBy(cluster => where[cluster]));
            List<int> result = [];
            HashSet<string> placed = [];

            foreach (int item in layer)
            {
                if (clusterOf[item] is not string cluster)
                {
                    result.Add(item);
                }
                else if (placed.Add(cluster))
                {
                    string next = order.Dequeue();

                    result.AddRange(layer.Where(other => clusterOf[other] == next));
                }
            }

            return result;
        }

        /// <summary>
        ///     Moves each subgraph's items clear of the subgraph before it, where both are in the same ranks, and what's
        ///     after them along; their boxes then don't overlap.
        /// </summary>
        private void SeparateClusters(float[] position)
        {
            List<string> clusters = [.. _clusterOf.OfType<string>().Distinct()];

            (float Left, float Right, int Top, int Bottom) Extent(string cluster)
            {
                List<int> items = [.. Enumerable.Range(0, _rank.Count).Where(i => _clusterOf[i] == cluster)];

                return (
                    items.Min(i => position[i] - (_size[i] / 2)),
                    items.Max(i => position[i] + (_size[i] / 2)),
                    items.Min(i => _rank[i]),
                    items.Max(i => _rank[i]));
            }

            for (int pass = 0; pass < clusters.Count; pass++)
            {
                bool moved = false;
                List<string> ordered = [.. clusters.OrderBy(cluster => Extent(cluster).Left)];

                for (int i = 1; i < ordered.Count; i++)
                {
                    var before = Extent(ordered[i - 1]);
                    var after = Extent(ordered[i]);
                    float room = before.Right + (2 * SubgraphPadding) + NodeGap - after.Left;

                    if (room > 0.5f && before.Top <= after.Bottom && after.Top <= before.Bottom)
                    {
                        for (int item = 0; item < _rank.Count; item++)
                        {
                            if (_clusterOf[item] == ordered[i])
                            {
                                position[item] += room;
                            }
                        }

                        moved = true;
                    }
                }

                foreach (List<int> layer in _layers)
                {
                    for (int i = 1; i < layer.Count; i++)
                    {
                        float least = position[layer[i - 1]] + (_size[layer[i - 1]] / 2)
                            + GapBetween(layer[i - 1], layer[i]) + (_size[layer[i]] / 2);

                        position[layer[i]] = Math.Max(position[layer[i]], least);
                    }
                }

                if (!moved)
                {
                    return;
                }
            }
        }

        /// <summary>
        ///     Where each item's middle is across its rank: in order, apart, each rank moved toward the items it's
        ///     linked to, down the ranks then up, a few times.
        /// </summary>
        public float[] Place()
        {
            var position = new float[_rank.Count];

            foreach (List<int> layer in _layers)
            {
                float x = 0;

                for (int i = 0; i < layer.Count; i++)
                {
                    position[layer[i]] = x + (_size[layer[i]] / 2);
                    x += _size[layer[i]] + (i + 1 < layer.Count ? GapBetween(layer[i], layer[i + 1]) : 0);
                }
            }

            for (int pass = 0; pass < 6; pass++)
            {
                bool isDown = pass % 2 == 0;
                IEnumerable<List<int>> order = isDown ? _layers : Enumerable.Reverse(_layers);

                foreach (List<int> layer in order)
                {
                    PlaceLayer(layer, position, isDown);
                }
            }

            SeparateClusters(position);

            if (position.Length > 0)
            {
                float left = Enumerable.Range(0, position.Length).Min(i => position[i] - (_size[i] / 2));

                for (int i = 0; i < position.Length; i++)
                {
                    position[i] -= left;
                }
            }

            return position;
        }

        // Each where its neighbours are on average, then pushed apart left to right, then the rank moved back as a
        // whole by how far it's off on average
        private void PlaceLayer(List<int> layer, float[] position, bool isDown)
        {
            if (layer.Count == 0)
            {
                return;
            }

            float[] wanted = [.. layer.Select(item =>
            {
                List<int> neighbours = (isDown ? _up : _down)[item];

                return neighbours.Count > 0 ? neighbours.Average(n => position[n]) : position[item];
            })];
            float[] placed = (float[])wanted.Clone();

            for (int i = 1; i < layer.Count; i++)
            {
                float least = placed[i - 1] + (_size[layer[i - 1]] / 2) + GapBetween(layer[i - 1], layer[i])
                    + (_size[layer[i]] / 2);

                placed[i] = Math.Max(placed[i], least);
            }

            float shift = Enumerable.Range(0, layer.Count).Average(i => wanted[i] - placed[i]);

            for (int i = 0; i < layer.Count; i++)
            {
                position[layer[i]] = placed[i] + shift;
            }
        }

        // Two nodes far apart; a long link's bend nearer, so it doesn't hug a node; two bends nearer still
        // and more when one is in a subgraph the other isn't, so it stays out of the subgraph's box
        private float GapBetween(int first, int second)
        {
            float gap = (_node[first], _node[second]) switch
            {
                (null, null) => PlaceholderGap,
                (null, _) or (_, null) => (PlaceholderGap + NodeGap) / 2f,
                _ => NodeGap,
            };
            bool isOtherBox = _clusterOf.Length > 0 && _clusterOf[first] != _clusterOf[second];

            return isOtherBox ? gap + (2 * SubgraphPadding) : gap;
        }

        private int Add(int rank, float size, int? node)
        {
            _rank.Add(rank);
            _size.Add(size);
            _node.Add(node);
            _up.Add([]);
            _down.Add([]);

            return _rank.Count - 1;
        }

        private void Join(int from, int to)
        {
            _down[from].Add(to);
            _up[to].Add(from);
        }

        // How many pairs of links between neighbouring ranks cross
        private int Crossings()
        {
            int crossings = 0;

            for (int r = 0; r + 1 < _layers.Count; r++)
            {
                Dictionary<int, int> upper = _layers[r].Select((item, index) => (item, index))
                    .ToDictionary(pair => pair.item, pair => pair.index);
                Dictionary<int, int> lower = _layers[r + 1].Select((item, index) => (item, index))
                    .ToDictionary(pair => pair.item, pair => pair.index);
                List<(int Top, int Bottom)> links =
                [
                    .. _layers[r].SelectMany(item => _down[item].Where(lower.ContainsKey)
                        .Select(down => (upper[item], lower[down]))),
                ];

                for (int i = 0; i < links.Count; i++)
                {
                    for (int j = i + 1; j < links.Count; j++)
                    {
                        if ((links[i].Top - links[j].Top) * (links[i].Bottom - links[j].Bottom) < 0)
                        {
                            crossings++;
                        }
                    }
                }
            }

            return crossings;
        }

        // A subgraph's items together, where its first one is
        private static List<int> Clustered(List<int> layer, string?[] clusterOf)
        {
            List<int> result = [];

            foreach (int item in layer)
            {
                if (result.Contains(item))
                {
                    continue;
                }

                if (clusterOf[item] is string cluster)
                {
                    result.AddRange(layer.Where(other => clusterOf[other] == cluster));
                }
                else
                {
                    result.Add(item);
                }
            }

            return result;
        }

        private static string? TopSubgraphOf(MermaidGraphModel graph, MermaidNodeModel node)
        {
            string? top = node.SubgraphId;

            while (top is not null && graph.Subgraphs.FirstOrDefault(s => s.Id == top)?.ParentId is string parent)
            {
                top = parent;
            }

            return top;
        }

        private static List<List<int>> Copy(List<List<int>> layers) => [.. layers.Select(layer => layer.ToList())];
    }
}
