namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>A note's text after a change, lines ending with \n, and where the caret is.</summary>
/// <param name="Tab">The note's tab, from the left.</param>
public sealed record NoteEditModel(int Tab, string Text, int Caret);
