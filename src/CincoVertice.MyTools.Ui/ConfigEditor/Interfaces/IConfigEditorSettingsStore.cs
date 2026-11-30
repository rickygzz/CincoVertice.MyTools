using CincoVertice.MyTools.Ui.ConfigEditor.Models;

namespace CincoVertice.MyTools.Ui.ConfigEditor.Interfaces;

/// <summary>Where the config editor's settings are kept: config\configeditor.json in the app.</summary>
public interface IConfigEditorSettingsStore
{
    /// <returns>The settings; null when there are none yet, or they can't be read.</returns>
    ConfigEditorSettingsModel? Load();

    void Save(ConfigEditorSettingsModel settings);
}
