using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Interfaces;

public interface INotesSettingsStore
{
    /// <returns>The settings; null when there are none yet, or they can't be read.</returns>
    NotesSettingsModel? Load();

    void Save(NotesSettingsModel settings);
}
