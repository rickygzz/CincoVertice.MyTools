using System.Windows.Forms;
using CincoVertice.MyTools.Ui.Help.Interfaces;
using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Win.Help.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Help;

public sealed class HelpWindowServiceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "HelpWindowServiceTests_" + Guid.NewGuid());
    private readonly AppIconService _appIcon = new();
    private readonly HelpWindowService _service;

    public HelpWindowServiceTests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "README.md"), "# Contents\n\nThe guide.");
        _service = new HelpWindowService(new HelpPageStore(_folder), new NoSettings(), _appIcon);
    }

    public void Dispose()
    {
        _service.Window?.Close();
        _appIcon.Dispose();

        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Open_FromAWindowAlwaysOnTop_IsOnTopToo_AndNotOnceOpenedFromElsewhere()
    {
        // Arrange: as the snip editor with Always on top
        using var opener = new Form { TopMost = true };

        // Act
        _service.Open("README.md", opener);

        // Assert: not hidden behind it
        Assert.True(_service.Window!.TopMost);

        // And from the tray, a window like any other
        _service.Open();
        Assert.False(_service.Window!.TopMost);
    }

    [Fact]
    public void Open_FromAWindowLikeAnyOther_IsntOnTop()
    {
        // Arrange
        using var opener = new Form();

        // Act
        _service.Open("README.md", opener);

        // Assert
        Assert.False(_service.Window!.TopMost);
    }

    private sealed class NoSettings : IHelpSettingsStore
    {
        public HelpSettingsModel? Load() => null;

        public void Save(HelpSettingsModel settings)
        {
        }
    }
}
