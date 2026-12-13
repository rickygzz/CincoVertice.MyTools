namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>A tab the notes window had open: its file, and where its caret was.</summary>
public sealed record NoteTabSettingsModel(string Path, int Caret);
