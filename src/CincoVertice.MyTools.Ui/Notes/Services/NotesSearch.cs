using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>Finds a text in many notes, as a list of the lines it's on.</summary>
public static class NotesSearch
{
    /// <summary>Matches listed at most: past them, the list says there are more.</summary>
    public const int MaxHits = 500;

    /// <summary>Characters of a line shown; a longer one is cut around its match.</summary>
    public const int MaxLineText = 160;

    /// <param name="notes">Each note's file, title and text (lines ending with \n), in the order to list them.</param>
    public static IReadOnlyList<NoteSearchHitModel> Find(
        IEnumerable<(string Path, string Title, string Text)> notes,
        NoteFindModel find)
    {
        List<NoteSearchHitModel> hits = [];

        foreach ((string path, string title, string text) in notes)
        {
            int line = 1;
            int lineStart = 0;

            foreach (NoteRangeModel match in NoteFind.Matches(text, find))
            {
                // Lines counted from the previous match on, so a note is read once
                for (int at = text.IndexOf('\n', lineStart); at >= 0 && at < match.Start; at = text.IndexOf('\n', lineStart))
                {
                    line++;
                    lineStart = at + 1;
                }

                int lineEnd = text.IndexOf('\n', match.Start);
                string lineText = text[lineStart..(lineEnd < 0 ? text.Length : lineEnd)];

                hits.Add(new NoteSearchHitModel(path, title, line, match.Start, match.Length,
                    Shortened(lineText, match.Start - lineStart)));

                if (hits.Count > MaxHits)
                {
                    return hits;
                }
            }
        }

        return hits;
    }

    private static string Shortened(string line, int matchAt)
    {
        string trimmed = line.Trim();

        if (trimmed.Length <= MaxLineText)
        {
            return trimmed;
        }

        int start = Math.Clamp(matchAt - (MaxLineText / 3), 0, line.Length - MaxLineText);

        return (start > 0 ? "..." : string.Empty) + line.Substring(start, MaxLineText).Trim() + "...";
    }
}
