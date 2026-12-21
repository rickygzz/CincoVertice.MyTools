using System.Text;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class FilePreviewsTests
{
    [Theory]
    [InlineData("photo.JPG", FilePreviewKind.Image)]
    [InlineData("notes.md", FilePreviewKind.Markdown)]
    [InlineData("plan.json", FilePreviewKind.Text)]
    [InlineData("route.txt", FilePreviewKind.Text)]
    [InlineData("booking.pdf", null)]
    [InlineData("README", null)]
    public void KindOf_ByExtension(string path, FilePreviewKind? expected)
    {
        Assert.Equal(expected, FilePreviews.KindOf(path));
    }

    [Theory]
    [InlineData("plan.json", "json")]
    [InlineData("Setup.PS1", "powershell")]
    [InlineData("route.txt", null)]
    public void LanguageOf_NamesItsColoring(string path, string? expected)
    {
        Assert.Equal(expected, FilePreviews.LanguageOf(path));
    }

    [Fact]
    public void IsText_NoZeros_FewControls_OrAMark()
    {
        Assert.True(FilePreviews.IsText("Rain jacket\r\n\tBoots"u8));
        Assert.False(FilePreviews.IsText([0x25, 0x50, 0x00, 0x46]));
        Assert.False(FilePreviews.IsText([0x01, 0x02, 0x41]));
        Assert.True(FilePreviews.IsText([0xFF, 0xFE, 0x41, 0x00]));
    }

    [Fact]
    public void Decode_ByItsMark_LeavingOutACharacterCut()
    {
        byte[] utf8 = Encoding.UTF8.GetBytes("Café ☀");

        Assert.Equal("Café ", FilePreviews.Decode(utf8[..^1]));
        byte[] utf16 = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Lake")];

        Assert.Equal("Lake", FilePreviews.Decode(utf16));
    }
}
