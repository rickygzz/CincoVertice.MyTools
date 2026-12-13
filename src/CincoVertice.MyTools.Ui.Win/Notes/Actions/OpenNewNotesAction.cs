using CincoVertice.MyTools.Ui.Win.Notes.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;

namespace CincoVertice.MyTools.Ui.Win.Notes.Actions;

/// <summary>
///     Shows the notes window with a new note to type in: the empty one already open, if there's one. A note left
///     empty isn't opened again next time.
/// </summary>
public sealed class OpenNewNotesAction : IAppAction
{
    private readonly NotesWindowService _window;

    public OpenNewNotesAction(NotesWindowService window)
    {
        _window = window;
    }

    public string Name => "OpenNewNotes";

    public string? DefaultShortcut => null;

    public Task ExecuteAsync()
    {
        _window.OpenNew();

        return Task.CompletedTask;
    }
}
