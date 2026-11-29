namespace CincoVertice.MyTools.Ui.Help.Models;

/// <summary>A Markdown page, as blocks.</summary>
/// <param name="Images">
///     The files of the images it shows, by their link as written, as read; an image missing here shows its
///     description. None until the page is shown.
/// </param>
public sealed record MarkdownDocumentModel(
    IReadOnlyList<MarkdownBlockModel> Blocks,
    IReadOnlyDictionary<string, byte[]>? Images = null)
{
    /// <summary>The text of its first heading; null when it has none.</summary>
    public string? Title => Blocks.FirstOrDefault(block => block.Kind == MarkdownBlockKind.Heading)?.PlainText;

    /// <summary>The files of the images in it, as written, each once: in its text and its tables' cells.</summary>
    public IReadOnlyList<string> ImageLinks =>
    [
        .. Blocks
            .SelectMany(block => block.Inlines.Concat(
                (block.Rows ?? []).SelectMany(row => row).SelectMany(cell => cell)))
            .Select(inline => inline.Image)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal),
    ];
}
