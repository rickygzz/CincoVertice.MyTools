using System.Text;
using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     How the preview shows a file, by its extension; a file of another extension shows as text when its start reads
///     as text, else as its summary.
/// </summary>
public static class FilePreviews
{
    /// <summary>How much of a text is shown: a log of many megabytes shows its start.</summary>
    public const int MaxTextBytes = 256 * 1024;

    /// <summary>Larger pictures show their summary only.</summary>
    public const int MaxImageBytes = 32 * 1024 * 1024;

    private static readonly HashSet<string> Images = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".ico", ".tif", ".tiff",
    };

    private static readonly HashSet<string> Markdown = new(StringComparer.OrdinalIgnoreCase) { ".md", ".markdown" };

    // A code block's name for each, as CodeBlockHighlighters knows them
    private static readonly Dictionary<string, string> Languages = new(StringComparer.OrdinalIgnoreCase)
    {
        [".json"] = "json",
        [".jsonc"] = "json",
        [".cs"] = "cs",
        [".csx"] = "cs",
        [".ts"] = "ts",
        [".tsx"] = "ts",
        [".js"] = "js",
        [".jsx"] = "js",
        [".mjs"] = "js",
        [".cjs"] = "js",
        [".sh"] = "bash",
        [".bash"] = "bash",
        [".zsh"] = "bash",
        [".ps1"] = "powershell",
        [".psm1"] = "powershell",
        [".psd1"] = "powershell",
    };

    // Files that are text whatever their start holds; others are read to know
    private static readonly HashSet<string> Texts = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".log", ".csv", ".tsv", ".xml", ".config", ".csproj", ".props", ".targets", ".sln", ".slnx", ".yml",
        ".yaml", ".ini", ".cfg", ".mts", ".css", ".html", ".htm", ".py", ".sql", ".bat", ".cmd", ".gitignore",
        ".gitattributes", ".editorconfig", ".toml", ".svg", ".resx", ".xaml", ".java", ".c", ".h", ".cpp", ".hpp",
        ".go", ".rs", ".rb", ".php", ".vb", ".fs", ".kt", ".swift", ".lua", ".r", ".env",
    };

    /// <returns>How the file shows; null when its start must be read to know (<see cref="IsText" />).</returns>
    public static FilePreviewKind? KindOf(string path)
    {
        string extension = Path.GetExtension(path);

        if (Images.Contains(extension))
        {
            return FilePreviewKind.Image;
        }

        if (Markdown.Contains(extension))
        {
            return FilePreviewKind.Markdown;
        }

        return Texts.Contains(extension) || Languages.ContainsKey(extension) ? FilePreviewKind.Text : null;
    }

    /// <returns>The code block's name of its language, for its colors; null for plain text.</returns>
    public static string? LanguageOf(string path) => Languages.GetValueOrDefault(Path.GetExtension(path));

    /// <summary>
    ///     Whether the start of a file is text: a byte order mark, or no zero byte and few control characters. UTF-16
    ///     without a mark has zeros, so it shows as its summary.
    /// </summary>
    public static bool IsText(ReadOnlySpan<byte> start)
    {
        if (start.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF])
            || start.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xFE])
            || start.StartsWith((ReadOnlySpan<byte>)[0xFE, 0xFF]))
        {
            return true;
        }

        int controls = 0;

        foreach (byte value in start)
        {
            if (value == 0)
            {
                return false;
            }

            // Tab, line breaks, form feed and escape are found in text
            if (value < 0x20 && value is not (0x09 or 0x0A or 0x0D or 0x0C or 0x1B))
            {
                controls++;
            }
        }

        return controls * 100 <= start.Length;
    }

    /// <summary>
    ///     The text of a file's start, by its byte order mark, else as UTF-8; a character cut at the end is left out.
    /// </summary>
    public static string Decode(byte[] start)
    {
        using var reader =
            new StreamReader(new MemoryStream(start), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        string text = reader.ReadToEnd();

        return text.EndsWith('�') ? text[..^1] : text;
    }
}
