namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>A part of a note's text, as the box has it (lines ending with \n).</summary>
public readonly record struct NoteRangeModel(int Start, int Length);
