namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>The notes window closing: its size, whether the user closed it, and whether to stay open after all.</summary>
public sealed class NotesClosingModel(NotesWindowModel window, bool isUserClosing) : EventArgs
{
    public NotesWindowModel Window { get; } = window;

    /// <summary>False when the app exits or Windows shuts down, which nothing should hold up.</summary>
    public bool IsUserClosing { get; } = isUserClosing;

    public bool Cancel { get; set; }
}
