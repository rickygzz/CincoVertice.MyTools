using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

public sealed class JsonFileNotesSettingsStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"notes-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Saved_IsReadBack()
    {
        // Arrange
        string path = Path.Combine(_folder, "notes.json");
        var settings = new NotesSettingsModel(
            [new NoteTabSettingsModel(Path.Combine(_folder, "a.md"), 3), new NoteTabSettingsModel("b.md", 0)],
            1,
            new NotesWindowModel(900, 600, true),
            IsDark: true,
            IsPreviewShown: true,
            ShowLineNumbers: false,
            WrapsLines: false,
            IsPreviewOnly: true,
            Zoom: 125,
            RecentEmojis: ["\u2705", "\U0001F680"]);

        // Act
        new JsonFileNotesSettingsStore(path).Save(settings);
        NotesSettingsModel? read = new JsonFileNotesSettingsStore(path).Load();

        // Assert
        Assert.NotNull(read);
        Assert.Equal(settings.Tabs, read.Tabs);
        Assert.Equal(1, read.Shown);
        Assert.Equal(settings.Window, read.Window);
        Assert.Equal(settings.RecentEmojis, read.RecentEmojis);
        Assert.Equal(settings with { Tabs = read.Tabs, RecentEmojis = read.RecentEmojis }, read);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{ broken")]
    public void AMissingOrBrokenFile_IsNone(string? content)
    {
        // Arrange
        string path = Path.Combine(_folder, "notes.json");

        if (content is not null)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(path, content);
        }

        // Act and Assert
        Assert.Null(new JsonFileNotesSettingsStore(path).Load());
    }

    [Fact]
    public void BlankPaths_AreLeftOut()
    {
        // Arrange
        string path = Path.Combine(_folder, "notes.json");
        Directory.CreateDirectory(_folder);
        File.WriteAllText(path, """{ "tabs": [ { "path": " ", "caret": 1 }, null, { "path": "a.md", "caret": -4 } ] }""");

        // Act
        NotesSettingsModel? read = new JsonFileNotesSettingsStore(path).Load();

        // Assert
        Assert.NotNull(read);
        Assert.Equal([new NoteTabSettingsModel("a.md", 0)], read.Tabs);
        Assert.True(read.ShowLineNumbers);
        Assert.True(read.WrapsLines);
        Assert.Equal(100, read.Zoom);
        Assert.Null(read.IsDark);
    }
}
