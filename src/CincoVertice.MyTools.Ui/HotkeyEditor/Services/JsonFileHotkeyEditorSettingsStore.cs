using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;
using CincoVertice.MyTools.Ui.HotkeyEditor.Models;

namespace CincoVertice.MyTools.Ui.HotkeyEditor.Services;

/// <summary>
///     The hotkeys window's settings in a JSON file, read when its window opens and written when the user changes one.
///     A missing or broken file gives no settings, and one that can't be written keeps the choice for this window only.
/// </summary>
public sealed class JsonFileHotkeyEditorSettingsStore : IHotkeyEditorSettingsStore
{
    public JsonFileHotkeyEditorSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public HotkeyEditorSettingsModel? Load() =>
        JsonSettingsFile.Read<SettingsFile>(FilePath) is SettingsFile file
            ? new HotkeyEditorSettingsModel(file.Dark)
            : null;

    // Kept for this window only when it can't be written
    public void Save(HotkeyEditorSettingsModel settings) =>
        JsonSettingsFile.Write(FilePath, new SettingsFile(settings.IsDark));

    private sealed record SettingsFile(bool? Dark = null);
}
