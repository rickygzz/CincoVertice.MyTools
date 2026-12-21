using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class FileSorterTests
{
    private static readonly DateTime Day = new(2026, 6, 12);

    private static readonly FileEntryModel[] Entries =
    [
        new("route.txt", "route.txt", IsFolder: false, 300, Day.AddDays(2)),
        new("Lake", "Lake", IsFolder: true, null, Day.AddDays(5)),
        new("map 10.png", "map 10.png", IsFolder: false, 100, Day),
        new("map 2.png", "map 2.png", IsFolder: false, 200, Day.AddDays(1)),
        new("Camp", "Camp", IsFolder: true, null, Day),
    ];

    [Fact]
    public void ByName_FoldersFirst_NumbersByValue()
    {
        Assert.Equal(["Camp", "Lake", "map 2.png", "map 10.png", "route.txt"], NamesOf(FileSortModel.Default));
    }

    [Fact]
    public void Descending_TurnsFoldersAndFilesAround_FoldersStillFirst()
    {
        Assert.Equal(
            ["Lake", "Camp", "route.txt", "map 10.png", "map 2.png"],
            NamesOf(new FileSortModel(FileSortColumn.Name, IsDescending: true)));
    }

    [Fact]
    public void ByModifiedSizeAndType()
    {
        Assert.Equal(
            ["Camp", "Lake", "map 10.png", "map 2.png", "route.txt"],
            NamesOf(new FileSortModel(FileSortColumn.Modified)));
        Assert.Equal(
            ["Camp", "Lake", "map 10.png", "map 2.png", "route.txt"], NamesOf(new FileSortModel(FileSortColumn.Size)));
        Assert.Equal(
            ["Camp", "Lake", "map 2.png", "map 10.png", "route.txt"], NamesOf(new FileSortModel(FileSortColumn.Type)));
    }

    private static string[] NamesOf(FileSortModel sort) =>
        [.. FileSorter.Sorted(Entries, sort).Select(entry => entry.Name)];
}
