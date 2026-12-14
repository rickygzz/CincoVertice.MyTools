using System.ComponentModel;
using System.Drawing.Drawing2D;
using CincoVertice.MyTools.Ui.Keyboard.Models;
using CincoVertice.MyTools.Ui.Win.Behaviors;

namespace CincoVertice.MyTools.Ui.Win.Keyboard;

/// <summary>
///     Draws a keyboard as large as fits, each key with its texts where a printed key cap has them, and tells which
///     key was clicked. What's on the keys comes from the presenter (<see cref="KeyCapModel"/>).
/// </summary>
public sealed class KeyboardControl : Control
{
    private IReadOnlyList<KeyCapModel> _keys = [];
    private double _width = 1;
    private double _height = 1;
    private bool _isDark;

    public KeyboardControl()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
            | ControlStyles.UserPaint,
            true);
    }

    /// <summary>A key was clicked: its scan code.</summary>
    public event EventHandler<int>? KeyClicked;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDark
    {
        get => _isDark;
        set
        {
            _isDark = value;
            Invalidate();
        }
    }

    /// <summary>The keys shown, for the tests.</summary>
    internal IReadOnlyList<KeyCapModel> Keys => _keys;

    public void SetKeys(IReadOnlyList<KeyCapModel> keys, double width, double height)
    {
        _keys = keys;
        _width = Math.Max(1, width);
        _height = Math.Max(1, height);
        Invalidate();
    }

    /// <summary>A left click at a point, as the mouse makes it; for the tests.</summary>
    internal void ClickAt(Point point) => OnMouseClick(new MouseEventArgs(MouseButtons.Left, 1, point.X, point.Y, 0));

    /// <summary>The key under a point of the control; null between keys.</summary>
    public int? KeyAt(Point point) =>
        _keys.FirstOrDefault(key => BoundsOf(key).Contains(point))?.ScanCode;

    /// <summary>Where a key is drawn, in the control's pixels.</summary>
    internal RectangleF BoundsOf(KeyCapModel key)
    {
        (float scale, PointF origin) = Fit();
        float gap = scale * 0.06f;

        return new RectangleF(
            origin.X + ((float)key.X * scale) + gap,
            origin.Y + ((float)key.Y * scale) + gap,
            ((float)key.Width * scale) - (2 * gap),
            ((float)key.Height * scale) - (2 * gap));
    }

    // How many pixels a key width is, and where the keyboard starts, centered
    private (float Scale, PointF Origin) Fit()
    {
        int margin = Math.Max(4, ClientSize.Width / 100);
        float scale = (float)Math.Max(
            1,
            Math.Min((ClientSize.Width - (2 * margin)) / _width, (ClientSize.Height - (2 * margin)) / _height));

        return (scale, new PointF(
            (ClientSize.Width - (float)(_width * scale)) / 2,
            (ClientSize.Height - (float)(_height * scale)) / 2));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = KeyAt(e.Location) is null ? Cursors.Default : Cursors.Hand;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);

        if (e.Button == MouseButtons.Left && KeyAt(e.Location) is int scanCode)
        {
            KeyClicked?.Invoke(this, scanCode);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.Clear(_isDark ? DarkColorTable.Box : Color.FromArgb(250, 250, 250));
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        (float scale, _) = Fit();

        using var labelFont = new Font(Font.FontFamily, Math.Max(6, scale * 0.24f), GraphicsUnit.Pixel);
        using var cornerFont = new Font(Font.FontFamily, Math.Max(6, scale * 0.26f), GraphicsUnit.Pixel);
        using var noteFont = new Font(Font.FontFamily, Math.Max(6, scale * 0.16f), GraphicsUnit.Pixel);

        foreach (KeyCapModel key in _keys)
        {
            DrawKey(graphics, key, scale, labelFont, cornerFont, noteFont);
        }
    }

    private void DrawKey(
        Graphics graphics,
        KeyCapModel key,
        float scale,
        Font labelFont,
        Font cornerFont,
        Font noteFont)
    {
        RectangleF bounds = BoundsOf(key);
        KeyCapState state = key.State;

        using (GraphicsPath shape = Rounded(bounds, scale * 0.1f))
        {
            using var fill = new SolidBrush(FillOf(state));
            graphics.FillPath(fill, shape);

            bool isMarked = state.HasFlag(KeyCapState.Chosen) || state.HasFlag(KeyCapState.TypesWithAltGr);
            Color border = state.HasFlag(KeyCapState.Chosen) ? Accent
                : state.HasFlag(KeyCapState.TypesWithAltGr) ? Warning
                : _isDark ? Color.FromArgb(80, 80, 80) : Color.FromArgb(200, 200, 200);
            using var pen = new Pen(border, isMarked ? Math.Max(2, scale * 0.05f) : 1);
            graphics.DrawPath(pen, shape);
        }

        // Something with other modifiers: a dot at the top right
        if (state.HasFlag(KeyCapState.BoundOtherwise))
        {
            float size = Math.Max(4, scale * 0.1f);
            using var dot = new SolidBrush(Accent);
            graphics.FillEllipse(dot, bounds.Right - (size * 2), bounds.Top + size, size, size);
        }

        Rectangle inner = Rectangle.Round(RectangleF.Inflate(bounds, -scale * 0.08f, -scale * 0.05f));
        Color text = _isDark ? Color.FromArgb(222, 222, 222) : Color.FromArgb(32, 32, 32);
        Color dead = _isDark ? Color.FromArgb(255, 138, 128) : Color.FromArgb(196, 43, 28);
        int labelHeight = TextRenderer.MeasureText("Ag", labelFont).Height;

        foreach (KeyCapTextModel piece in key.Texts)
        {
            Color color = piece.IsDead ? dead : text;
            const TextFormatFlags Line = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

            switch (piece.Place)
            {
                case KeyCapPlace.Label:
                    TextRenderer.DrawText(
                        graphics, piece.Text, labelFont, inner, color, Line | TextFormatFlags.EndEllipsis);
                    break;

                case KeyCapPlace.Note:
                    var note = Rectangle.FromLTRB(inner.Left, inner.Top + labelHeight, inner.Right, inner.Bottom);
                    TextRenderer.DrawText(
                        graphics,
                        Wrapped(piece.Text, noteFont, note.Width),
                        noteFont,
                        note,
                        _isDark ? Color.FromArgb(170, 230, 180) : Color.FromArgb(16, 110, 40),
                        Line);
                    break;

                default:
                    TextRenderer.DrawText(graphics, piece.Text, cornerFont, inner, color, Line | AlignOf(piece.Place));
                    break;
            }
        }
    }

    /// <summary>
    ///     The lines of a text as wide as fits, broken at spaces and where a capital starts a word, as action names
    ///     have none: SnipAndEdit is Snip, And, Edit. A word wider than all of it goes on a line of its own.
    /// </summary>
    internal static string Wrapped(string text, Font font, int width)
    {
        List<string> lines = [];

        foreach (string paragraph in text.Split('\n'))
        {
            var line = new System.Text.StringBuilder();

            foreach (string word in Words(paragraph))
            {
                string longer = line.ToString() + word;

                if (line.Length > 0 && TextRenderer.MeasureText(longer.Trim(), font).Width > width)
                {
                    lines.Add(line.ToString().Trim());
                    line.Clear();
                }

                line.Append(word);
            }

            lines.Add(line.ToString().Trim());
        }

        return string.Join("\n", lines);
    }

    // The words of a text: from each space or capital after a small letter, each with its space before it
    private static IEnumerable<string> Words(string text)
    {
        int start = 0;

        for (int i = 1; i < text.Length; i++)
        {
            if (text[i] == ' ' || (char.IsUpper(text[i]) && char.IsLower(text[i - 1])))
            {
                yield return text[start..i];
                start = i;
            }
        }

        yield return text[start..];
    }

    private static TextFormatFlags AlignOf(KeyCapPlace place) => place switch
    {
        KeyCapPlace.Shift => TextFormatFlags.Left | TextFormatFlags.Top,
        KeyCapPlace.Alone => TextFormatFlags.Left | TextFormatFlags.Bottom,
        KeyCapPlace.ShiftAltGr => TextFormatFlags.Right | TextFormatFlags.Top,
        _ => TextFormatFlags.Right | TextFormatFlags.Bottom,
    };

    private Color Accent => _isDark ? Color.FromArgb(96, 170, 255) : Color.FromArgb(0, 120, 212);

    private Color Warning => _isDark ? Color.FromArgb(255, 183, 77) : Color.FromArgb(202, 80, 16);

    // Held blue, bound green, typing with AltGr orange, any other key plain
    private Color FillOf(KeyCapState state)
    {
        if (state.HasFlag(KeyCapState.Held))
        {
            return _isDark ? Color.FromArgb(30, 74, 114) : Color.FromArgb(204, 228, 247);
        }

        if (state.HasFlag(KeyCapState.Bound))
        {
            return _isDark ? Color.FromArgb(35, 74, 46) : Color.FromArgb(223, 243, 227);
        }

        if (state.HasFlag(KeyCapState.TypesWithAltGr))
        {
            return _isDark ? Color.FromArgb(78, 60, 28) : Color.FromArgb(255, 241, 214);
        }

        return _isDark ? Color.FromArgb(48, 48, 48) : Color.White;
    }

    private static GraphicsPath Rounded(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));

        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        return path;
    }
}
