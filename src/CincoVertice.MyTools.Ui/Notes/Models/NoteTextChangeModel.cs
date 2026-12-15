namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>
///     A change to make to a note's text: replace from Start, Length characters, with Text; the caret then, with
///     SelectionLength characters selected from it.
/// </summary>
public sealed record NoteTextChangeModel(int Start, int Length, string Text, int Caret, int SelectionLength = 0);
