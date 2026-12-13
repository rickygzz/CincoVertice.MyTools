using System.Text;
using CincoVertice.MyTools.Ui.Diff.Models;

namespace CincoVertice.MyTools.Ui.Notes.Interfaces;

/// <summary>The files the notes are kept in.</summary>
public interface INoteFiles
{
    /// <exception cref="IOException">When it can't be read.</exception>
    /// <exception cref="UnauthorizedAccessException">When the user may not read it.</exception>
    DiffFileModel Read(string path);

    /// <summary>Writes the whole file at once, its folder made first, so a note is never left half written.</summary>
    /// <returns>When the file was written, to tell a later change from this one.</returns>
    /// <exception cref="IOException">When it can't be written.</exception>
    /// <exception cref="UnauthorizedAccessException">When the user may not write it.</exception>
    DateTime Write(string path, string text, Encoding encoding);

    /// <summary>A file's bytes, as a picture the preview shows.</summary>
    /// <exception cref="IOException">When it can't be read.</exception>
    /// <exception cref="UnauthorizedAccessException">When the user may not read it.</exception>
    byte[] ReadBytes(string path);

    /// <summary>Writes a new file of these bytes, its folder made first: a picture pasted.</summary>
    /// <exception cref="IOException">When it can't be written.</exception>
    /// <exception cref="UnauthorizedAccessException">When the user may not write it.</exception>
    void WriteBytes(string path, byte[] bytes);

    /// <returns>When the file was last written, or null when it isn't there.</returns>
    DateTime? WrittenUtc(string path);

    /// <exception cref="IOException">When it can't be deleted.</exception>
    void Delete(string path);

    /// <exception cref="IOException">When it can't be moved, or the new name is taken.</exception>
    void Move(string from, string to);

    /// <returns>The notes (.md files) in the folder, the one written last first; none when it isn't there.</returns>
    IReadOnlyList<string> NotesIn(string folder);
}
