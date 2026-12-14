using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Notes.Interfaces;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

/// <summary>Keeps what it was asked to write; fails with <see cref="Failure" /> when it's set.</summary>
internal sealed class FakeNotePdfWriter : INotePdfWriter
{
    public List<(MarkdownDocumentModel Document, string Title, string Path)> Written { get; } = [];

    public string? Failure { get; set; }

    public void Write(MarkdownDocumentModel document, string title, string path)
    {
        if (Failure is not null)
        {
            throw new IOException(Failure);
        }

        Written.Add((document, title, path));
    }
}
