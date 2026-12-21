using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class FileAddressTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "Trips"));

    [Fact]
    public void Resolve_FullRelativeQuotedAndEndingInASeparator()
    {
        string lake = Path.Combine(Root, "Lake");

        Assert.Equal(lake, FileAddress.Resolve(lake, Root));
        Assert.Equal(lake, FileAddress.Resolve($"  \"{lake}{Path.DirectorySeparatorChar}\" ", Root));
        Assert.Equal(lake, FileAddress.Resolve("Lake", Root));
        Assert.Equal(Root, FileAddress.Resolve("..", lake));
        Assert.Null(FileAddress.Resolve("  ", Root));
    }

    [Fact]
    public void Resolve_ExpandsVariables()
    {
        Environment.SetEnvironmentVariable("FILE_ADDRESS_TEST", Root);

        Assert.Equal(Path.Combine(Root, "Lake"), FileAddress.Resolve("%FILE_ADDRESS_TEST%/Lake", "x"));
    }

    [Fact]
    public void Resolve_ADriveAlone_IsItsRoot()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Assert.Equal(@"D:\", FileAddress.Resolve("d:", Root)?.ToUpperInvariant());
    }

    [Fact]
    public void ParentTitleSameAndInside()
    {
        string lake = Path.Combine(Root, "Lake");
        string root = Path.GetPathRoot(Root)!;

        Assert.Equal(Root, FileAddress.ParentOf(lake + Path.DirectorySeparatorChar));
        Assert.Null(FileAddress.ParentOf(root));
        Assert.Equal("Lake", FileAddress.TitleOf(lake));
        Assert.Equal(root, FileAddress.TitleOf(root));
        Assert.True(FileAddress.AreSame(lake.ToUpperInvariant(), lake + Path.DirectorySeparatorChar));
        Assert.True(FileAddress.IsInside(Path.Combine(lake, "Day 1"), Root));
        Assert.True(FileAddress.IsInside(lake, root));
        Assert.False(FileAddress.IsInside(Root + "2", Root));
    }
}
