using System.Drawing;
using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.Help.Interfaces;
using CincoVertice.MyTools.Ui.Help.Models;

namespace CincoVertice.MyTools.Ui.Help.Services;

/// <summary>
///     The help window's settings in a JSON file, read when it opens and written when it closes. A missing or broken
///     file gives no settings, so the window opens as at first.
/// </summary>
public sealed class JsonFileHelpSettingsStore : IHelpSettingsStore
{
    public JsonFileHelpSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public HelpSettingsModel? Load()
    {
        if (JsonSettingsFile.Read<SettingsFile>(FilePath) is not SettingsFile file)
        {
            return null;
        }

        Rectangle? bounds = file.Width > 0 && file.Height > 0
            ? new Rectangle(file.Left, file.Top, file.Width, file.Height)
            : null;

        return new HelpSettingsModel(file.Page, bounds, file.Maximized, file.Dark);
    }

    // When it can't be written, the window opens as at first next time, rather than not closing
    public void Save(HelpSettingsModel settings)
    {
        Rectangle bounds = settings.Bounds ?? Rectangle.Empty;

        JsonSettingsFile.Write(
            FilePath,
            new SettingsFile(
                settings.Page,
                bounds.Left,
                bounds.Top,
                bounds.Width,
                bounds.Height,
                settings.IsMaximized,
                settings.IsDark));
    }

    private sealed record SettingsFile(
        string? Page,
        int Left,
        int Top,
        int Width,
        int Height,
        bool Maximized,
        bool? Dark = null);
}
