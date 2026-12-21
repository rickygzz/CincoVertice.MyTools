namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>How the preview shows a file.</summary>
public enum FilePreviewKind
{
    /// <summary>Its name, size and date only: a folder, several files, or a file it can't show.</summary>
    Summary,
    Text,
    Image,
    Markdown,
}
