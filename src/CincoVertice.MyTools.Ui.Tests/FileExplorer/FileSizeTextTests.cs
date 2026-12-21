using System.Globalization;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class FileSizeTextTests
{
    [Theory]
    [InlineData(0, "0 bytes")]
    [InlineData(1, "1 byte")]
    [InlineData(1023, "1,023 bytes")]
    [InlineData(1024, "1 KB")]
    [InlineData(1280, "1.25 KB")]
    [InlineData(12_800, "12.5 KB")]
    [InlineData(5_000_000, "4.77 MB")]
    [InlineData(500L * 1024 * 1024, "500 MB")]
    [InlineData(3L * 1024 * 1024 * 1024 * 1024 * 1024, "3,072 TB")]
    public void Of_ShowsThreeFigures(long bytes, string expected)
    {
        Assert.Equal(expected, FileSizeText.Of(bytes, CultureInfo.InvariantCulture));
    }
}
