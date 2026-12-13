using System.Drawing;
using System.Windows.Forms;
using CincoVertice.MyTools.Ui.Notes.Interfaces;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Presenters;
using CincoVertice.MyTools.Ui.Notes.Services;
using CincoVertice.MyTools.Ui.Win.Notes;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Notes;

/// <summary>The notes window on a folder of its own, shown for a moment out of sight.</summary>
public sealed class NotesFormTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"notes-{Guid.NewGuid():N}");
    private readonly MemorySettings _settings = new();

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private NotesForm Open()
    {
        var form = new NotesForm
        {
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-5000, 100),
        };
        new NotesPresenter(form, new DiskNoteFiles(), _settings, _folder).Start();
        form.Show();
        Application.DoEvents();

        return form;
    }

    private static void Type(NoteTextControl editor, string text)
    {
        editor.Select(editor.TextLength, 0);
        editor.SelectedText = text;
    }

    private static Font FontAt(NoteTextControl editor, int index)
    {
        editor.Select(index, 1);

        return editor.SelectionFont!;
    }

    [Fact]
    public void Typing_AutosavesTheNote_InTheFolder()
    {
        // Arrange
        using NotesForm form = Open();

        // Act
        Type(form.EditorOf(0), "first line\nsecond");
        form.Autosave();

        // Assert
        Assert.Equal("first line\r\nsecond", File.ReadAllText(Path.Combine(_folder, "Note 1.md")));
        Assert.Contains("Saved", form.Status, StringComparison.Ordinal);
    }

    [Fact]
    public void AHeading_IsLargerAndBold_AndPlainAgainOnceItIsNoHeading()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);

        // Act
        Type(editor, "# Title\nplain");

        // Assert
        Font heading = FontAt(editor, 3);
        Assert.True(heading.Bold);
        Assert.True(heading.Size > editor.Font.Size * 1.5f, $"{heading.Size} against {editor.Font.Size}");
        Assert.Equal(editor.Font.Size, FontAt(editor, 9).Size);

        // Act: the # taken away
        editor.Select(0, 2);
        editor.SelectedText = string.Empty;

        // Assert
        Font plain = FontAt(editor, 1);
        Assert.False(plain.Bold);
        Assert.Equal(editor.Font.Size, plain.Size);
    }

    [Fact]
    public void Styles_AreNoStepOfUndo()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "**bold**");
        Type(editor, " more");

        // Act
        editor.UndoEdit();

        // Assert
        Assert.Equal("**bold**", editor.Text);

        // Act
        editor.UndoEdit();

        // Assert
        Assert.Equal(string.Empty, editor.Text);
    }

    [Fact]
    public void CtrlB_PutsStarsAroundTheSelection_KeepingItSelected()
    {
        // Arrange
        using NotesForm form = Open();
        NoteTextControl editor = form.EditorOf(0);
        Type(editor, "make this bold");
        editor.Select(10, 4);

        // Act
        editor.WrapSelection("**");

        // Assert
        Assert.Equal("make this **bold**", editor.Text);
        Assert.Equal("bold", editor.SelectedText);
        Assert.True(FontAt(editor, 12).Bold);
    }

    [Fact]
    public void CtrlN_AddsATab_AndClosingTheWindow_KeepsTheSession()
    {
        // Arrange
        using NotesForm form = Open();
        Type(form.EditorOf(0), "one");

        // Act
        Assert.True(form.PressKey(Keys.Control | Keys.N));
        Type(form.EditorOf(1), "two");
        form.Close();

        // Assert
        Assert.Equal(["Note 1", "Note 2"], form.TabTitles);
        NotesSettingsModel saved = Assert.IsType<NotesSettingsModel>(_settings.Saved);
        Assert.Equal(2, saved.Tabs.Count);
        Assert.Equal(1, saved.Shown);
        Assert.Equal("two", File.ReadAllText(Path.Combine(_folder, "Note 2.md")));
    }

    [Fact]
    public void TheNextWindow_OpensTheSameNotes()
    {
        // Arrange
        using (NotesForm first = Open())
        {
            Type(first.EditorOf(0), "# kept");
            first.Close();
        }

        // Act
        using NotesForm form = Open();

        // Assert
        Assert.Equal(["Note 1"], form.TabTitles);
        Assert.Equal("# kept", form.EditorOf(0).Text);
        Assert.True(FontAt(form.EditorOf(0), 3).Bold);
    }

    private sealed class MemorySettings : INotesSettingsStore
    {
        public NotesSettingsModel? Saved { get; private set; }

        public NotesSettingsModel? Load() => Saved;

        public void Save(NotesSettingsModel settings) => Saved = settings;
    }
}
