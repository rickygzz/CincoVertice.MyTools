using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

public interface IFileExplorerSettingsStore
{
    /// <returns>The settings; null when there are none yet, or they can't be read.</returns>
    FileExplorerSettingsModel? Load();

    void Save(FileExplorerSettingsModel settings);
}
