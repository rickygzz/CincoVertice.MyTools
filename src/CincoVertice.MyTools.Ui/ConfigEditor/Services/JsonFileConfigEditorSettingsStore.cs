using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.ConfigEditor.Interfaces;
using CincoVertice.MyTools.Ui.ConfigEditor.Models;

namespace CincoVertice.MyTools.Ui.ConfigEditor.Services;

/// <summary>
///     The config editor's settings in a JSON file, read when its window opens and written when the user changes one.
///     A missing or broken file gives no settings, and one that can't be written keeps the choice for this window only.
/// </summary>
public sealed class JsonFileConfigEditorSettingsStore : IConfigEditorSettingsStore
{
    public JsonFileConfigEditorSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public ConfigEditorSettingsModel? Load() =>
        JsonSettingsFile.Read<SettingsFile>(FilePath) is SettingsFile file
            ? new ConfigEditorSettingsModel(file.Dark)
            : null;

    // Kept for this window only when it can't be written
    public void Save(ConfigEditorSettingsModel settings) =>
        JsonSettingsFile.Write(FilePath, new SettingsFile(settings.IsDark));

    private sealed record SettingsFile(bool? Dark = null);
}
