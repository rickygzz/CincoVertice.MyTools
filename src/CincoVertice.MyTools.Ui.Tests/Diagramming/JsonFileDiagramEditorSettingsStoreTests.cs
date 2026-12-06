using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Diagramming;

public sealed class JsonFileDiagramEditorSettingsStoreTests : IDisposable
{
    private static readonly DiagramStyleModel _style = new(
        Color.FromArgb(255, 255, 255, 0),
        Color.FromArgb(255, 1, 2, 3),
        3,
        true,
        Color.FromArgb(255, 4, 5, 6),
        18,
        "Consolas");

    private readonly string _folder = Path.Combine(
        Path.GetTempPath(),
        "JsonFileDiagramEditorSettingsStoreTests_" + Guid.NewGuid());

    private readonly JsonFileDiagramEditorSettingsStore _store;

    public JsonFileDiagramEditorSettingsStoreTests()
    {
        _store = new JsonFileDiagramEditorSettingsStore(Path.Combine(_folder, "config", "diagrameditor.json"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private void WriteFile(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_store.FilePath)!);
        File.WriteAllText(_store.FilePath, text);
    }

    [Fact]
    public void LoadDefaults_ReadsTheShippedFile_WithoutItsWindowAndRecentLists_AndNeverTheUsersFile()
    {
        // Arrange: a defaults file made by copying someone's settings, window and recent lists included
        string defaults = Path.Combine(_folder, "defaults", "diagrameditor.json");
        var copied = new JsonFileDiagramEditorSettingsStore(defaults);
        copied.Save(new DiagramEditorSettingsModel(
            _style,
            DiagramRouting.Straight,
            DiagramArrowHeads.Both,
            IsPropertiesPanelVisible: false,
            Window: new DiagramWindowSizeModel(new Size(900, 600), false),
            IsLayersPanelVisible: true,
            Theme: "Office",
            RecentColors: [Color.Red],
            RecentFiles: [@"C:\Diagrams\mine.svg"]));
        var store = new JsonFileDiagramEditorSettingsStore(_store.FilePath, defaults);

        // Act
        DiagramEditorSettingsModel? read = store.LoadDefaults();

        // Assert: the preferences, not the history; and the user's own settings are still none
        Assert.Equal(
            new DiagramEditorSettingsModel(
                _style,
                DiagramRouting.Straight,
                DiagramArrowHeads.Both,
                IsPropertiesPanelVisible: false,
                IsLayersPanelVisible: true,
                Theme: "Office"),
            read);
        Assert.Null(store.Load());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("missing.json")]
    [InlineData("broken.json")]
    public void LoadDefaults_WithoutAFileThatCanBeRead_GivesNothing(string? name)
    {
        // Arrange
        string? defaults = name is null ? null : Path.Combine(_folder, name);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "broken.json"), "{ not json");

        // Act & Assert
        Assert.Null(new JsonFileDiagramEditorSettingsStore(_store.FilePath, defaults).LoadDefaults());
    }

    [Fact]
    public void Load_WithoutAFile_GivesNothing()
    {
        Assert.Null(_store.Load());
    }

    [Fact]
    public void SaveThenLoad_GivesTheSameSettings()
    {
        // Arrange
        var settings = new DiagramEditorSettingsModel(
            _style,
            DiagramRouting.Straight,
            DiagramArrowHeads.Both,
            false,
            new DiagramWindowSizeModel(new Size(900, 600), true),
            IsLayersPanelVisible: true);

        // Act
        _store.Save(settings);

        // Assert
        Assert.Equal(settings, _store.Load());
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(_store.FilePath)!, "*.tmp"));
    }

    [Fact]
    public void SaveThenLoad_NoFillAndNoWindow_StayThatWay()
    {
        // Arrange
        var settings = new DiagramEditorSettingsModel(
            _style with { Fill = Color.Empty },
            DiagramRouting.Elbow,
            DiagramArrowHeads.End);

        // Act
        _store.Save(settings);

        // Assert
        Assert.Equal(settings, _store.Load());
    }

    [Fact]
    public void Save_WritesAFileThatIsEasyToRead()
    {
        // Act
        _store.Save(new DiagramEditorSettingsModel(
            _style,
            DiagramRouting.Elbow,
            DiagramArrowHeads.End,
            Window: new DiagramWindowSizeModel(new Size(900, 600), false)));

        // Assert
        string json = File.ReadAllText(_store.FilePath);
        Assert.Contains("\"fill\": \"#FFFF00\"", json);
        Assert.Contains("\"fontFamily\": \"Consolas\"", json);
        Assert.Contains("\"routing\": \"Elbow\"", json);
        Assert.Contains("\"width\": 900", json);
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("{ \"routing\": \"Elbow\" }")]
    [InlineData("{ \"style\": { }, \"routing\": \"Sideways\" }")]
    public void Load_ABrokenFile_GivesNothing(string text)
    {
        // Arrange
        WriteFile(text);

        // Act & Assert
        Assert.Null(_store.Load());
    }

    [Fact]
    public void Load_ReadsAFileEditedByHand()
    {
        // Arrange
        WriteFile("""
            {
                // comments and trailing commas are fine
                "style": { "fill": "#00ff00", "lineWidth": 9999, "fontSize": 1, "fontFamily": "Georgia" },
                "routing": "Straight",
            }
            """);

        // Act
        DiagramEditorSettingsModel? settings = _store.Load();

        // Assert: what's out of range is brought into range; what's left out has its default
        Assert.NotNull(settings);
        Assert.Equal(Color.FromArgb(255, 0, 255, 0), settings.Style.Fill);
        Assert.Equal(100, settings.Style.LineWidth);
        Assert.Equal(6, settings.Style.FontSize);
        Assert.Equal("Georgia", settings.Style.FontFamily);
        Assert.Equal(DiagramRouting.Straight, settings.Routing);
        Assert.Equal(DiagramArrowHeads.End, settings.Heads);
        Assert.True(settings.IsPropertiesPanelVisible);
        Assert.Null(settings.Window);
    }

    [Fact]
    public void Save_WhenItCantWrite_DoesntStopTheEditor()
    {
        // Arrange: a folder where the file should be
        Directory.CreateDirectory(_store.FilePath);

        // Act & Assert: reaching the end is the point
        _store.Save(new DiagramEditorSettingsModel(_style, DiagramRouting.Elbow, DiagramArrowHeads.End));
        Assert.True(Directory.Exists(_store.FilePath));
    }
}
