using System.Text;
using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.Diff.Models;
using CincoVertice.MyTools.Ui.Diff.Services;
using CincoVertice.MyTools.Ui.Notes.Interfaces;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>
///     Notes on disk, read and written as Compare files does, so a file keeps its encoding; written whole through
///     AtomicFile.
/// </summary>
public sealed class DiskNoteFiles : INoteFiles
{
    public const string Extension = ".md";

    private readonly DiskDiffFileReader _reader = new();
    private readonly DiskDiffFileWriter _writer = new();

    public DiffFileModel Read(string path) => _reader.Read(path);

    public DateTime Write(string path, string text, Encoding encoding)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

        return _writer.Write(path, text, encoding);
    }

    public byte[] ReadBytes(string path) => File.ReadAllBytes(path);

    public void WriteBytes(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        AtomicFile.Write(path, temporary => File.WriteAllBytes(temporary, bytes), overwrite: false);
    }

    public DateTime? WrittenUtc(string path) => _reader.WrittenUtc(path);

    public void Delete(string path) => File.Delete(path);

    public void Move(string from, string to) => File.Move(from, to, overwrite: false);

    public IReadOnlyList<string> NotesIn(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return [];
        }

        return [.. new DirectoryInfo(folder).GetFiles("*" + Extension)
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .Select(file => file.FullName)];
    }
}
