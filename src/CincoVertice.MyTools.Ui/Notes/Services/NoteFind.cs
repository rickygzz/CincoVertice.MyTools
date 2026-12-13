using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>Finds a text in a note, as typed: no patterns, so any character can be looked for.</summary>
public static class NoteFind
{
    /// <returns>Where the text is, in order and never overlapping; none for an empty query.</returns>
    public static IReadOnlyList<NoteRangeModel> Matches(string text, NoteFindModel find)
    {
        if (find.Query.Length == 0)
        {
            return [];
        }

        StringComparison comparison = find.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        List<NoteRangeModel> matches = [];

        for (int at = text.IndexOf(find.Query, comparison); at >= 0; at = text.IndexOf(find.Query, at + find.Query.Length, comparison))
        {
            matches.Add(new NoteRangeModel(at, find.Query.Length));
        }

        return matches;
    }

    /// <returns>
    ///     The match after the caret (forward), or before it, round to the other end past the last; -1 when none.
    /// </returns>
    public static int Step(IReadOnlyList<NoteRangeModel> matches, int caret, int direction)
    {
        if (matches.Count == 0)
        {
            return -1;
        }

        if (direction > 0)
        {
            int next = FindIndex(matches, match => match.Start > caret);

            return next < 0 ? 0 : next;
        }

        int previous = FindLastIndex(matches, match => match.Start < caret);

        return previous < 0 ? matches.Count - 1 : previous;
    }

    /// <returns>The first match at the caret or after it, round to the first; -1 when none.</returns>
    public static int AtOrAfter(IReadOnlyList<NoteRangeModel> matches, int caret)
    {
        if (matches.Count == 0)
        {
            return -1;
        }

        int index = FindIndex(matches, match => match.Start >= caret);

        return index < 0 ? 0 : index;
    }

    private static int FindIndex(IReadOnlyList<NoteRangeModel> matches, Func<NoteRangeModel, bool> predicate)
    {
        for (int i = 0; i < matches.Count; i++)
        {
            if (predicate(matches[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindLastIndex(IReadOnlyList<NoteRangeModel> matches, Func<NoteRangeModel, bool> predicate)
    {
        for (int i = matches.Count - 1; i >= 0; i--)
        {
            if (predicate(matches[i]))
            {
                return i;
            }
        }

        return -1;
    }
}
