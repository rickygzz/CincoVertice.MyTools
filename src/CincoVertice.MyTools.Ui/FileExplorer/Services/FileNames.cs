namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>What Windows allows in a file's name, and names for new folders.</summary>
public static class FileNames
{
    public const string NewFolder = "New folder";

    private static readonly char[] Forbidden = ['\\', '/', ':', '*', '?', '"', '<', '>', '|'];

    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <returns>Why a name can't be used, to show; null when it can.</returns>
    public static string? ProblemOf(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "A name can't be empty.";
        }

        if (name.IndexOfAny(Forbidden) >= 0 || name.Any(char.IsControl))
        {
            return @"A name can't have any of these: \ / : * ? "" < > |";
        }

        if (name.EndsWith('.') || name.EndsWith(' '))
        {
            return "A name can't end with a dot or a space.";
        }

        string stem = name.Split('.')[0].TrimEnd();

        return Reserved.Contains(stem) ? $"{stem} is a name Windows keeps for itself." : null;
    }

    /// <summary>"New folder", or "New folder (2)" and on when that's taken.</summary>
    public static string NewFolderName(IEnumerable<string> taken)
    {
        var names = new HashSet<string>(taken, StringComparer.OrdinalIgnoreCase);
        string name = NewFolder;

        for (int number = 2; names.Contains(name); number++)
        {
            name = $"{NewFolder} ({number})";
        }

        return name;
    }
}
