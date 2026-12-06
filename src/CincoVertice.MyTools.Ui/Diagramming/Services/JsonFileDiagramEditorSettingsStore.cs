using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;
using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.ColorPicker.Services;
using CincoVertice.MyTools.Ui.Diagramming.Interfaces;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     The diagram editor's settings in a JSON file, read when an editor opens and written on every change. A missing
///     or broken file gives no settings, so the editor starts with its defaults: those of a defaults file in the same
///     form, shipped with the app outside config (so an update replaces it and never the user's settings), else its own.
/// </summary>
public sealed class JsonFileDiagramEditorSettingsStore : IDiagramEditorSettingsStore
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <param name="filePath">The user's settings, written on every change.</param>
    /// <param name="defaultsPath">The defaults shipped with the app, only read; null for none.</param>
    public JsonFileDiagramEditorSettingsStore(string filePath, string? defaultsPath = null)
    {
        FilePath = Path.GetFullPath(filePath);
        DefaultsPath = defaultsPath is null ? null : Path.GetFullPath(defaultsPath);
    }

    public string FilePath { get; }

    public string? DefaultsPath { get; }

    public DiagramEditorSettingsModel? Load() => Read(FilePath);

    public DiagramEditorSettingsModel? LoadDefaults() =>
        DefaultsPath is not null && Read(DefaultsPath) is { } defaults
            ? defaults with { Window = null, RecentColors = null, RecentFiles = null }
            : null;

    private static DiagramEditorSettingsModel? Read(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            var file = JsonSerializer.Deserialize<SettingsFile>(File.ReadAllText(path), _options);

            if (file?.Style is null)
            {
                return null;
            }

            return new DiagramEditorSettingsModel(
                DiagramJson.ToStyle(file.Style),
                file.Routing,
                file.Heads,
                file.PropertiesPanel,
                file.Window is { } window
                    ? new DiagramWindowSizeModel(new Size(window.Width, window.Height), window.Maximized)
                    : null,
                file.ImagesPanel,
                file.LayersPanel,
                file.Theme,
                file.RecentColors?.Select(ParseColor).OfType<Color>().ToList(),
                file.RecentFiles?.Where(path => !string.IsNullOrWhiteSpace(path)).ToList());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Save(DiagramEditorSettingsModel settings)
    {
        DiagramWindowSizeModel? window = settings.Window;
        var file = new SettingsFile(
            DiagramJson.StyleFile.From(settings.Style),
            settings.Routing,
            settings.Heads,
            settings.IsPropertiesPanelVisible,
            window is null ? null : new WindowFile(window.Size.Width, window.Size.Height, window.IsMaximized),
            settings.IsImagesPanelVisible,
            settings.IsLayersPanelVisible,
            settings.Theme,
            settings.RecentColors?.Select(ColorText.Hex).ToList(),
            settings.RecentFiles?.ToList());

        try
        {
            // A new file first, then it replaces the old one, so a failure never leaves half a file
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            AtomicFile.WriteAllText(FilePath, JsonSerializer.Serialize(file, _options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Losing the settings is better than stopping the editor, e.g. when another editor is saving them too
        }
    }

    private sealed record SettingsFile(
        DiagramJson.StyleFile? Style,
        DiagramRouting Routing,
        DiagramArrowHeads Heads,
        bool PropertiesPanel = true,
        WindowFile? Window = null,
        bool ImagesPanel = true,
        bool LayersPanel = false,
        string? Theme = null,
        List<string>? RecentColors = null,
        List<string>? RecentFiles = null);

    private static Color? ParseColor(string? text) => ColorText.TryParseHex(text, out Color color) ? color : null;

    private sealed record WindowFile(int Width, int Height, bool Maximized);
}
