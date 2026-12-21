namespace CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

/// <summary>Opens files with their programs, as a double-click in Windows Explorer does.</summary>
public interface IFileLauncher
{
    /// <exception cref="InvalidOperationException">It can't be opened: the message says why.</exception>
    void Open(string path);

    /// <summary>Shows a folder in Windows Explorer, with a file selected in it when one is given.</summary>
    void ShowInExplorer(string folder, string? selected = null);
}
