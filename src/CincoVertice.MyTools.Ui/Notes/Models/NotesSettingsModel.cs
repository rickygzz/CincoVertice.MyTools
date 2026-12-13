namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>
///     What the notes window brings back when it opens: its tabs, in order, the one shown, and its size; null for the
///     size it opens at the first time; dark or light, null for Windows' mode until the user chooses; and whether the preview is shown.
/// </summary>
public sealed record NotesSettingsModel(
    IReadOnlyList<NoteTabSettingsModel> Tabs,
    int Shown,
    NotesWindowModel? Window = null,
    bool? IsDark = null,
    bool IsPreviewShown = false);
