using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

/// <summary>Files on the clipboard, as Windows Explorer puts them there, so either can paste the other's.</summary>
public interface IFileClipboard
{
    void PutFiles(IReadOnlyList<string> paths, bool isCut);

    /// <returns>The files on the clipboard; null when it holds none.</returns>
    FileClipboardModel? ReadFiles();

    void PutText(string text);

    void Clear();
}
