using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.VideoEditor.Interfaces;
using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>The video editor's folders and save choices in a JSON file. A missing or broken file gives nothing.</summary>
public sealed class JsonFileVideoEditorSettingsStore : IVideoEditorSettingsStore
{
    public JsonFileVideoEditorSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public VideoEditorSettingsModel? Load() =>
        JsonSettingsFile.Read<SettingsFile>(FilePath) is SettingsFile file
            ? new VideoEditorSettingsModel(file.OpenFolder ?? string.Empty, file.SoundFolder ?? string.Empty)
            {
                SaveChoices = file.SaveChoices,
            }
            : null;

    // Kept in the window only when it can't be written
    public void Save(VideoEditorSettingsModel settings) =>
        JsonSettingsFile.Write(
            FilePath,
            new SettingsFile(settings.OpenFolder, settings.SoundFolder, settings.SaveChoices));

    private sealed record SettingsFile(string? OpenFolder, string? SoundFolder, VideoSaveChoicesModel? SaveChoices);
}
