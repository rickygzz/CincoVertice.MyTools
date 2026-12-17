namespace CincoVertice.MyTools.Ui.Win.Behaviors;

/// <summary>
///     Gives a control or a toolbar item a font made for it, and frees the one given before. WinForms ignores a font
///     equal to the one it has and keeps its own: the new one is then freed instead, since freeing the kept one would
///     leave it a freed font, which throws "Parameter is not valid" when measured.
/// </summary>
public static class FontSwap
{
    /// <param name="control">The control.</param>
    /// <param name="current">The font given to it before, which this frees; null for none.</param>
    /// <param name="font">The new font, which this owns from now.</param>
    /// <returns>The font given that it has now, to free when another replaces it.</returns>
    public static Font Of(Control control, Font? current, Font font) =>
        Swap(current, font, control.Font, given => control.Font = given);

    /// <inheritdoc cref="Of(Control, Font?, Font)" />
    public static Font Of(ToolStripItem item, Font? current, Font font) =>
        Swap(current, font, item.Font, given => item.Font = given);

    private static Font Swap(Font? current, Font font, Font shown, Action<Font> give)
    {
        if (current is not null && font.Equals(shown))
        {
            font.Dispose();

            return current;
        }

        give(font);
        current?.Dispose();

        return font;
    }
}
