using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class JsonFileExplorerSettingsStoreTests : IDisposable
{
    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "FileExplorerStore-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void SaveThenLoad_GivesTheSame()
    {
        var store = new JsonFileExplorerSettingsStore(Path.Combine(_folder, "fileexplorer.json"));
        var settings = new FileExplorerSettingsModel(
            [new FilePaneSettingsModel(["C:\\Trips", "C:\\Trips\\Lake"], 1), new FilePaneSettingsModel(["D:\\"], 0)],
            ActivePane: 1,
            IsTwoPanes: true,
            IsPreviewShown: true,
            ShowsHidden: false,
            Favorites: ["C:\\Trips"],
            Window: new FileExplorerWindowModel(1200, 700, IsMaximized: true),
            IsDark: false,
            IsTreeShown: false,
            RecentFolders: ["C:\\Trips\\Lake", "D:\\"],
            Zoom: 150,
            Icons: FileIconStyle.Material);

        store.Save(settings);
        FileExplorerSettingsModel? loaded = store.Load();

        Assert.NotNull(loaded);
        Assert.Equal(["C:\\Trips", "C:\\Trips\\Lake"], loaded.Panes[0].Tabs);
        Assert.Equal(1, loaded.Panes[0].Shown);
        Assert.Equal(["D:\\"], loaded.Panes[1].Tabs);
        Assert.Equal(1, loaded.ActivePane);
        Assert.True(loaded.IsTwoPanes);
        Assert.True(loaded.IsPreviewShown);
        Assert.Equal(["C:\\Trips"], loaded.Favorites);
        Assert.Equal(settings.Window, loaded.Window);
        Assert.False(loaded.IsDark);
        Assert.False(loaded.IsTreeShown);
        Assert.Equal(["C:\\Trips\\Lake", "D:\\"], loaded.RecentFolders);
        Assert.Equal(150, loaded.Zoom);
        Assert.Equal(FileIconStyle.Material, loaded.Icons);
        string text = File.ReadAllText(Path.Combine(_folder, "fileexplorer.json"));
        Assert.Contains("\"icons\": \"Material\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_MissingOrBroken_IsNone_AndAHandWrittenFileMayLeaveThingsOut()
    {
        string path = Path.Combine(_folder, "fileexplorer.json");
        var store = new JsonFileExplorerSettingsStore(path);

        Assert.Null(store.Load());

        Directory.CreateDirectory(_folder);
        File.WriteAllText(path, "{ not json");
        Assert.Null(store.Load());

        File.WriteAllText(path, """{ "panes": [ { "tabs": [ "C:\\Trips", null, " " ], "shown": -3 }, null ] }""");
        FileExplorerSettingsModel? loaded = store.Load();

        Assert.NotNull(loaded);
        Assert.Equal(["C:\\Trips"], Assert.Single(loaded.Panes).Tabs);
        Assert.Equal(0, loaded.Panes[0].Shown);
        Assert.Null(loaded.Favorites);
        Assert.Null(loaded.Window);
        Assert.Null(loaded.IsDark);
        Assert.True(loaded.IsTreeShown);
        Assert.Null(loaded.RecentFolders);
        Assert.Equal(100, loaded.Zoom);
        Assert.Equal(FileIconStyle.Windows, loaded.Icons);

        // An icon style mistyped by hand is Windows', the rest still read
        File.WriteAllText(path, """{ "icons": "Materail", "zoom": 150 }""");
        Assert.Equal(FileIconStyle.Windows, store.Load()?.Icons);
        Assert.Equal(150, store.Load()?.Zoom);
        File.WriteAllText(path, """{ "icons": "material" }""");
        Assert.Equal(FileIconStyle.Material, store.Load()?.Icons);
    }

    [Fact]
    public void SaveThenLoad_KeepsEachTabsSort()
    {
        var store = new JsonFileExplorerSettingsStore(Path.Combine(_folder, "fileexplorer.json"));
        FileSortModel[] sorts = [new(FileSortColumn.Size, IsDescending: true), new(FileSortColumn.Modified)];

        store.Save(new FileExplorerSettingsModel(
            [new FilePaneSettingsModel(["C:\\Trips", "C:\\Trips\\Lake"], 0, sorts)]));

        Assert.Equal(sorts, store.Load()?.Panes[0].Sorts);
    }

    [Fact]
    public void Load_ATabWithoutASortOrWithOneMistyped_IsByName_AndABlankTabTakesItsSortWithIt()
    {
        string path = Path.Combine(_folder, "fileexplorer.json");
        var store = new JsonFileExplorerSettingsStore(path);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(
            path,
            """
            { "panes": [ {
                "tabs": [ "C:\\A", " ", "C:\\B", "C:\\C", "C:\\D" ],
                "sorts": [ { "column": "Sise", "descending": true }, { "column": "Type" }, { "column": "size", "descending": true }, null ]
            } ] }
            """);

        FilePaneSettingsModel? pane = store.Load()?.Panes[0];

        Assert.Equal(["C:\\A", "C:\\B", "C:\\C", "C:\\D"], pane?.Tabs);
        Assert.Equal(
            [
                FileSortModel.Default,
                new FileSortModel(FileSortColumn.Size, IsDescending: true),
                FileSortModel.Default,
                FileSortModel.Default,
            ],
            pane?.Sorts);
    }
}
