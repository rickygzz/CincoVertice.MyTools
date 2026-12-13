using System.Text.RegularExpressions;
using CincoVertice.Common.Utils.Highlighting;

namespace CincoVertice.MyTools.Ui.Help.Services.Highlighting;

/// <summary>
///     Colors a language's code with one pattern whose named groups say what each piece is: comment, text (strings),
///     number, key (a JSON name, a shell's variable), function (a command), keyword (an option), and word, a name that's
///     a keyword when listed, a function when called, else plain. It never throws: code being typed is often broken.
/// </summary>
public abstract class RegexCodeHighlighter : ICodeHighlighter
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(200);

    private readonly Regex _pattern;
    private readonly HashSet<string> _keywords;
    private readonly bool _callsAreFunctions;

    /// <param name="pattern">The pieces, in the order they win where two could start at one place.</param>
    /// <param name="keywords">The words that are keywords.</param>
    /// <param name="ignoreCase">Keywords in any case, as PowerShell's.</param>
    /// <param name="callsAreFunctions">A word followed by "(" is a function.</param>
    protected RegexCodeHighlighter(
        string pattern,
        IEnumerable<string> keywords,
        bool ignoreCase = false,
        bool callsAreFunctions = true)
    {
        _pattern = new Regex(pattern, RegexOptions.Multiline | RegexOptions.ExplicitCapture, Timeout);
        _keywords = new HashSet<string>(keywords, ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        _callsAreFunctions = callsAreFunctions;
    }

    public IReadOnlyList<CodeSpan> Find(string text)
    {
        var spans = new List<CodeSpan>();

        try
        {
            for (Match match = _pattern.Match(text); match.Success; match = match.NextMatch())
            {
                if (match.Length > 0 && KindOf(match, text) is CodeSpanKind kind)
                {
                    spans.Add(new CodeSpan(match.Index, match.Length, kind));
                }
            }
        }
        catch (RegexMatchTimeoutException)
        {
            // What was found so far: the rest shows plain
        }

        return spans;
    }

    private CodeSpanKind? KindOf(Match match, string text)
    {
        if (match.Groups["comment"].Success)
        {
            return CodeSpanKind.Comment;
        }

        if (match.Groups["text"].Success)
        {
            return CodeSpanKind.Text;
        }

        if (match.Groups["number"].Success)
        {
            return CodeSpanKind.Number;
        }

        if (match.Groups["key"].Success)
        {
            return CodeSpanKind.Key;
        }

        if (match.Groups["keyword"].Success)
        {
            return CodeSpanKind.Keyword;
        }

        if (match.Groups["function"].Success)
        {
            // A command that's a keyword, as a shell's "if", is a keyword
            return _keywords.Contains(match.Value) ? CodeSpanKind.Keyword : CodeSpanKind.Function;
        }

        if (_keywords.Contains(match.Value))
        {
            return CodeSpanKind.Keyword;
        }

        return _callsAreFunctions && IsCalled(text, match.Index + match.Length) ? CodeSpanKind.Function : null;
    }

    // Whether "(" follows, spaces apart
    private static bool IsCalled(string text, int after)
    {
        while (after < text.Length && text[after] is ' ' or '\t')
        {
            after++;
        }

        return after < text.Length && text[after] == '(';
    }
}
