using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.JsonEditor.Interfaces;
using CincoVertice.MyTools.Ui.JsonEditor.Models;

namespace CincoVertice.MyTools.Ui.JsonEditor.Services;

/// <summary>
///     The JSON editor's settings in a JSON file, read when a window opens and written when the user changes one. A
///     missing or broken file gives no settings, and one that can't be written keeps the choice for this window only.
/// </summary>
public sealed class JsonFileJsonEditorSettingsStore : IJsonEditorSettingsStore
{
    public JsonFileJsonEditorSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public JsonEditorSettingsModel? Load() =>
        JsonSettingsFile.Read<SettingsFile>(FilePath) is SettingsFile file
            ? new JsonEditorSettingsModel(file.Dark, file.Tree)
            : null;

    // Kept for this window only when it can't be written
    public void Save(JsonEditorSettingsModel settings) =>
        JsonSettingsFile.Write(FilePath, new SettingsFile(settings.IsDark, settings.IsTreeShown));

    private sealed record SettingsFile(bool? Dark = null, bool Tree = false);
}
