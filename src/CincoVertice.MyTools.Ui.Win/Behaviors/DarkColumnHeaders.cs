namespace CincoVertice.MyTools.Ui.Win.Behaviors;

/// <summary>
///     A list view's column headers drawn dark, for an owner-drawn list's DrawColumnHeader: Windows' dark header theme
///     leaves their text dark gray, hard to read on it. Light, Windows draws them.
/// </summary>
public static class DarkColumnHeaders
{
    private static readonly Color Back = Color.FromArgb(45, 45, 48);
    private static readonly Color Line = Color.FromArgb(70, 70, 74);

    private const TextFormatFlags Flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
        | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    public static void Draw(DrawListViewColumnHeaderEventArgs e, bool isDark, ListView list)
    {
        if (!isDark || e.Header is null)
        {
            e.DrawDefault = true;

            return;
        }

        using (var back = new SolidBrush(Back))
        {
            e.Graphics.FillRectangle(back, e.Bounds);
        }

        using (var line = new Pen(Line))
        {
            e.Graphics.DrawLine(line, e.Bounds.Right - 1, e.Bounds.Top + 4, e.Bounds.Right - 1, e.Bounds.Bottom - 4);
            e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        }

        int padding = list.LogicalToDeviceUnits(6);
        var text = Rectangle.FromLTRB(e.Bounds.Left + padding, e.Bounds.Top, e.Bounds.Right - padding, e.Bounds.Bottom);
        TextFormatFlags align = e.Header.TextAlign switch
        {
            HorizontalAlignment.Right => TextFormatFlags.Right,
            HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter,
            _ => TextFormatFlags.Left,
        };

        TextRenderer.DrawText(e.Graphics, e.Header.Text, list.Font, text, DarkColorTable.Text, Flags | align);
    }
}
