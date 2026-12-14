using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Presenters;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

public sealed class NotesExportTests
{
    private static readonly string Folder = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "mytools-notes-export"));

    private readonly FakeNotesView _view = new();
    private readonly FakeNoteFiles _files = new();
    private readonly FakeNotesSettingsStore _settings = new();
    private readonly FakeNotePdfWriter _pdf = new();

    private static string NoteAt(string name) => Path.Combine(Folder, name);

    private void Start() => new NotesPresenter(_view, _files, _settings, Folder, pdf: _pdf).Start();

    [Fact]
    public void ExportHtml_WritesThePage_WithItsPictureInside()
    {
        // Arrange
        _files.Put(NoteAt("Trip plan.md"), "# Weekend trip\n\n**Pack** the map: ![map](images/map.png)");
        _files.WriteBytes(Path.Combine(Folder, "images", "map.png"), [0x89, (byte)'P', (byte)'N', (byte)'G']);
        Start();
        string path = Path.Combine(Folder, "out", "Trip plan.html");
        _view.ExportPath = path;

        // Act
        _view.Export(NoteExportFormat.Html);

        // Assert
        Assert.Equal((Folder, "Trip plan", NoteExportFormat.Html), _view.ExportAsked);
        string html = _files.TextOf(path);
        Assert.Contains("<title>Weekend trip</title>", html, StringComparison.Ordinal);
        Assert.Contains("<strong>Pack</strong>", html, StringComparison.Ordinal);
        Assert.Contains("src=\"data:image/png;base64,iVBORw==\"", html, StringComparison.Ordinal);
        Assert.Equal(65001, _files.Files[path].Encoding.CodePage);
        Assert.Empty(_files.Files[path].Encoding.GetPreamble());
        Assert.Equal($"Exported to {path}", _view.Status);
    }

    [Fact]
    public void ExportPdf_GivesTheWriterThePage_AndItsTitle()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "No heading here");
        Start();
        _view.ExportPath = Path.Combine(Folder, "a.pdf");

        // Act
        _view.Export(NoteExportFormat.Pdf);

        // Assert
        (var document, string title, string path) = Assert.Single(_pdf.Written);
        Assert.Equal("No heading here", Assert.Single(document.Blocks).PlainText);
        Assert.Equal("a", title);
        Assert.Equal(Path.Combine(Folder, "a.pdf"), path);
    }

    [Fact]
    public void Export_Cancelled_WritesNothing()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "text");
        Start();
        int files = _files.Files.Count;

        // Act
        _view.Export(NoteExportFormat.Html);
        _view.Export(NoteExportFormat.Pdf);

        // Assert
        Assert.Equal(files, _files.Files.Count);
        Assert.Empty(_pdf.Written);
        Assert.Empty(_view.Errors);
    }

    [Fact]
    public void Export_AnEmptyNote_SaysSo_WithoutAsking()
    {
        // Arrange
        Start();
        _view.ExportPath = Path.Combine(Folder, "a.html");

        // Act
        _view.Export(NoteExportFormat.Html);

        // Assert
        Assert.Null(_view.ExportAsked);
        Assert.Contains("empty", Assert.Single(_view.Errors), StringComparison.Ordinal);
    }

    [Fact]
    public void Export_Failing_TellsWhy()
    {
        // Arrange
        _files.Put(NoteAt("a.md"), "text");
        Start();
        _view.ExportPath = Path.Combine(Folder, "a.pdf");
        _pdf.Failure = "Microsoft Print to PDF isn't installed.";

        // Act
        _view.Export(NoteExportFormat.Pdf);

        // Assert
        Assert.EndsWith("Microsoft Print to PDF isn't installed.", Assert.Single(_view.Errors), StringComparison.Ordinal);
    }
}
