namespace CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

/// <summary>Opens files with their programs, as a double-click in Windows Explorer does.</summary>
public interface IFileLauncher
{
    /// <summary>Whether Visual Studio Code is installed, read again at each call.</summary>
    bool HasCode { get; }

    /// <exception cref="InvalidOperationException">It can't be opened: the message says why.</exception>
    void Open(string path);

    /// <summary>Shows a folder in Windows Explorer, with a file selected in it when one is given.</summary>
    void ShowInExplorer(string folder, string? selected = null);

    /// <summary>Opens files and folders in Visual Studio Code, in one window.</summary>
    /// <exception cref="InvalidOperationException">It isn't installed or can't start: the message says why.</exception>
    void OpenInCode(IReadOnlyList<string> paths);

    /// <summary>Whether WinMerge is installed, read again at each call.</summary>
    bool HasWinMerge { get; }

    /// <summary>
    ///     Compares two or three files or folders in WinMerge, left to right; one alone opens WinMerge asking for the
    ///     other.
    /// </summary>
    /// <exception cref="InvalidOperationException">It isn't installed or can't start: the message says why.</exception>
    void CompareInWinMerge(IReadOnlyList<string> paths);
}
