namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>A part of a note shown its own way, by its place in the text (lines end with \n).</summary>
public readonly record struct NoteSpanModel(int Start, int Length, NoteSpanKind Kind);
