using System.Text.RegularExpressions;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>Where a link in a note goes, to open it with Ctrl+click.</summary>
public static class NoteLinks
{
    private static readonly Regex _link = new(
        @"!?\[[^\]\n]*\]\((?<target>[^)\s]*)\)|(?<url>(?:https?://|www\.)[^\s<>()\[\]]+[^\s<>()\[\].,;:!?'""])",
        RegexOptions.None,
        TimeSpan.FromMilliseconds(100));

    /// <returns>
    ///     The target of the link that character is in, written as it is (an address, or a file, maybe relative to the
    ///     note); an address starting with www. gets https://. Null when it's in no link.
    /// </returns>
    public static string? TargetAt(string text, int index)
    {
        if (index < 0 || index >= text.Length)
        {
            return null;
        }

        int lineStart = index == 0 ? 0 : text.LastIndexOf('\n', index - 1) + 1;
        int lineEnd = text.IndexOf('\n', index);
        string line = text[lineStart..(lineEnd < 0 ? text.Length : lineEnd)];
        int column = index - lineStart;

        try
        {
            foreach (Match match in _link.Matches(line))
            {
                if (column < match.Index || column >= match.Index + match.Length)
                {
                    continue;
                }

                string target = match.Groups["url"].Success ? match.Groups["url"].Value : match.Groups["target"].Value;

                if (target.Length == 0)
                {
                    return null;
                }

                return target.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? "https://" + target : target;
            }
        }
        catch (RegexMatchTimeoutException)
        {
            // No link, then
        }

        return null;
    }

    /// <returns>Whether the target is an address on the web or an e-mail, rather than a file.</returns>
    public static bool IsAddress(string target) =>
        target.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || target.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
        || target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase);
}
