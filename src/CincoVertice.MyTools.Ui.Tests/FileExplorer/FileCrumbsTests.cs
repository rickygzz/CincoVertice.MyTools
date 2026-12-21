using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class FileCrumbsTests
{
    [Fact]
    public void Of_GivesEachFolderFromTheRootDown()
    {
        string root = Path.GetPathRoot(Path.GetTempPath())!;
        string trips = Path.Combine(root, "Trips");
        string lake = Path.Combine(trips, "Lake");

        Assert.Equal(
            [
                new FileCrumbModel(Drive(root), root),
                new FileCrumbModel("Trips", trips),
                new FileCrumbModel("Lake", lake),
            ],
            FileCrumbs.Of(lake));
        Assert.Empty(FileCrumbs.Of(string.Empty));
    }

    private static string Drive(string root) =>
        root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) is { Length: > 0 } drive
            ? drive
            : root;

    [Fact]
    public void Of_ADrive_IsItsLetter()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Assert.Equal([new FileCrumbModel("D:", @"D:\")], FileCrumbs.Of(@"D:\"));
    }

    [Theory]
    [InlineData(new[] { 30, 50, 60, 40 }, 500, 0)]
    [InlineData(new[] { 30, 50, 60, 40 }, 100, 2)]
    [InlineData(new[] { 30, 50, 60, 40 }, 150, 1)]
    [InlineData(new[] { 30, 50, 60, 40 }, 10, 3)]
    [InlineData(new int[0], 100, 0)]
    public void FirstShown_KeepsTheLastOnesThatFit(int[] widths, int available, int expected)
    {
        Assert.Equal(expected, FileCrumbs.FirstShown(widths, available));
    }
}
