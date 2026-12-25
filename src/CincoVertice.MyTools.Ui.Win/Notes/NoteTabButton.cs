using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace CincoVertice.MyTools.Ui.Win.Notes;

/// <summary>
///     A note's tab: its title, and on its left the number Ctrl and it choose it (1 to 9, then 0), white on red. Sized
///     from its font, so it follows the monitor's scaling with the title.
/// </summary>
public sealed class NoteTabButton : ToolStripButton
{
    private static readonly Color BadgeColor = Color.FromArgb(200, 35, 35);

    private string? _number;

    public NoteTabButton(string title)
        : base(title)
    {
        DisplayStyle = ToolStripItemDisplayStyle.Text;
        TextAlign = ContentAlignment.MiddleRight;
    }

    /// <summary>The number the tab at this place shows, for Ctrl and it: 1 to 9, then 0; null past ten.</summary>
    public static string? NumberOf(int index) =>
        index is >= 0 and < 10 ? ((index + 1) % 10).ToString(CultureInfo.InvariantCulture) : null;

    /// <returns>The tab Ctrl and this key choose, from 0 (the 1 key) to 9 (the 0 key); null for another key.</returns>
    public static int? IndexOfKey(Keys key) => key switch
    {
        >= Keys.D1 and <= Keys.D9 => key - Keys.D1,
        >= Keys.NumPad1 and <= Keys.NumPad9 => key - Keys.NumPad1,
        Keys.D0 or Keys.NumPad0 => 9,
        _ => null,
    };

    /// <summary>A number's badge as a picture, for tabs that aren't buttons (a TabControl's image list).</summary>
    public static Bitmap BadgeOf(string number, Font tabFont)
    {
        int size = BadgeSizeOf(tabFont);
        var badge = new Bitmap(size, size);
        using Graphics graphics = Graphics.FromImage(badge);
        using Font font = BadgeFontOf(tabFont);
        using var brush = new SolidBrush(BadgeColor);
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.FillEllipse(brush, 0, 0, size - 1, size - 1);

        // Not TextRenderer: GDI has no transparency, and leaves dark edges on a picture that has it
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.DrawString(number, font, Brushes.White, new RectangleF(0, 0, size, size), format);

        return badge;
    }

    /// <summary>The number shown before the title; null for none, as past the tenth tab.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string? Number
    {
        get => _number;
        set
        {
            if (_number == value)
            {
                return;
            }

            bool resizes = (_number is null) != (value is null);
            _number = value;

            // With a badge or without, it's wider or narrower: laid out again, or the badge covered the title's start
            if (resizes && Owner is ToolStrip strip)
            {
                strip.PerformLayout();
            }

            Invalidate();
        }
    }

    // As wide as the title and the badge, with a gap between them
    public override Size GetPreferredSize(Size constrainingSize)
    {
        Size size = base.GetPreferredSize(constrainingSize);

        return _number is null ? size : new Size(size.Width + BadgeSize + Gap, size.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        if (_number is null)
        {
            return;
        }

        int size = BadgeSize;
        var badge = new Rectangle(Padding.Left + 3, (Height - size) / 2, size, size);
        using Font font = BadgeFontOf(Font);
        using var brush = new SolidBrush(BadgeColor);
        SmoothingMode smoothing = e.Graphics.SmoothingMode;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.FillEllipse(brush, badge);
        e.Graphics.SmoothingMode = smoothing;
        TextRenderer.DrawText(
            e.Graphics,
            _number,
            font,
            badge,
            Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private int BadgeSize => BadgeSizeOf(Font);

    private int Gap => Math.Max(2, BadgeSize / 4);

    // A circle about as high as a capital letter and a half: a digit fits in it at any scaling
    private static int BadgeSizeOf(Font font) => (int)Math.Round(font.GetHeight() * 1.05f);

    private static Font BadgeFontOf(Font font) =>
        new(font.FontFamily, font.Size * 0.8f, FontStyle.Bold, font.Unit);
}
