using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.Shell.Interfaces;

namespace CincoVertice.MyTools.Ui.Shell.Services;

/// <summary>
///     Whether to look for a newer version at start, in a JSON file: { "checkAtStart": true }. A missing or broken
///     file means no, since looking goes on the network.
/// </summary>
public sealed class JsonFileUpdateSettingsStore : IUpdateSettingsStore
{
    public JsonFileUpdateSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public bool LoadCheckAtStart() => JsonSettingsFile.Read<SettingsFile>(FilePath)?.CheckAtStart == true;

    // Asking again next time is better than stopping the app
    public void SaveCheckAtStart(bool checkAtStart) => JsonSettingsFile.Write(FilePath, new SettingsFile(checkAtStart));

    private sealed record SettingsFile(bool? CheckAtStart);
}
