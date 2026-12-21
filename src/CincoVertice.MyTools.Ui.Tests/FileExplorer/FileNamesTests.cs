using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class FileNamesTests
{
    [Theory]
    [InlineData("packing.txt", null)]
    [InlineData("", "A name can't be empty.")]
    [InlineData("a?b", @"A name can't have any of these: \ / : * ? "" < > |")]
    [InlineData("notes.", "A name can't end with a dot or a space.")]
    [InlineData("nul", "nul is a name Windows keeps for itself.")]
    [InlineData("LPT1.log", "LPT1 is a name Windows keeps for itself.")]
    [InlineData("CONSOLE.txt", null)]
    public void ProblemOf_SaysWhyANameCantBe(string name, string? expected)
    {
        Assert.Equal(expected, FileNames.ProblemOf(name));
    }

    [Fact]
    public void NewFolderName_TakesTheFirstFree()
    {
        Assert.Equal("New folder", FileNames.NewFolderName(["Lake"]));
        Assert.Equal("New folder (3)", FileNames.NewFolderName(["new folder", "New folder (2)"]));
    }
}
