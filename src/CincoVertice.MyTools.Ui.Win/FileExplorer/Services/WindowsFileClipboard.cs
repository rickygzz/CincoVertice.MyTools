using System.Collections.Specialized;
using System.Runtime.InteropServices;
using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

/// <summary>
///     Files on the clipboard as Windows Explorer puts them: a file list and "Preferred DropEffect", which says
///     whether they were cut. So files cut here paste in Windows Explorer as moved, and the other way.
/// </summary>
public sealed class WindowsFileClipboard : IFileClipboard
{
    private const string DropEffectFormat = "Preferred DropEffect";

    // DROPEFFECT_COPY | DROPEFFECT_LINK, as Explorer writes for a copy; DROPEFFECT_MOVE for a cut
    private const int CopyEffect = 5;
    private const int MoveEffect = 2;

    public void PutFiles(IReadOnlyList<string> paths, bool isCut)
    {
        var files = new StringCollection();
        files.AddRange([.. paths]);

        var data = new DataObject();
        data.SetFileDropList(files);
        data.SetData(DropEffectFormat, new MemoryStream(BitConverter.GetBytes(isCut ? MoveEffect : CopyEffect)));

        Put(data);
    }

    public FileClipboardModel? ReadFiles()
    {
        try
        {
            if (Clipboard.GetDataObject() is not IDataObject data
                || data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths)
            {
                return null;
            }

            bool isCut = data.GetData(DropEffectFormat) is MemoryStream { Length: >= 4 } effect
                && (BitConverter.ToInt32(effect.ToArray(), 0) & MoveEffect) != 0;

            return new FileClipboardModel(paths, isCut);
        }
        catch (ExternalException)
        {
            // Another program has the clipboard open
            return null;
        }
    }

    public void PutText(string text) => Put(new DataObject(DataFormats.UnicodeText, text));

    public void Clear()
    {
        try
        {
            Clipboard.Clear();
        }
        catch (ExternalException)
        {
            // Another program has it: the files stay on it, as after a paste in Windows Explorer they sometimes do
        }
    }

    // Tried again a few times, since another program may hold the clipboard for a moment
    private static void Put(DataObject data)
    {
        try
        {
            Clipboard.SetDataObject(data, copy: true, retryTimes: 5, retryDelay: 50);
        }
        catch (ExternalException)
        {
            // Nothing to do: the copy simply didn't happen
        }
    }
}
