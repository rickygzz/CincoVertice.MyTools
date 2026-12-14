using CincoVertice.MyTools.Ui.Help.Models;

namespace CincoVertice.MyTools.Ui.Notes.Interfaces;

/// <summary>Writes a note's page as a PDF, laid out as the preview shows it.</summary>
public interface INotePdfWriter
{
    /// <param name="document">The note, with its pictures (<see cref="MarkdownDocumentModel.Images" />).</param>
    /// <param name="title">The PDF's title.</param>
    /// <param name="path">The file to write, replaced when it's there.</param>
    /// <exception cref="IOException">It couldn't be written; the message says why, for the user.</exception>
    void Write(MarkdownDocumentModel document, string title, string path);
}
