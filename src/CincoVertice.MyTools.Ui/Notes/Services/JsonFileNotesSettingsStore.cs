using System.Text.Json;
using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.Notes.Interfaces;
using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>The notes window's tabs and size, in config\notes.json.</summary>
public sealed class JsonFileNotesSettingsStore : INotesSettingsStore
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public JsonFileNotesSettingsStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public NotesSettingsModel? Load()
    {
        try
        {
            if (!File.Exists(FilePath)
                || JsonSerializer.Deserialize<SettingsFile>(File.ReadAllText(FilePath), _options) is not SettingsFile file)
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
                file.WordWrap ?? true, file.PreviewOnly);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Save(NotesSettingsModel settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var file = new SettingsFile(
                [.. settings.Tabs.Select(tab => new TabFile(tab.Path, tab.Caret))],
                settings.Shown,
                settings.Window?.Width ?? 0,
                settings.Window?.Height ?? 0,
                settings.Window?.IsMaximized ?? false,
                settings.IsDark,
                settings.IsPreviewShown,
                settings.ShowLineNumbers,
                settings.WrapsLines,
                settings.IsPreviewOnly);
            AtomicFile.WriteAllText(FilePath, JsonSerializer.Serialize(file, _options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Kept for this run only: the notes themselves are in their own files
        }
    }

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
        bool PreviewOnly = false);

    private sealed record TabFile(string? Path = null, int Caret = 0);
}
