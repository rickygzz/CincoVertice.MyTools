using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class JsonFileVideoEditorSettingsStoreTests : IDisposable
{
    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "VideoEditorSettingsTests", Guid.NewGuid().ToString("N"));

    private readonly JsonFileVideoEditorSettingsStore _store;

    public JsonFileVideoEditorSettingsStoreTests()
    {
        // In a folder that doesn't exist yet: Save creates it
        _store = new JsonFileVideoEditorSettingsStore(Path.Combine(_folder, "config", "videoeditor.json"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void SaveThenLoad_GivesItBack()
    {
        // Act
        _store.Save(new VideoEditorSettingsModel(@"C:\Clips", @"C:\Music"));

        // Assert
        Assert.Equal(new VideoEditorSettingsModel(@"C:\Clips", @"C:\Music"), _store.Load());
    }

    [Fact]
    public void Load_WithoutAFile_OrABrokenOne_GivesNothing()
    {
        Assert.Null(_store.Load());

        Directory.CreateDirectory(Path.GetDirectoryName(_store.FilePath)!);
        File.WriteAllText(_store.FilePath, "{ not json");
        Assert.Null(_store.Load());
    }

    [Fact]
    public void Load_AFileWithoutTheSoundFolder_GivesItEmpty()
    {
        // Arrange
        Directory.CreateDirectory(Path.GetDirectoryName(_store.FilePath)!);
        File.WriteAllText(_store.FilePath, """{ "openFolder": "C:\\Clips" }""");

        // Assert
        Assert.Equal(new VideoEditorSettingsModel(@"C:\Clips", string.Empty), _store.Load());
    }

    [Fact]
    public void SaveThenLoad_KeepsTheSaveChoices_TheFormatToo_AndTheQualityByName()
    {
        // Arrange
        var settings = new VideoEditorSettingsModel(@"C:\Clips", string.Empty)
        {
            SaveChoices = new VideoSaveChoicesModel(720, 15, VideoSaveQuality.FitSize, 8, 640, 12) { IsGif = true },
        };

        // Act
        _store.Save(settings);

        // Assert
        Assert.Equal(settings, _store.Load());
        Assert.Contains("\"quality\": \"FitSize\"", File.ReadAllText(_store.FilePath));
    }
}
