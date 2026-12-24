using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>The file explorer's tabs, favorites, recent folders and size, in config\fileexplorer.json.</summary>
public sealed class JsonFileExplorerSettingsStore : IFileExplorerSettingsStore
{
    public JsonFileExplorerSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public FileExplorerSettingsModel? Load()
    {
        if (JsonSettingsFile.Read<SettingsFile>(FilePath) is not SettingsFile file)
        {
            return null;
        }

        // A file written by hand may leave things out: those are skipped
        List<FilePaneSettingsModel> panes =
        [
            .. (file.Panes ?? [])
                .Where(pane => pane is not null)
                .Select(pane => PaneOf(pane!)),
        ];
        FileExplorerWindowModel? window = file.Width > 0 && file.Height > 0
            ? new FileExplorerWindowModel(file.Width, file.Height, file.Maximized)
            : null;

        return new FileExplorerSettingsModel(
            panes,
            Math.Clamp(file.ActivePane, 0, 1),
            file.TwoPanes,
            file.Preview,
            file.Hidden,
            file.Favorites?.Where(path => !string.IsNullOrWhiteSpace(path)).Select(path => path!).ToList(),
            window,
            file.Dark,
            file.Tree,
            file.Recent?.Where(path => !string.IsNullOrWhiteSpace(path)).Select(path => path!).ToList(),
            file.Zoom,
            Enum.TryParse(file.Icons, ignoreCase: true, out FileIconStyle icons) && Enum.IsDefined(icons)
                ? icons
                : FileIconStyle.Windows);
    }

    // Kept for this run only when it can't be written
    public void Save(FileExplorerSettingsModel settings) =>
        JsonSettingsFile.Write(
            FilePath,
            new SettingsFile(
                [.. settings.Panes.Select(pane => new PaneFile(
                    [.. pane.Tabs],
                    pane.Shown,
                    pane.Sorts?.Select(sort => (SortFile?)new SortFile(sort.Column.ToString(), sort.IsDescending)).ToList()))],
                settings.ActivePane,
                settings.IsTwoPanes,
                settings.IsPreviewShown,
                settings.ShowsHidden,
                settings.Favorites?.ToList<string?>(),
                settings.Window?.Width ?? 0,
                settings.Window?.Height ?? 0,
                settings.Window?.IsMaximized ?? false,
                settings.IsDark,
                settings.IsTreeShown,
                settings.RecentFolders?.ToList<string?>(),
                settings.Zoom,
                settings.Icons.ToString()));

    // Each tab with its sort before the blank ones are left out, which would shift them
    private static FilePaneSettingsModel PaneOf(PaneFile pane)
    {
        List<(string Folder, FileSortModel Sort)> tabs =
        [
            .. (pane.Tabs ?? [])
                .Select((tab, i) => (Folder: tab ?? string.Empty, Sort: SortOf(pane.Sorts?.ElementAtOrDefault(i))))
                .Where(tab => !string.IsNullOrWhiteSpace(tab.Folder)),
        ];

        return new FilePaneSettingsModel(
            [.. tabs.Select(tab => tab.Folder)],
            Math.Max(pane.Shown, 0),
            [.. tabs.Select(tab => tab.Sort)]);
    }

    private static FileSortModel SortOf(SortFile? sort) =>
        Enum.TryParse(sort?.Column, ignoreCase: true, out FileSortColumn column) && Enum.IsDefined(column)
            ? new FileSortModel(column, sort?.Descending ?? false)
            : FileSortModel.Default;

    private sealed record SettingsFile(
        List<PaneFile?>? Panes = null,
        int ActivePane = 0,
        bool TwoPanes = false,
        bool Preview = false,
        bool Hidden = false,
        List<string?>? Favorites = null,
        int Width = 0,
        int Height = 0,
        bool Maximized = false,
        bool? Dark = null,
        bool Tree = true,
        List<string?>? Recent = null,
        int Zoom = 100,

        // Its name, read by hand: a name mistyped would make the whole file unreadable as an enum
        string? Icons = null);

    private sealed record PaneFile(List<string?>? Tabs = null, int Shown = 0, List<SortFile?>? Sorts = null);

    // The column's name, read by hand as the icons'
    private sealed record SortFile(string? Column = null, bool Descending = false);
}
