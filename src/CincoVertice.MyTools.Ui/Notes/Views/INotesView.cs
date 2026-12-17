using CincoVertice.MyTools.Ui.Help.Models;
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

    /// <summary>Raised when the text to find in the note shown changes, or the find bar opens with one.</summary>
    event EventHandler<NoteFindModel>? FindChanged;

    /// <summary>Raised for the next match (1) or the one before (-1), from the caret.</summary>
    event EventHandler<int>? FindStepRequested;

    event EventHandler? FindClosed;

    /// <summary>Raised when the text to find in all the notes changes.</summary>
    event EventHandler<NoteFindModel>? SearchRequested;

    event EventHandler<NoteSearchHitModel>? SearchHitChosen;

    /// <summary>Raised for a Ctrl+click in a note's text.</summary>
    event EventHandler<NoteClickModel>? LinkClicked;

    /// <summary>Raised when a picture is pasted, rather than text.</summary>
    event EventHandler<NoteImageModel>? ImagePasted;

    event EventHandler<NoteTabMoveModel>? TabMoved;

    event EventHandler? ThemeToggled;

    /// <summary>Raised to show the preview, or hide it.</summary>
    event EventHandler? PreviewToggled;

    /// <summary>Raised to show the preview alone, in the whole window, or the note again.</summary>
    event EventHandler? PreviewOnlyToggled;

    /// <summary>Raised for a click on a link in the preview, with its target as written.</summary>
    event EventHandler<string>? PreviewLinkClicked;

    /// <summary>Raised to show the line numbers, or hide them.</summary>
    event EventHandler? LineNumbersToggled;

    /// <summary>Raised to wrap long lines at the window's edge, or not.</summary>
    event EventHandler? WordWrapToggled;

    /// <summary>Raised to export the note shown as a page, as the preview shows it.</summary>
    event EventHandler<NoteExportFormat>? ExportRequested;

    /// <summary>Raised by View's zoom items, their keys and Ctrl+wheel.</summary>
    event EventHandler<NoteZoomStep>? ZoomRequested;

    /// <summary>Raised once an emoji from the toolbar's Emoji menu went into the note.</summary>
    event EventHandler<string>? EmojiInserted;

    bool IsDark { get; }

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

    /// <returns>Where to export a note as this format, offered in folder as name; null when cancelled.</returns>
    string? AskExportPath(string folder, string name, NoteExportFormat format);

    void ShowError(string message);

    /// <returns>True to close even so, losing what couldn't be saved.</returns>
    bool AskCloseUnsaved(string message);

    /// <summary>
    ///     Marks these matches in a tab's text, and selects the current one, scrolled to; none selected for -1.
    /// </summary>
    void ShowMatches(int index, IReadOnlyList<NoteRangeModel> matches, int current);

    /// <summary>How many matches the find bar has, and which one is selected.</summary>
    void ShowFindStatus(string status);

    void ShowSearchHits(IReadOnlyList<NoteSearchHitModel> hits, string status);

    /// <summary>Selects that part of a tab's text, scrolled to.</summary>
    void ShowRange(int index, NoteRangeModel range);

    /// <summary>Types a text at the caret of a tab, over what is selected, as the user would.</summary>
    void InsertText(int index, string text);

    /// <summary>Opens an address or a file with the program Windows has for it.</summary>
    void OpenExternal(string target);

    void ShowTheme(bool isDark);

    /// <summary>Shows the preview beside the note, or hides it.</summary>
    void ShowPreview(bool isShown);

    /// <summary>The preview alone, the note hidden, or beside the note; only while the preview is shown.</summary>
    void ShowPreviewOnly(bool isOnly);

    /// <summary>The note shown, as a formatted page, with the pictures it links to read.</summary>
    void ShowPreviewDocument(MarkdownDocumentModel document);

    /// <summary>Shows the line numbers beside the notes, or hides them.</summary>
    void ShowLineNumbers(bool isShown);

    /// <summary>Wraps long lines at the edge of the notes, or scrolls sideways to them.</summary>
    void ShowWordWrap(bool wraps);

    /// <summary>Shows the notes and the preview at a zoom, in percent (100: as they are).</summary>
    void ShowZoom(int percent);

    /// <summary>The emoji inserted last, most recent first, at the top of the Emoji menu.</summary>
    void ShowRecentEmojis(IReadOnlyList<string> emojis);
}
