namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>A tab dragged from one place to another; the view has already moved it.</summary>
public sealed record NoteTabMoveModel(int From, int To);
