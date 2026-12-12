using System.Drawing.Drawing2D;
using System.Drawing.Text;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;

namespace CincoVertice.MyTools.Ui.Win.Diagramming.Services;

/// <summary>
///     Draws a diagram editor's canvas: the grid, the diagram, and on top of it what only the editor shows, like the
///     selection and the alignment guides.
/// </summary>
public static class DiagramRenderer
{
    // In canvas pixels, so they stay the same size at any zoom
    private const float HandleSize = 8;
    private const float OverlayLineWidth = 1;
    private const float AnchorRadius = 5;

    // An add arrow: how far its tip and its back are from its middle, and half its back's width
    private const float AddArrowLength = 7;
    private const float AddArrowHalfWidth = 7;
    private const float AnchorHighlightRadius = 7;

    private static readonly Color _gridColor = Color.FromArgb(235, 235, 235);
    private static readonly Color _selectionColor = Color.FromArgb(0, 120, 215);
    private static readonly Color _guideColor = Color.FromArgb(230, 0, 140);

    public static void Draw(Graphics graphics, DiagramSceneModel scene, Size canvasSize)
    {
        DiagramViewportModel viewport = scene.Viewport;

        graphics.Clear(Color.White);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        DrawGrid(graphics, viewport, canvasSize);

        graphics.TranslateTransform(viewport.Pan.X, viewport.Pan.Y);
        graphics.ScaleTransform(viewport.Zoom, viewport.Zoom);
        DrawDiagram(graphics, scene.Diagram, scene.SelectedConnectorIds, viewport.Zoom, isCanvas: true);
        DrawOverlay(graphics, scene);
    }

    /// <summary>
    ///     The diagram alone, without the grid or what only the editor shows: for the canvas, and for a PNG file.
    /// </summary>
    /// <param name="graphics">Drawn in diagram pixels; its transform places and scales them.</param>
    /// <param name="diagram">What to draw.</param>
    /// <param name="selectedConnectorIds">The connectors drawn as selected; none for a file.</param>
    /// <param name="zoom">Canvas pixels per diagram pixel, which keeps a selected connector's halo as large.</param>
    /// <param name="isCanvas">On the canvas, Mermaid objects show their box, which a file leaves out.</param>
    public static void DrawDiagram(
        Graphics graphics,
        DiagramModel diagram,
        IReadOnlySet<int> selectedConnectorIds,
        float zoom,
        bool isCanvas = false)
    {
        diagram = DiagramTable.Drawn(DiagramMermaid.Drawn(diagram.Visible(), withFrames: isCanvas));

        foreach (DiagramShapeModel shape in diagram.Shapes)
        {
            DrawShape(graphics, shape);
        }

        foreach (DiagramConnectorModel connector in diagram.Connectors)
        {
            DrawConnector(graphics, connector, diagram, selectedConnectorIds.Contains(connector.Id), zoom);
        }
    }

    /// <summary>A path for GDI+ from a figure, the same one the SVG file writes.</summary>
    public static GraphicsPath ToPath(DiagramFigureModel figure)
    {
        var path = new GraphicsPath();
        PointF current = PointF.Empty;

        foreach (DiagramPathSegmentModel segment in figure.Segments)
        {
            switch (segment.Operation)
            {
                case DiagramPathOperation.Move:
                    path.StartFigure();
                    current = segment.Points[0];
                    break;
                case DiagramPathOperation.Line:
                    path.AddLine(current, segment.Points[0]);
                    current = segment.Points[0];
                    break;
                case DiagramPathOperation.Curve:
                    path.AddBezier(current, segment.Points[0], segment.Points[1], segment.Points[2]);
                    current = segment.Points[2];
                    break;
                default:
                    path.CloseFigure();
                    break;
            }
        }

        return path;
    }

    private static void DrawGrid(Graphics graphics, DiagramViewportModel viewport, Size canvasSize)
    {
        const int spacing = DiagramSnapper.GridSize * 5;

        float step = spacing * viewport.Zoom;
        float startX = viewport.Pan.X % step;
        float startY = viewport.Pan.Y % step;
        using var pen = new Pen(_gridColor);
        SmoothingMode smoothing = graphics.SmoothingMode;

        graphics.SmoothingMode = SmoothingMode.None;

        for (float x = startX; x < canvasSize.Width; x += step)
        {
            graphics.DrawLine(pen, x, 0, x, canvasSize.Height);
        }

        for (float y = startY; y < canvasSize.Height; y += step)
        {
            graphics.DrawLine(pen, 0, y, canvasSize.Width, y);
        }

        graphics.SmoothingMode = smoothing;
    }

    private static Pen CreateLinePen(DiagramStyleModel style)
    {
        var pen = new Pen(style.Line, style.LineWidth) { LineJoin = LineJoin.Round };

        if (style.Dashed)
        {
            // In line widths, like the SVG file's 4 and 3 times the width
            pen.DashPattern = [4, 3];
        }

        return pen;
    }

    /// <summary>An image upright in the shape's upright box, then mirrored and turned onto its bounds.</summary>
    private static void DrawImage(Graphics graphics, DiagramShapeModel shape, string markup)
    {
        if (!DiagramTurn.IsTurned(shape))
        {
            SvgImageRenderer.Draw(graphics, markup, shape.Bounds);

            return;
        }

        GraphicsState state = graphics.Save();

        try
        {
            float[] m = DiagramTurn.MatrixOf(shape);
            using var turn = new Matrix(m[0], m[1], m[2], m[3], m[4], m[5]);

            graphics.MultiplyTransform(turn);
            SvgImageRenderer.Draw(graphics, markup, DiagramTurn.UprightBounds(shape));
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    private static void DrawShape(Graphics graphics, DiagramShapeModel shape)
    {
        if (shape is { Kind: DiagramShapeKind.Image, Image: string markup })
        {
            DrawImage(graphics, shape, DiagramSvgImage.Filling(markup));
        }

        using Pen pen = CreateLinePen(shape.Style);

        foreach (DiagramFigureModel figure in DiagramFigures.Of(shape))
        {
            using GraphicsPath path = ToPath(figure);

            Color fill = DiagramFigures.FillOf(figure, shape.Style);

            if (!fill.IsEmpty)
            {
                using var brush = new SolidBrush(fill);

                graphics.FillPath(brush, path);
            }

            if (figure.Stroked && shape.Style.LineWidth > 0)
            {
                graphics.DrawPath(pen, path);
            }
        }

        if (shape.Text.Length > 0)
        {
            DrawText(graphics, DiagramTextLayout.OfShape(shape), shape.Style);
        }
    }

    private static void DrawConnector(
        Graphics graphics,
        DiagramConnectorModel connector,
        DiagramModel diagram,
        bool isSelected,
        float zoom)
    {
        if (DiagramRouter.PathOf(connector, diagram) is not { } route)
        {
            return;
        }

        using GraphicsPath line = ToPath(route.Line);

        if (isSelected)
        {
            using var halo = new Pen(Color.FromArgb(90, _selectionColor), connector.Style.LineWidth + 6 / zoom);

            graphics.DrawPath(halo, line);
        }

        if (connector.Style.LineWidth > 0)
        {
            using Pen pen = CreateLinePen(connector.Style);

            graphics.DrawPath(pen, line);
        }

        using var brush = new SolidBrush(connector.Style.Line);

        foreach (IReadOnlyList<PointF>? head in new[] { route.StartHead, route.EndHead })
        {
            if (head is not null)
            {
                graphics.FillPolygon(brush, [.. head]);
            }
        }

        if (connector.Label.Length > 0)
        {
            DiagramTextBlockModel block = DiagramTextLayout.OfLabel(connector, route.LabelCenter);

            // So the line doesn't run through the words
            RectangleF back = block.Bounds;

            back.Inflate(2, 0);
            graphics.FillRectangle(Brushes.White, back);
            DrawText(graphics, block, connector.Style);
        }
    }

    /// <summary>The letters of a text as a path, placed as they're drawn; the caller disposes it.</summary>
    public static GraphicsPath TextPath(DiagramTextBlockModel block, Font font)
    {
        using StringFormat format = CreateTextFormat(block.Alignment);

        // Winding: a letter can be made of overlapping pieces, and the default fill leaves a hole where they overlap
        var path = new GraphicsPath(FillMode.Winding);

        if (block.Runs is not null)
        {
            for (int i = 0; i < block.Lines.Count; i++)
            {
                foreach ((DiagramTextRunModel run, float x) in DiagramTextRuns.Placed(block, i, font))
                {
                    path.AddString(
                        run.Text,
                        font.FontFamily,
                        (int)DiagramTextRuns.StyleOf(run.Format),
                        font.Size,
                        new PointF(x, block.Top + block.LineHeight * i),
                        DiagramTextRuns.Format);
                }
            }

            return path;
        }

        for (int i = 0; i < block.Lines.Count; i++)
        {
            path.AddString(
                block.Lines[i],
                font.FontFamily,
                (int)font.Style,
                font.Size,
                new PointF(block.X, block.Top + block.LineHeight * i),
                format);
        }

        return path;
    }

    private static StringFormat CreateTextFormat(DiagramTextAlignment alignment) =>
        new(StringFormat.GenericTypographic)
        {
            Alignment = alignment switch
            {
                DiagramTextAlignment.Left => StringAlignment.Near,
                DiagramTextAlignment.Right => StringAlignment.Far,
                _ => StringAlignment.Center,
            },
            FormatFlags = StringFormatFlags.NoClip | StringFormatFlags.MeasureTrailingSpaces,
        };

    private static void DrawText(Graphics graphics, DiagramTextBlockModel block, DiagramStyleModel style)
    {
        using Font font = DiagramFonts.Create(style.FontFamily, style.FontSize);
        using var brush = new SolidBrush(style.TextColor);

        if (style.TextOutlineWidth > 0)
        {
            DrawOutlinedLines(graphics, block, style, font, brush);

            return;
        }

        if (block.Runs is not null)
        {
            DrawRuns(graphics, block, font, brush);

            return;
        }

        using StringFormat format = CreateTextFormat(block.Alignment);

        for (int i = 0; i < block.Lines.Count; i++)
        {
            graphics.DrawString(block.Lines[i], font, brush, block.X, block.Top + block.LineHeight * i, format);
        }
    }

    /// <summary>A text with parts in bold or italic: each piece in its own font, after the one before it.</summary>
    private static void DrawRuns(Graphics graphics, DiagramTextBlockModel block, Font font, Brush brush)
    {
        Dictionary<DiagramTextFormat, Font> fonts = [];

        try
        {
            for (int i = 0; i < block.Lines.Count; i++)
            {
                foreach ((DiagramTextRunModel run, float x) in DiagramTextRuns.Placed(block, i, font))
                {
                    if (!fonts.TryGetValue(run.Format, out Font? runFont))
                    {
                        runFont = DiagramTextRuns.FontOf(font, run.Format);
                        fonts[run.Format] = runFont;
                    }

                    graphics.DrawString(
                        run.Text,
                        runFont,
                        brush,
                        x,
                        block.Top + block.LineHeight * i,
                        DiagramTextRuns.Format);
                }
            }
        }
        finally
        {
            foreach (Font runFont in fonts.Values)
            {
                runFont.Dispose();
            }
        }
    }

    /// <summary>The letters as a path, filled from the same path so they line up with their edge.</summary>
    private static void DrawOutlinedLines(
        Graphics graphics,
        DiagramTextBlockModel block,
        DiagramStyleModel style,
        Font font,
        Brush brush)
    {
        using GraphicsPath path = TextPath(block, font);

        // Twice as wide, since the letters cover the inner half of the line
        using var pen = new Pen(style.TextOutlineColor, style.TextOutlineWidth * 2) { LineJoin = LineJoin.Round };

        graphics.DrawPath(pen, path);
        graphics.FillPath(brush, path);
    }

    private static void DrawOverlay(Graphics graphics, DiagramSceneModel scene)
    {
        float zoom = scene.Viewport.Zoom;
        float lineWidth = OverlayLineWidth / zoom;
        using var selection = new Pen(_selectionColor, lineWidth);
        using var guide = new Pen(_guideColor, lineWidth);

        foreach (DiagramGuideModel line in scene.Guides)
        {
            graphics.DrawLine(guide, line.From, line.To);
        }

        foreach (DiagramShapeModel shape in scene.Diagram.Shapes)
        {
            if (scene.SelectedShapeIds.Contains(shape.Id))
            {
                graphics.DrawRectangle(selection, shape.Bounds);
            }

            if (shape.Id == scene.ConnectTargetId)
            {
                using var target = new Pen(_selectionColor, 3 / zoom);

                graphics.DrawRectangle(target, shape.Bounds);
            }
        }

        if (scene.SelectionBand is Rectangle band)
        {
            using var fill = new SolidBrush(Color.FromArgb(40, _selectionColor));

            graphics.FillRectangle(fill, band);
            graphics.DrawRectangle(selection, band);
        }

        if (scene.DraftConnector is var (from, to))
        {
            using var draft = new Pen(_selectionColor, 2 / zoom) { DashStyle = DashStyle.Dash };

            graphics.DrawLine(draft, from, to);
        }

        if (scene.HandleBounds is Rectangle box)
        {
            DrawHandles(graphics, box, zoom, selection);
        }

        if (scene.Anchors is { } anchors)
        {
            DrawAnchors(graphics, anchors, zoom, selection);
        }

        DrawConnectorEnds(graphics, scene.ConnectorEnds ?? [], zoom);

        if (scene.AddArrows is { } arrows)
        {
            DrawAddArrows(graphics, arrows, zoom);
        }
    }

    // Triangles pointing away from the shape, faint until the mouse is on one
    private static void DrawAddArrows(Graphics graphics, DiagramAddArrowsModel arrows, float zoom)
    {
        using var faint = new SolidBrush(Color.FromArgb(110, _selectionColor));
        using var strong = new SolidBrush(_selectionColor);
        using var outline = new Pen(Color.White, OverlayLineWidth / zoom);
        float length = AddArrowLength / zoom;
        float halfWidth = AddArrowHalfWidth / zoom;

        foreach ((DiagramSide side, PointF center) in arrows.Centers)
        {
            (int x, int y) = DiagramRouter.DirectionOf(side);
            PointF[] triangle =
            [
                new(center.X + x * length, center.Y + y * length),
                new(center.X - x * length - y * halfWidth, center.Y - y * length - x * halfWidth),
                new(center.X - x * length + y * halfWidth, center.Y - y * length + x * halfWidth),
            ];

            graphics.FillPolygon(side == arrows.Highlighted ? strong : faint, triangle);
            graphics.DrawPolygon(outline, triangle);
        }
    }

    private static void DrawConnectorEnds(Graphics graphics, IReadOnlyList<PointF> ends, float zoom)
    {
        float radius = AnchorRadius / zoom;
        using var fill = new SolidBrush(_selectionColor);
        using var outline = new Pen(Color.White, OverlayLineWidth / zoom);

        foreach (PointF end in ends)
        {
            var circle = new RectangleF(end.X - radius, end.Y - radius, radius * 2, radius * 2);

            graphics.FillEllipse(fill, circle);
            graphics.DrawEllipse(outline, circle);
        }
    }

    private static void DrawAnchors(Graphics graphics, DiagramAnchorsModel anchors, float zoom, Pen pen)
    {
        using var highlight = new SolidBrush(_selectionColor);

        foreach (PointF center in anchors.Points)
        {
            bool isHighlighted = center == anchors.Highlighted;
            float radius = (isHighlighted ? AnchorHighlightRadius : AnchorRadius) / zoom;
            var circle = new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);

            graphics.FillEllipse(isHighlighted ? highlight : Brushes.White, circle);
            graphics.DrawEllipse(pen, circle);
        }
    }

    private static void DrawHandles(Graphics graphics, Rectangle box, float zoom, Pen pen)
    {
        float size = HandleSize / zoom;

        graphics.DrawRectangle(pen, box);

        foreach (DiagramHandle handle in Enum.GetValues<DiagramHandle>())
        {
            Point center = DiagramHitTester.HandleCenter(box, handle);
            var square = new RectangleF(center.X - size / 2, center.Y - size / 2, size, size);

            graphics.FillRectangle(Brushes.White, square);
            graphics.DrawRectangle(pen, square.X, square.Y, square.Width, square.Height);
        }
    }
}
