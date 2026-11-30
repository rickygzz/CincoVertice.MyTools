using CincoVertice.MyTools.Ui.HotkeyEditor.Models;

namespace CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;

/// <summary>Where the hotkeys window's settings are kept: config\hotkeyeditor.json in the app.</summary>
public interface IHotkeyEditorSettingsStore
{
    /// <returns>The settings; null when there are none yet, or they can't be read.</returns>
    HotkeyEditorSettingsModel? Load();

    void Save(HotkeyEditorSettingsModel settings);
}
