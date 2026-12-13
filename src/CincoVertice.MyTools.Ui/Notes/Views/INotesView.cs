using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Views;

/// <summary>
///     The notes window: a tab per note, each with its own text and undo. Tabs are told by their place, from the
///     left. Texts' lines end with \n, as the box keeps them.
/// </summary>
public interface INotesView
{
    /// <summary>Raised at every change the user makes to a note's text.</summary>
    event EventHandler<NoteEditModel>? TextEdited;

    /// <summary>Raised when the user shows another tab; the view has already shown it.</summary>
    event EventHandler<int>? TabChosen;

    event EventHandler<int>? TabCloseRequested;

    event EventHandler? NewRequested;

    event EventHandler? OpenRequested;

    event EventHandler? RenameRequested;

    /// <summary>Raised every second, to write what changed.</summary>
    event EventHandler? AutosaveDue;

    /// <summary>Raised when the window comes to the front, to read again what changed outside.</summary>
    event EventHandler? WindowActivated;

    /// <summary>Raised however the window closes, the app exiting or Windows shutting down too, with its size.</summary>
    event EventHandler<NotesClosingModel>? WindowClosing;

    /// <summary>Adds a tab at the end with this text, shown, its caret there.</summary>
    void AddTab(string title, string text, int caret);

    void SelectTab(int index);

    void RemoveTab(int index);

    void ShowTabTitle(int index, string title);

    /// <summary>Puts the text of a tab's file back, read again: its undo starts there.</summary>
    void SetText(int index, string text);

    void ShowStyles(int index, IReadOnlyList<NoteSpanModel> spans);

    int CaretOf(int index);

    /// <summary>Where the note shown is kept, and whether it's saved.</summary>
    void ShowStatus(string status);

    void ShowWindowSize(NotesWindowModel window);

    /// <returns>A file chosen to open; null when cancelled.</returns>
    string? AskOpenPath(string folder);

    /// <returns>The new name typed; null when cancelled.</returns>
    string? AskName(string name);

    void ShowError(string message);

    /// <returns>True to close even so, losing what couldn't be saved.</returns>
    bool AskCloseUnsaved(string message);
}
