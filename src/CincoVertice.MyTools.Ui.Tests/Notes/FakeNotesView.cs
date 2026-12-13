using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Views;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

/// <summary>The notes window as lists: a tab's title, text, caret and styles, kept as the form would.</summary>
internal sealed class FakeNotesView : INotesView
{
    public event EventHandler<NoteEditModel>? TextEdited;

    public event EventHandler<int>? TabChosen;

    public event EventHandler<int>? TabCloseRequested;

    public event EventHandler? NewRequested;

    public event EventHandler? OpenRequested;

    public event EventHandler? RenameRequested;

    public event EventHandler? AutosaveDue;

    public event EventHandler? WindowActivated;

    public event EventHandler<NotesClosingModel>? WindowClosing;

    public List<string> Titles { get; } = [];

    public List<string> Texts { get; } = [];

    public List<int> Carets { get; } = [];

    public List<IReadOnlyList<NoteSpanModel>> Styles { get; } = [];

    public int Shown { get; private set; } = -1;

    public string Status { get; private set; } = string.Empty;

    public NotesWindowModel? WindowSize { get; private set; }

    public List<string> Errors { get; } = [];

    public string? OpenPath { get; set; }

    public string? NameTyped { get; set; }

    public bool CloseUnsaved { get; set; }

    public int CloseUnsavedAsked { get; private set; }

    public void Type(string text)
    {
        Texts[Shown] = text;
        Carets[Shown] = text.Length;
        TextEdited?.Invoke(this, new NoteEditModel(Shown, text, text.Length));
    }

    public void Choose(int tab)
    {
        Shown = tab;
        TabChosen?.Invoke(this, tab);
    }

    public void Close(int tab) => TabCloseRequested?.Invoke(this, tab);

    public void New() => NewRequested?.Invoke(this, EventArgs.Empty);

    public void Open() => OpenRequested?.Invoke(this, EventArgs.Empty);

    public void Rename() => RenameRequested?.Invoke(this, EventArgs.Empty);

    public void Tick() => AutosaveDue?.Invoke(this, EventArgs.Empty);

    public void Activate() => WindowActivated?.Invoke(this, EventArgs.Empty);

    public NotesClosingModel CloseWindow(bool isUserClosing = true)
    {
        var closing = new NotesClosingModel(new NotesWindowModel(800, 500, false), isUserClosing);
        WindowClosing?.Invoke(this, closing);

        return closing;
    }

    public void AddTab(string title, string text, int caret)
    {
        Titles.Add(title);
        Texts.Add(text);
        Carets.Add(caret);
        Styles.Add([]);
    }

    public void SelectTab(int index) => Shown = index;

    public void RemoveTab(int index)
    {
        Titles.RemoveAt(index);
        Texts.RemoveAt(index);
        Carets.RemoveAt(index);
        Styles.RemoveAt(index);
    }

    public void ShowTabTitle(int index, string title) => Titles[index] = title;

    public void SetText(int index, string text) => Texts[index] = text;

    public void ShowStyles(int index, IReadOnlyList<NoteSpanModel> spans) => Styles[index] = spans;

    public int CaretOf(int index) => Carets[index];

    public void ShowStatus(string status) => Status = status;

    public void ShowWindowSize(NotesWindowModel window) => WindowSize = window;

    public string? AskOpenPath(string folder) => OpenPath;

    public string? AskName(string name) => NameTyped;

    public void ShowError(string message) => Errors.Add(message);

    public bool AskCloseUnsaved(string message)
    {
        CloseUnsavedAsked++;

        return CloseUnsaved;
    }
}
