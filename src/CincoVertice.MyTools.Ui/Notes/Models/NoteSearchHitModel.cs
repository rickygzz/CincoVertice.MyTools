namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>A match in a note: its file, its line (from 1) and where it is in the note's text, with its line to show.</summary>
public sealed record NoteSearchHitModel(string Path, string Title, int Line, int Start, int Length, string LineText);
