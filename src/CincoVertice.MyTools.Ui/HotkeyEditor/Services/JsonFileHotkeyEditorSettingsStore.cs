using System.Text.Json;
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
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public JsonFileHotkeyEditorSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public HotkeyEditorSettingsModel? Load()
    {
        try
        {
            return File.Exists(FilePath)
                && JsonSerializer.Deserialize<SettingsFile>(File.ReadAllText(FilePath), _options) is SettingsFile file
                ? new HotkeyEditorSettingsModel(file.Dark)
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Save(HotkeyEditorSettingsModel settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            AtomicFile.WriteAllText(FilePath, JsonSerializer.Serialize(new SettingsFile(settings.IsDark), _options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Kept for this window only
        }
    }

    private sealed record SettingsFile(bool? Dark = null);
}
