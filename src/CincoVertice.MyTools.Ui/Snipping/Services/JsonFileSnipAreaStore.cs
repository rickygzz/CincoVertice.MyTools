using System.Drawing;
using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.Snipping.Interfaces;

namespace CincoVertice.MyTools.Ui.Snipping.Services;

/// <summary>
///     The area snipped last in a JSON file, { "lastArea": { "x": 100, "y": 80, "width": 640, "height": 360 } },
///     in physical screen pixels. Its own file, not the snip editor's: an open editor saves its settings from what it
///     read, and would put back an older area. A missing or broken file, or an area without a size, gives none.
/// </summary>
public sealed class JsonFileSnipAreaStore : ISnipAreaStore
{
    public JsonFileSnipAreaStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public Rectangle? Load() =>
        JsonSettingsFile.Read<AreaFile>(FilePath)?.LastArea is { Width: > 0, Height: > 0 } area
            ? new Rectangle(area.X, area.Y, area.Width, area.Height)
            : null;

    // Losing the area is better than losing the snip
    public void Save(Rectangle area) =>
        JsonSettingsFile.Write(FilePath, new AreaFile(new RectangleFile(area.X, area.Y, area.Width, area.Height)));

    private sealed record AreaFile(RectangleFile? LastArea);

    private sealed record RectangleFile(int X, int Y, int Width, int Height);
}
