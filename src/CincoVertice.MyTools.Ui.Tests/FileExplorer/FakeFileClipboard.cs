using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

internal sealed class FakeFileClipboard : IFileClipboard
{
    public FileClipboardModel? Files { get; set; }

    public string? Text { get; private set; }

    public void PutFiles(IReadOnlyList<string> paths, bool isCut)
    {
        Files = new FileClipboardModel([.. paths], isCut);
        Text = null;
    }

    public FileClipboardModel? ReadFiles() => Files;

    public void PutText(string text)
    {
        Text = text;
        Files = null;
    }

    public void Clear()
    {
        Files = null;
        Text = null;
    }
}
