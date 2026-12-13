using CincoVertice.MyTools.Ui.Notes.Interfaces;
using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

internal sealed class FakeNotesSettingsStore : INotesSettingsStore
{
    public NotesSettingsModel? Settings { get; set; }

    public NotesSettingsModel? Load() => Settings;

    public void Save(NotesSettingsModel settings) => Settings = settings;
}
