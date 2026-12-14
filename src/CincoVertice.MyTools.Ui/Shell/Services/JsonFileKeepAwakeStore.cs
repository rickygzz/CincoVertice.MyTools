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
    public JsonFileKeepAwakeStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public bool Load() => JsonSettingsFile.Read<SettingsFile>(FilePath)?.IsOn == true;

    // Turning it on again by hand after a restart is better than stopping the app
    public void Save(bool isOn) => JsonSettingsFile.Write(FilePath, new SettingsFile(isOn));

    private sealed record SettingsFile(bool? IsOn);
}
