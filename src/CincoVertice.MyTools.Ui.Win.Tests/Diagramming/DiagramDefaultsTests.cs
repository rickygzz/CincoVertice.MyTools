using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using CincoVertice.MyTools.Ui.Win.Diagramming.Actions;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Diagramming;

public sealed class DiagramDefaultsTests
{
    [Fact]
    public void TheDefaultsShipped_AreNextToTheExe_AndCanBeRead()
    {
        // Arrange: as the app reads them, with no settings of the user's own
        var store = new JsonFileDiagramEditorSettingsStore(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "diagrameditor.json"),
            OpenDiagramEditorAction.DefaultsFilePath);

        // Act
        DiagramEditorSettingsModel? defaults = store.LoadDefaults();

        // Assert: a file edited for a release that can't be read would silently fall back to the editor's own
        Assert.True(File.Exists(OpenDiagramEditorAction.DefaultsFilePath));
        Assert.NotNull(defaults);
        Assert.Equal(DiagramStyleModel.DefaultFontFamily, defaults.Style.FontFamily);
        Assert.True(Enum.IsDefined(defaults.Routing) && Enum.IsDefined(defaults.Heads));
    }
}
