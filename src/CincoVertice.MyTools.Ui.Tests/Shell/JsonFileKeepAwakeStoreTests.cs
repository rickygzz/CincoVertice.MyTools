using CincoVertice.MyTools.Ui.Shell.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Shell;

public sealed class JsonFileKeepAwakeStoreTests : IDisposable
{
    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "KeepAwakeStoreTests", Guid.NewGuid().ToString("N"));

    private readonly JsonFileKeepAwakeStore _store;

    public JsonFileKeepAwakeStoreTests()
    {
        // In a folder that doesn't exist yet: saving creates it
        _store = new JsonFileKeepAwakeStore(Path.Combine(_folder, "config", "keepawake.json"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Load_WithoutAFile_IsOff()
    {
        // The computer sleeps as Windows' settings say until the user asks otherwise
        Assert.False(_store.Load());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SaveThenLoad_GivesWhatWasSaved(bool isOn)
    {
        // Act
        _store.Save(isOn);

        // Assert
        Assert.Equal(isOn, _store.Load());
        Assert.Contains("\"isOn\"", File.ReadAllText(_store.FilePath));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{ \"isOn\": \"yes\" }")]
    [InlineData("null")]
    [InlineData("{}")]
    public void Load_ABrokenFile_IsOff(string text)
    {
        // Arrange
        Directory.CreateDirectory(Path.GetDirectoryName(_store.FilePath)!);
        File.WriteAllText(_store.FilePath, text);

        // Act & Assert
        Assert.False(_store.Load());
    }
}
