using System.Text;
using CincoVertice.MyTools.Ui.Diff.Models;
using CincoVertice.MyTools.Ui.Notes.Interfaces;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

/// <summary>Notes in memory: each write a minute after the one before, so changes are told apart.</summary>
internal sealed class FakeNoteFiles : INoteFiles
{
    private DateTime _clock = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    public Dictionary<string, (string Text, DateTime Written, Encoding Encoding)> Files { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Writes to these paths fail, as a file locked by another program.</summary>
    public HashSet<string> Locked { get; } = new(StringComparer.OrdinalIgnoreCase);

    public int Writes { get; private set; }

    /// <summary>A file as another program writes it.</summary>
    public void Put(string path, string text, Encoding? encoding = null) =>
        Files[path] = (text, Tick(), encoding ?? new UTF8Encoding(false));

    public string TextOf(string path) => Files[path].Text;

    public DiffFileModel Read(string path) =>
        Files.TryGetValue(path, out var file)
            ? new DiffFileModel(file.Text, file.Written, file.Encoding)
            : throw new FileNotFoundException("Not found", path);

    public DateTime Write(string path, string text, Encoding encoding)
    {
        if (Locked.Contains(path))
        {
            throw new IOException("The file is in use by another program.");
        }

        if (encoding.CodePage == Encoding.Latin1.CodePage && text.Any(c => c > 0xFF))
        {
            throw new EncoderFallbackException();
        }

        Writes++;
        Files[path] = (text, Tick(), encoding);

        return Files[path].Written;
    }

    public Dictionary<string, byte[]> Pictures { get; } = new(StringComparer.OrdinalIgnoreCase);

    public byte[] ReadBytes(string path) =>
        Pictures.TryGetValue(path, out byte[]? bytes) ? bytes : throw new FileNotFoundException("Not found", path);

    public void WriteBytes(string path, byte[] bytes)
    {
        if (Locked.Contains(path))
        {
            throw new IOException("The folder is read-only.");
        }

        Pictures[path] = bytes;
        Files[path] = (string.Empty, Tick(), Encoding.UTF8);
    }

    public DateTime? WrittenUtc(string path) => Files.TryGetValue(path, out var file) ? file.Written : null;

    public void Delete(string path) => Files.Remove(path);

    public void Move(string from, string to)
    {
        if (Files.ContainsKey(to) && !string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("The file exists.");
        }

        var file = Files[from];
        Files.Remove(from);
        Files[to] = file;
    }

    public IReadOnlyList<string> NotesIn(string folder) =>
        [.. Files.Where(file => string.Equals(Path.GetDirectoryName(file.Key), folder.TrimEnd(Path.DirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase)
                && file.Key.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(file => file.Value.Written)
            .Select(file => file.Key)];

    private DateTime Tick() => _clock = _clock.AddMinutes(1);
}
