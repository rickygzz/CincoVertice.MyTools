using CincoVertice.MyTools.Ui.Help.Interfaces;

namespace CincoVertice.MyTools.Ui.Win.Help.Services;

/// <summary>
///     The user guide's pages: the Markdown files in docs\user-guide next to the exe, as in the zip, and the images in
///     its folder.
/// </summary>
public sealed class HelpPageStore : IHelpPageStore
{
    /// <summary>Larger than any screenshot: a page shouldn't hold up the window reading more.</summary>
    public const int MaxImageBytes = 10 * 1024 * 1024;

    private static readonly HashSet<string> _imageExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".gif", ".bmp" };

    private readonly string _folder;

    public HelpPageStore(string folder)
    {
        _folder = folder;
    }

    public static string DefaultFolder { get; } = Path.Combine(AppContext.BaseDirectory, "docs", "user-guide");

    public IReadOnlyList<string> GetPageNames()
    {
        try
        {
            return Directory.Exists(_folder)
                ? [.. Directory.GetFiles(_folder, "*.md").Select(path => Path.GetFileName(path))]
                : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    public byte[]? ReadImage(string link)
    {
        // A file in the guide's folder, or one in it: never one on the web, a whole path, or one outside it (..)
        string file = link.Split('#', '?')[0].Replace('/', Path.DirectorySeparatorChar);

        if (file.Length == 0 || file.Contains(':') || Path.IsPathRooted(file)
            || !_imageExtensions.Contains(Path.GetExtension(file)))
        {
            return null;
        }

        try
        {
            string folder = Path.GetFullPath(_folder) + Path.DirectorySeparatorChar;
            string path = Path.GetFullPath(Path.Combine(folder, Uri.UnescapeDataString(file)));

            if (!path.StartsWith(folder, StringComparison.OrdinalIgnoreCase)
                || !File.Exists(path) || new FileInfo(path).Length > MaxImageBytes)
            {
                return null;
            }

            return File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException)
        {
            return null;
        }
    }

    public string? Read(string name)
    {
        // Only the guide's own pages: a link can't read a file elsewhere
        if (name.Length == 0 || Path.GetFileName(name) != name)
        {
            return null;
        }

        try
        {
            return File.ReadAllText(Path.Combine(_folder, name));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
