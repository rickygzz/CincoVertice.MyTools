namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>A picture pasted into a tab's note, as a PNG file's bytes.</summary>
public sealed record NoteImageModel(int Tab, byte[] Png);
