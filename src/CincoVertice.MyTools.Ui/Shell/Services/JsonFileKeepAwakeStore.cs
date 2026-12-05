using System.Text.Json;
using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.Shell.Interfaces;

namespace CincoVertice.MyTools.Ui.Shell.Services;

/// <summary>
///     Whether the computer is kept awake, in a JSON file: { "isOn": true }. A missing or broken file means no, so
///     the computer sleeps as Windows' settings say. Not in activity.cfg, which the user edits and whose old
///     KeepAwake setting is ignored.
/// </summary>
public sealed class JsonFileKeepAwakeStore : IKeepAwakeStore
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public JsonFileKeepAwakeStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public bool Load()
    {
        try
        {
            return File.Exists(FilePath)
                && JsonSerializer.Deserialize<SettingsFile>(File.ReadAllText(FilePath), _options)?.IsOn == true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return false;
        }
    }

    public void Save(bool isOn)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            AtomicFile.WriteAllText(FilePath, JsonSerializer.Serialize(new SettingsFile(isOn), _options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Turning it on again by hand after a restart is better than stopping the app
        }
    }

    private sealed record SettingsFile(bool? IsOn);
}
