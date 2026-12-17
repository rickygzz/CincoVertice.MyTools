using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.Notes.Interfaces;
using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>The notes window's tabs and size, in config\notes.json.</summary>
public sealed class JsonFileNotesSettingsStore : INotesSettingsStore
{
    public JsonFileNotesSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public NotesSettingsModel? Load()
    {
        if (JsonSettingsFile.Read<SettingsFile>(FilePath) is not SettingsFile file)
        {
            return null;
        }

        // A file written by hand may leave things out: those are skipped
        List<NoteTabSettingsModel> tabs =
        [
            .. (file.Tabs ?? [])
                .Where(tab => !string.IsNullOrWhiteSpace(tab?.Path))
                .Select(tab => new NoteTabSettingsModel(tab!.Path!, Math.Max(tab.Caret, 0))),
        ];
        NotesWindowModel? window = file.Width > 0 && file.Height > 0
            ? new NotesWindowModel(file.Width, file.Height, file.Maximized)
            : null;

        return new NotesSettingsModel(
            tabs, Math.Max(file.Shown, 0), window, file.Dark, file.Preview, file.LineNumbers ?? true,
            file.WordWrap ?? true, file.PreviewOnly, file.Zoom ?? NoteZoom.Default,
            file.RecentEmojis?.Where(emoji => !string.IsNullOrEmpty(emoji)).Select(emoji => emoji!).ToList());
    }

    // Kept for this run only when it can't be written: the notes themselves are in their own files
    public void Save(NotesSettingsModel settings) =>
        JsonSettingsFile.Write(
            FilePath,
            new SettingsFile(
                [.. settings.Tabs.Select(tab => new TabFile(tab.Path, tab.Caret))],
                settings.Shown,
                settings.Window?.Width ?? 0,
                settings.Window?.Height ?? 0,
                settings.Window?.IsMaximized ?? false,
                settings.IsDark,
                settings.IsPreviewShown,
                settings.ShowLineNumbers,
                settings.WrapsLines,
                settings.IsPreviewOnly,
                settings.Zoom,
                settings.RecentEmojis?.ToList<string?>()));

    private sealed record SettingsFile(
        List<TabFile?>? Tabs = null,
        int Shown = 0,
        int Width = 0,
        int Height = 0,
        bool Maximized = false,
        bool? Dark = null,
        bool Preview = false,
        bool? LineNumbers = null,
        bool? WordWrap = null,
        bool PreviewOnly = false,
        int? Zoom = null,
        List<string?>? RecentEmojis = null);

    private sealed record TabFile(string? Path = null, int Caret = 0);
}
