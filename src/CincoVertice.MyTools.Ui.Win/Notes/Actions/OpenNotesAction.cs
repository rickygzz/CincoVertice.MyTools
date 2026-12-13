using CincoVertice.MyTools.Ui.Win.Notes.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;

namespace CincoVertice.MyTools.Ui.Win.Notes.Actions;

/// <summary>Shows the notes window, with the notes left open last time.</summary>
public sealed class OpenNotesAction : IAppAction
{
    private readonly NotesWindowService _window;

    public OpenNotesAction(NotesWindowService window)
    {
        _window = window;
    }

    public string Name => "OpenNotes";

    public string? DefaultShortcut => "Ctrl+Alt+N";

    public Task ExecuteAsync()
    {
        _window.Open();

        return Task.CompletedTask;
    }
}
