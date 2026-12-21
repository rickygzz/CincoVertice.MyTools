using CincoVertice.MyTools.Ui.Help.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>
///     What the preview shows: a summary line always; the text and its language (a code block's name, null for plain)
///     for a text, the bytes for a picture, the page for Markdown.
/// </summary>
public sealed record FilePreviewModel(
    FilePreviewKind Kind,
    string Summary,
    string? Text = null,
    string? Language = null,
    byte[]? Image = null,
    MarkdownDocumentModel? Document = null);
