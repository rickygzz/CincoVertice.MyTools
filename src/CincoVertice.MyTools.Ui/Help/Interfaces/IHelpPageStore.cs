namespace CincoVertice.MyTools.Ui.Help.Interfaces;

/// <summary>The pages of the user guide, Markdown files, and the images they show.</summary>
public interface IHelpPageStore
{
    /// <returns>The pages' file names, e.g. "02-hotkeys.md"; none when the guide isn't there.</returns>
    IReadOnlyList<string> GetPageNames();

    /// <returns>The page's Markdown; null when there's no such page, or it can't be read.</returns>
    string? Read(string name);

    /// <param name="link">The image's file as a page writes it, e.g. "images/calculator.png".</param>
    /// <returns>
    ///     The image file, PNG, JPEG, GIF or BMP, from the guide's own folder; null when it's elsewhere, on the web, too
    ///     large, or can't be read.
    /// </returns>
    byte[]? ReadImage(string link);
}
