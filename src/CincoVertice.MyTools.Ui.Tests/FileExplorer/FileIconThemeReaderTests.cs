using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class FileIconThemeReaderTests
{
    // As Material Icon Theme's dist\material-icons.json, in small
    private const string Manifest =
        """
        {
          "iconDefinitions": {
            "file": { "iconPath": "./../icons/file.svg" },
            "folder": { "iconPath": "./../icons/folder.svg" },
            "folder-open": { "iconPath": "./../icons/folder-open.svg" },
            "folder-src": { "iconPath": "./../icons/folder-src.svg" },
            "folder-src-open": { "iconPath": "./../icons/folder-src-open.svg" },
            "folder-dist": { "iconPath": "./../icons/folder-dist.svg" },
            "folder-dist-open": { "iconPath": "./../icons/folder-dist-open.svg" },
            "typescript": { "iconPath": "./../icons/typescript.svg" },
            "test-ts": { "iconPath": "./../icons/test-ts.svg" },
            "nodejs": { "iconPath": "./../icons/nodejs.svg" },
            "toml": { "iconPath": "./../icons/toml.svg" },
            "toml_light": { "iconPath": "./../icons/toml_light.svg" },
            "settings": { "iconPath": "./../icons/settings.svg" },
            "settings_light": { "iconPath": "./../icons/settings_light.svg" }
          },
          "folderNames": { "src": "folder-src", "lost": "folder-gone" },
          "folderNamesExpanded": { "src": "folder-src-open" },
          "fileExtensions": { "ts": "typescript", "test.ts": "test-ts", "toml": "toml" },
          "fileNames": { "package.json": "nodejs" },
          "file": "file",
          "folder": "folder",
          "folderExpanded": "folder-open",
          "light": { "fileExtensions": { "toml": "toml_light" } }
        }
        """;

    private static readonly string Icons = Path.Combine("app", "materialicons", "icons");

    [Theory]
    [InlineData("src", false, "folder-src")]
    [InlineData("Src", true, "folder-src-open")]
    [InlineData("Lake", false, "folder")]
    [InlineData("Lake", true, "folder-open")]
    [InlineData("lost", false, "folder")]
    public void AFolder_HasItsNamesIcon_IgnoringCase_ElseAnyFolders(string name, bool isOpen, string icon)
    {
        // Act
        FileIconTheme theme = FileIconThemeReader.Read(Manifest, Icons, null)!;

        // Assert: an icon the theme names but hasn't is none
        Assert.Equal(icon, theme.IconOf(name, isFolder: true, isOpen));
    }

    [Theory]
    [InlineData("Package.JSON", "nodejs")]
    [InlineData("trip.ts", "typescript")]
    [InlineData("trip.test.ts", "test-ts")]
    [InlineData("trip.unit.test.ts", "test-ts")]
    [InlineData("packing.txt", "file")]
    [InlineData("README", "file")]
    public void AFile_HasItsNamesIcon_ElseItsLongestExtensions_ElseAnyFiles(string name, string icon)
    {
        // Act
        FileIconTheme theme = FileIconThemeReader.Read(Manifest, Icons, null)!;

        // Assert
        Assert.Equal(icon, theme.IconOf(name, isFolder: false));
    }

    [Fact]
    public void LightColors_HaveTheLightIcons_WhereTheThemeHasThem()
    {
        // Act
        FileIconTheme theme = FileIconThemeReader.Read(Manifest, Icons, null)!;

        // Assert
        Assert.Equal("toml_light", theme.IconOf("trip.toml", isFolder: false, isLight: true));
        Assert.Equal("toml", theme.IconOf("trip.toml", isFolder: false));
        Assert.Equal("typescript", theme.IconOf("trip.ts", isFolder: false, isLight: true));
    }

    [Fact]
    public void AnIcon_IsItsSvgFile_InTheIconsFolder()
    {
        // Act
        FileIconTheme theme = FileIconThemeReader.Read(Manifest, Icons, null)!;

        // Assert
        Assert.Equal(Path.Combine(Icons, "folder-src-open.svg"), theme.PathOf("folder-src-open"));
        Assert.Null(theme.PathOf("folder-gone"));
        Assert.Equal(14, theme.Icons.Count());
    }

    [Fact]
    public void TheUsersAssociations_ComeFirst_AsMaterialIconThemesSettings()
    {
        // Arrange: a folder's icon without its "folder-", a file's by "*." and an extension or by its whole name
        const string associations =
            """
            {
              // Comments and trailing commas, as the user may write them
              "folders": { "build": "dist", "src": "folder-dist", "photos": "nowhere" },
              "files": { "*.ts": "settings", "trip.toml": "settings", "*.": "settings", "a.md": 3, },
            }
            """;

        // Act
        FileIconTheme theme = FileIconThemeReader.Read(Manifest, Icons, associations)!;

        // Assert
        Assert.Equal("folder-dist", theme.IconOf("Build", isFolder: true));
        Assert.Equal("folder-dist-open", theme.IconOf("build", isFolder: true, isOpen: true));
        Assert.Equal("folder-dist", theme.IconOf("src", isFolder: true));
        Assert.Equal("folder", theme.IconOf("photos", isFolder: true));
        Assert.Equal("settings", theme.IconOf("trip.ts", isFolder: false));
        Assert.Equal("test-ts", theme.IconOf("trip.test.ts", isFolder: false));
        Assert.Equal("settings", theme.IconOf("trip.toml", isFolder: false));
        Assert.Equal("settings_light", theme.IconOf("trip.toml", isFolder: false, isLight: true));
        Assert.Equal("file", theme.IconOf("a.md", isFolder: false));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[1, 2]")]
    [InlineData("""{ "folders": ["build"] }""")]
    public void AssociationsThatArentAny_LeaveTheTheme_AsShipped(string associations)
    {
        // Act
        FileIconTheme theme = FileIconThemeReader.Read(Manifest, Icons, associations)!;

        // Assert
        Assert.Equal("folder-src", theme.IconOf("src", isFolder: true));
        Assert.Equal("typescript", theme.IconOf("trip.ts", isFolder: false));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"folderNames\": { } }")]
    [InlineData("{ \"iconDefinitions\": [] }")]
    [InlineData("{ \"iconDefinitions\": ")]
    public void AManifestThatIsntOne_IsNoTheme(string manifest)
    {
        // Act
        FileIconTheme? theme = FileIconThemeReader.Read(manifest, Icons, null);

        // Assert
        Assert.Null(theme);
    }
}
