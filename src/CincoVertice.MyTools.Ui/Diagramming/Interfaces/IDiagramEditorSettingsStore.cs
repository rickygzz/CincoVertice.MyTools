using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Interfaces;

/// <summary>
///     Where the diagram editor keeps its settings.
/// </summary>
public interface IDiagramEditorSettingsStore
{
    /// <returns>The settings saved last; null when there are none that can be used.</returns>
    DiagramEditorSettingsModel? Load();

    /// <returns>
    ///     The defaults shipped with the app, which a new user starts with and Reset settings goes back to; without a
    ///     window size, recent files or recent colors, which are each user's own. Null when there are none that can
    ///     be used, for the editor's own (<see cref="DiagramEditorSettingsModel.Default"/>).
    /// </returns>
    DiagramEditorSettingsModel? LoadDefaults();

    void Save(DiagramEditorSettingsModel settings);
}
