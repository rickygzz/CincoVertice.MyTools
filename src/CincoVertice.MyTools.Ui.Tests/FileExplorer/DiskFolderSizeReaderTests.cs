using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class DiskFolderSizeReaderTests : IDisposable
{
    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "DiskFolderSizeReaderTests-" + Guid.NewGuid().ToString("N"));
    private readonly DiskFolderSizeReader _reader = new();

    public DiskFolderSizeReaderTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private void Write(string path, int size)
    {
        string full = Path.Combine(_folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, new byte[size]);
    }

    [Fact]
    public void Read_AddsUpEverythingInside_HiddenFilesToo()
    {
        // Arrange: enough folders for several to be read at a time
        Write("plan.txt", 10);
        Write(Path.Combine("Photos", "lake.png"), 500);
        Write(Path.Combine("Photos", "Old", "pier.png"), 300);
        File.SetAttributes(Path.Combine(_folder, "plan.txt"), FileAttributes.Hidden);
        Directory.CreateDirectory(Path.Combine(_folder, "Empty"));

        for (int i = 0; i < 100; i++)
        {
            Write(Path.Combine("Many", $"{i}", "in", "a.bin"), i);
        }

        // Act
        FolderSizeNodeModel root = _reader.Read(_folder, null, CancellationToken.None);

        // Assert
        Assert.Equal(10 + 500 + 300 + 4950, root.TotalSize);
        Assert.Equal(103, root.TotalFiles);
        Assert.Equal(4 + 200, root.TotalFolders);
        Assert.Equal(0, root.TotalUnread);
        FolderSizeNodeModel photos = root.Folders.Single(folder => folder.Name == "Photos");
        Assert.Equal(800, photos.TotalSize);
        Assert.Equal(Path.Combine(_folder, "Photos", "Old"), photos.Folders.Single().Path);
    }

    [Fact]
    public void Read_AFileOnlyOnline_CountsAsTakingNothing()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows marks them.");

        // Arrange: Offline is the older mark, which a program may set
        Write("cloud.bin", 1000);
        Write("here.bin", 10);
        File.SetAttributes(Path.Combine(_folder, "cloud.bin"), FileAttributes.Offline);

        // Act
        FolderSizeNodeModel root = _reader.Read(_folder, null, CancellationToken.None);

        // Assert
        Assert.Equal((10, 2, 1), (root.TotalSize, root.TotalFiles, root.TotalOnlineOnly));
    }

    [Fact]
    public void Read_Canceled_GivesWhatWasReadByThen()
    {
        Write("plan.txt", 10);
        Write(Path.Combine("Photos", "lake.png"), 500);

        FolderSizeNodeModel root = _reader.Read(_folder, null, new CancellationToken(canceled: true));

        Assert.Equal(10, root.TotalSize);
    }

    [Fact]
    public void Read_AFolderNotThere_Throws() => Assert.Throws<DirectoryNotFoundException>(
        () => _reader.Read(Path.Combine(_folder, "None"), null, CancellationToken.None));
}
