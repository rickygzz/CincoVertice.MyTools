using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Services;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

internal sealed class FakeFileIconThemeStore : IFileIconThemeStore
{
    /// <summary>What a load gives; null as a theme that can't be read.</summary>
    public FileIconTheme? Theme { get; set; } = FileIconThemeReader.Read(
        """{ "iconDefinitions": { "folder": { "iconPath": "./../icons/folder.svg" } }, "folder": "folder" }""",
        "icons",
        null);

    public int Loads { get; private set; }

    public FileIconTheme? Load()
    {
        Loads++;

        return Theme;
    }
}
