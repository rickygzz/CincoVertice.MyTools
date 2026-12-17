namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>
///     What the notes window brings back when it opens: its tabs, in order, the one shown, and its size; null for the
///     size it opens at the first time; dark or light, null for Windows' mode until the user chooses; whether the preview and the line numbers are shown, whether long lines wrap, and whether the preview takes the whole window; the zoom, in percent; the emoji inserted last, most recent first.
/// </summary>
public sealed record NotesSettingsModel(
    IReadOnlyList<NoteTabSettingsModel> Tabs,
    int Shown,
    NotesWindowModel? Window = null,
    bool? IsDark = null,
    bool IsPreviewShown = false,
    bool ShowLineNumbers = true,
    bool WrapsLines = true,
    bool IsPreviewOnly = false,
    int Zoom = 100,
    IReadOnlyList<string>? RecentEmojis = null);
