using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class DiskFileSystemTests : IDisposable
{
    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "DiskFileSystemTests-" + Guid.NewGuid().ToString("N"));
    private readonly DiskFileSystem _files = new();

    public DiskFileSystemTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "Lake"));
        File.WriteAllText(Path.Combine(_folder, "packing.txt"), "Rain jacket");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void List_GivesFoldersAndFilesWithTheirSizes()
    {
        IReadOnlyList<FileEntryModel> entries = FileSorter.Sorted(_files.List(_folder, false), FileSortModel.Default);

        Assert.Equal(["Lake", "packing.txt"], entries.Select(entry => entry.Name));
        Assert.Equal(
            [Path.Combine(_folder, "Lake"), Path.Combine(_folder, "packing.txt")], entries.Select(entry => entry.Path));
        Assert.Null(entries[0].Size);
        Assert.Equal(11, entries[1].Size);
    }

    [Fact]
    public void List_HiddenOnlyWhenAsked()
    {
        string hidden = Path.Combine(_folder, ".hidden");
        File.WriteAllText(hidden, "x");
        File.SetAttributes(hidden, File.GetAttributes(hidden) | FileAttributes.Hidden);

        Assert.DoesNotContain(_files.List(_folder, false), entry => entry.Name == ".hidden");
        Assert.Contains(_files.List(_folder, true), entry => entry.Name == ".hidden" && entry.IsHidden);
    }

    [Fact]
    public void List_AFolderNotThere_Throws()
    {
        Assert.Throws<DirectoryNotFoundException>(() => _files.List(Path.Combine(_folder, "Beach"), false));
    }

    [Fact]
    public void Rename_FilesAndFolders_NeverOverAnother_ButCaseOnly()
    {
        Assert.Equal(
            Path.Combine(_folder, "list.txt"), _files.Rename(Path.Combine(_folder, "packing.txt"), "list.txt"));
        Assert.Equal(Path.Combine(_folder, "Beach"), _files.Rename(Path.Combine(_folder, "Lake"), "Beach"));
        Assert.Throws<IOException>(() => _files.Rename(Path.Combine(_folder, "list.txt"), "Beach"));

        _files.Rename(Path.Combine(_folder, "list.txt"), "List.txt");

        Assert.Contains(_files.List(_folder, false), entry => entry.Name == "List.txt");
    }

    [Fact]
    public void CreateFolderAndReadStart()
    {
        string created = _files.CreateFolder(_folder, "New folder");

        Assert.True(_files.FolderExists(created));
        Assert.Equal("Rain"u8.ToArray(), _files.ReadStart(Path.Combine(_folder, "packing.txt"), 4));
        Assert.Equal(11, _files.ReadStart(Path.Combine(_folder, "packing.txt"), 100).Length);
        Assert.Equal(11, _files.LengthOf(Path.Combine(_folder, "packing.txt")));
    }
}
