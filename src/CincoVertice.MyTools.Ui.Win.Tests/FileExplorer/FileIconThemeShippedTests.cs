using System.Drawing;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.FileExplorer;

/// <summary>Material Icon Theme as shipped next to the exe, as scripts\Update-MaterialIcons.ps1 brought it.</summary>
public sealed class FileIconThemeShippedTests
{
    [Fact]
    public void TheThemeShipped_Reads_AndNamesIconsAsVsCodeDoes()
    {
        // Act
        FileIconTheme? theme = Shipped();

        // Assert
        Assert.NotNull(theme);
        Assert.Equal("folder-src", theme.IconOf("src", isFolder: true));
        Assert.Equal("folder-src-open", theme.IconOf("SRC", isFolder: true, isOpen: true));
        Assert.Equal("folder", theme.IconOf("Lake", isFolder: true));
        Assert.Equal("csharp", theme.IconOf("Program.cs", isFolder: false));
        Assert.Equal("nodejs", theme.IconOf("package.json", isFolder: false));
        Assert.Equal("file", theme.IconOf("packing.weekend", isFolder: false));
    }

    [Fact]
    public void EveryIconShipped_IsThere_AndWindowsDrawsIt()
    {
        // Arrange
        FileIconTheme theme = Shipped()!;
        List<string> notDrawn = [];

        // Act: Direct2D's SVG, as the lists draw them, at the smallest size they're shown
        foreach (string icon in theme.Icons)
        {
            string path = theme.PathOf(icon)!;

            using Bitmap? picture = File.Exists(path) ? ShellIcons.Draw(File.ReadAllText(path), 16) : null;

            if (picture is null || !HasInk(picture))
            {
                notDrawn.Add(icon);
            }
        }

        // Assert
        Assert.True(theme.Icons.Count() > 1000);
        Assert.Empty(notDrawn);
    }

    private static FileIconTheme? Shipped() =>
        new JsonFileIconThemeStore(
            Path.Combine(FileExplorerWindowService.MaterialIconsFolder, "material-icons.json"),
            Path.Combine(FileExplorerWindowService.MaterialIconsFolder, "icons"),
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "fileexplorericons.json"))
            .Load();

    private static bool HasInk(Bitmap picture)
    {
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (picture.GetPixel(x, y).A > 0)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
