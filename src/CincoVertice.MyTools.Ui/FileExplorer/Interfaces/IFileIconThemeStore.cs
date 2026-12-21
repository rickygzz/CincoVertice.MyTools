using CincoVertice.MyTools.Ui.FileExplorer.Services;

namespace CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

/// <summary>The icon theme shipped, with the user's own associations.</summary>
public interface IFileIconThemeStore
{
    /// <returns>The theme, read again; null when it isn't there or can't be read.</returns>
    FileIconTheme? Load();
}
