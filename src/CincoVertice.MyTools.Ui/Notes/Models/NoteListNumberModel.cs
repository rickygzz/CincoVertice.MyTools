namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>
///     A list item's number as the editor shows it: the characters from Start, Length of them ("2."), shown as Shown
///     ("b."), while the text keeps them.
/// </summary>
public readonly record struct NoteListNumberModel(int Start, int Length, string Shown);
