namespace CincoVertice.MyTools.Ui.Win.Behaviors;

/// <summary>
///     Toolbars, status bars and menus in a window's colors: dark through <see cref="DarkToolStripRenderer" />, light as
///     Windows draws them. A drop-down menu takes neither its toolbar's renderer nor its colors (its items' text was
///     black on dark), so pass each one too: a button's <c>DropDown</c>, a context menu.
/// </summary>
public static class DarkToolStrips
{
    public static void Apply(bool isDark, params ReadOnlySpan<ToolStrip> strips)
    {
        Color back = isDark ? DarkColorTable.Background : SystemColors.Control;
        Color text = isDark ? DarkColorTable.Text : SystemColors.ControlText;

        foreach (ToolStrip strip in strips)
        {
            if (isDark)
            {
                strip.Renderer = new DarkToolStripRenderer();
            }
            else
            {
                strip.RenderMode = ToolStripRenderMode.ManagerRenderMode;
            }

            strip.BackColor = back;
            strip.ForeColor = text;
        }
    }
}
