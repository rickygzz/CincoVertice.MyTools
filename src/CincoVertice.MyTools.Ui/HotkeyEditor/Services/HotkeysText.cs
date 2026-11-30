using System.Text.RegularExpressions;
using CincoVertice.MyTools.Ui.HotkeyEditor.Models;

namespace CincoVertice.MyTools.Ui.HotkeyEditor.Services;

/// <summary>
///     Reads and changes the lines of hotkeys.cfg that bind actions, leaving every other line, comment and line ending
///     as it was. A line is "Action = Shortcut", with a value after a comma for a script and a comment after a #; one
///     commented out ("# Action = Shortcut", # and at most a space) is an action's line turned off. A comment with more
///     space after its #, as the file's own example "#   PrTemplate = Ctrl+Alt+1, app1", is only a comment.
/// </summary>
public static partial class HotkeysText
{
    /// <summary>The lines that bind one of the actions, on or off, in the file's order.</summary>
    public static IReadOnlyList<HotkeyLineModel> LinesOf(string text, IEnumerable<string> actionNames)
    {
        HashSet<string> names = new(actionNames, StringComparer.OrdinalIgnoreCase);
        string[] lines = Split(text).Lines;
        List<HotkeyLineModel> result = [];

        for (int i = 0; i < lines.Length; i++)
        {
            if (Parse(i, lines[i]) is { } line && names.Contains(line.Name))
            {
                result.Add(line);
            }
        }

        return result;
    }

    /// <summary>
    ///     Gives an action its shortcut: on its line that's on (with the same value), else on its first line that's
    ///     off, now on, else on a new line at the end. The line keeps its value and its comment.
    /// </summary>
    public static string Assign(string text, string actionName, string? argument, string shortcut)
    {
        (string[] lines, string newLine) = Split(text);
        List<HotkeyLineModel> mine = LinesFor(lines, actionName, argument);
        HotkeyLineModel? line = mine.FirstOrDefault(candidate => !candidate.IsCommented) ?? mine.FirstOrDefault();

        if (line is null)
        {
            string added = $"{actionName} = {shortcut}{(argument is null ? string.Empty : ", " + argument)}";

            return AddLine(lines, newLine, added);
        }

        lines[line.Index] = Written(line with { IsCommented = false, Shortcut = shortcut });

        return string.Join(newLine, lines);
    }

    /// <summary>Turns off an action's line that's on (with the same value), with a # before it.</summary>
    public static string Unassign(string text, string actionName, string? argument)
    {
        (string[] lines, string newLine) = Split(text);

        foreach (HotkeyLineModel line in LinesFor(lines, actionName, argument).Where(line => !line.IsCommented))
        {
            lines[line.Index] = line.Indent + "# " + lines[line.Index][line.Indent.Length..];
        }

        return string.Join(newLine, lines);
    }

    private static List<HotkeyLineModel> LinesFor(string[] lines, string actionName, string? argument)
    {
        List<HotkeyLineModel> found = [];

        for (int i = 0; i < lines.Length; i++)
        {
            if (Parse(i, lines[i]) is { } line
                && line.Name.Equals(actionName, StringComparison.OrdinalIgnoreCase)
                && line.Argument == argument)
            {
                found.Add(line);
            }
        }

        return found;
    }

    private static string Written(HotkeyLineModel line) =>
        $"{line.Indent}{(line.IsCommented ? "# " : string.Empty)}{line.Name} = {line.Shortcut}"
        + (line.Argument is null ? string.Empty : ", " + line.Argument)
        + line.Comment;

    // At the end, after the last line that has something, with the file's line break
    private static string AddLine(string[] lines, string newLine, string added)
    {
        List<string> all = [.. lines];
        int end = all.Count;

        while (end > 0 && all[end - 1].Trim().Length == 0)
        {
            end--;
        }

        all.Insert(end, added);

        // The file ended with a line break: so does it now
        if (end == all.Count - 1)
        {
            all.Add(string.Empty);
        }

        return string.Join(newLine, all);
    }

    // The lines without their breaks, and the break the file uses
    private static (string[] Lines, string NewLine) Split(string text)
    {
        string newLine = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";

        return (text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'), newLine);
    }

    private static HotkeyLineModel? Parse(int index, string text)
    {
        Match match = BindingLine().Match(text);

        if (!match.Success)
        {
            return null;
        }

        string value = match.Groups["value"].Value;
        int commentStart = CommentStart(value);
        string code = value[..commentStart].Trim();
        (string shortcut, string? argument) = SplitArgument(code);

        return new HotkeyLineModel(
            index,
            match.Groups["hash"].Success,
            match.Groups["indent"].Value,
            match.Groups["name"].Value,
            shortcut,
            argument,
            CommentOf(value, commentStart));
    }

    // The comment as written, with the spaces before its #
    private static string CommentOf(string value, int commentStart)
    {
        if (commentStart >= value.Length)
        {
            return string.Empty;
        }

        int spaces = commentStart;

        while (spaces > 0 && char.IsWhiteSpace(value[spaces - 1]))
        {
            spaces--;
        }

        return value[spaces..].TrimEnd();
    }

    /// <summary>
    ///     Where a comment starts in a value, as the hotkeys reader finds it: a # at its start or after a space,
    ///     unless it's the shortcut's own key ("Ctrl+# # note"). Its length when there's none.
    /// </summary>
    private static int CommentStart(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            string before = value[..i].TrimEnd();

            if (value[i] == '#' && (i == 0 || char.IsWhiteSpace(value[i - 1]))
                && (before.Length == 0 || before[^1] != '+'))
            {
                return i;
            }
        }

        return value.Length;
    }

    /// <summary>"Ctrl+Alt+1, app1" at the first comma that isn't the shortcut's own key, as the reader does.</summary>
    private static (string Shortcut, string? Argument) SplitArgument(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            string before = value[..i].TrimEnd();

            if (value[i] == ',' && before.Length > 0 && before[^1] != '+')
            {
                string argument = value[(i + 1)..].Trim();

                return (before, argument.Length > 0 ? argument : null);
            }
        }

        return (value, null);
    }

    // "Name = value", or "# Name = value" with at most a space after the #
    [GeneratedRegex(@"^(?<indent>[ \t]*)(?<hash>#[ \t]?)?(?<name>[A-Za-z_][A-Za-z0-9_]*)[ \t]*=(?<value>.*)$")]
    private static partial Regex BindingLine();
}
