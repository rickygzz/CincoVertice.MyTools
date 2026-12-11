using System.Text.Json;
using System.Text.Json.Serialization;
using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.VideoEditor.Interfaces;
using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>The video editor's folders and save choices in a JSON file. A missing or broken file gives nothing.</summary>
public sealed class JsonFileVideoEditorSettingsStore : IVideoEditorSettingsStore
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public JsonFileVideoEditorSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public VideoEditorSettingsModel? Load()
    {
        try
        {
            return File.Exists(FilePath)
                && JsonSerializer.Deserialize<SettingsFile>(File.ReadAllText(FilePath), _options) is SettingsFile file
                ? new VideoEditorSettingsModel(file.OpenFolder ?? string.Empty, file.SoundFolder ?? string.Empty)
                {
                    SaveChoices = file.SaveChoices,
                }
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Save(VideoEditorSettingsModel settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var file = new SettingsFile(settings.OpenFolder, settings.SoundFolder, settings.SaveChoices);
            AtomicFile.WriteAllText(FilePath, JsonSerializer.Serialize(file, _options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Kept in the window only
        }
    }

    private sealed record SettingsFile(string? OpenFolder, string? SoundFolder, VideoSaveChoicesModel? SaveChoices);
}
