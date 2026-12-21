using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

internal sealed class FakeFileExplorerSettingsStore : IFileExplorerSettingsStore
{
    public FileExplorerSettingsModel? Settings { get; set; }

    public FileExplorerSettingsModel? Load() => Settings;

    public void Save(FileExplorerSettingsModel settings) => Settings = settings;
}
