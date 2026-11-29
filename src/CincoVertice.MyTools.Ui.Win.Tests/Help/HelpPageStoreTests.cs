using CincoVertice.MyTools.Ui.Win.Help.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Help;

public sealed class HelpPageStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "HelpPageStoreTests_" + Guid.NewGuid());
    private readonly string _guide;

    public HelpPageStoreTests()
    {
        _guide = Path.Combine(_root, "guide");
        Directory.CreateDirectory(Path.Combine(_guide, "images"));
        File.WriteAllBytes(Path.Combine(_guide, "images", "shot one.png"), [1, 2, 3]);
        File.WriteAllBytes(Path.Combine(_guide, "top.jpg"), [4]);
        File.WriteAllBytes(Path.Combine(_guide, "images", "notes.txt"), [5]);
        File.WriteAllBytes(Path.Combine(_root, "outside.png"), [6]);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Theory]
    [InlineData("images/shot one.png", new byte[] { 1, 2, 3 })]
    [InlineData("images/shot%20one.png", new byte[] { 1, 2, 3 })]
    [InlineData("./images/shot one.png#x", new byte[] { 1, 2, 3 })]
    [InlineData("top.jpg", new byte[] { 4 })]
    public void AnImageInTheGuidesFolder_IsRead(string link, byte[] expected)
    {
        // Act / Assert
        Assert.Equal(expected, new HelpPageStore(_guide).ReadImage(link));
    }

    [Theory]
    [InlineData("../outside.png")]
    [InlineData("images/../../outside.png")]
    [InlineData("https://example.com/a.png")]
    [InlineData(@"C:\Windows\a.png")]
    [InlineData("/images/shot one.png")]
    [InlineData("images/notes.txt")]
    [InlineData("images/none.png")]
    [InlineData("")]
    public void AnythingElse_IsNotRead(string link)
    {
        // Act / Assert: never a file outside the guide, nor one on the web
        Assert.Null(new HelpPageStore(_guide).ReadImage(link));
    }
}
