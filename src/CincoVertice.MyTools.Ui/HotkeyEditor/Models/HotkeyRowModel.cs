namespace CincoVertice.MyTools.Ui.HotkeyEditor.Models;

/// <summary>A row of the hotkeys window: an action, with a value for a script that has one, and its shortcut.</summary>
/// <param name="Argument">The value after the shortcut: app1 in "PrTemplate = Ctrl+Alt+1, app1"; null for none.</param>
/// <param name="Shortcut">As hotkeys.cfg writes it; null when the action has none.</param>
/// <param name="Problem">Why the shortcut doesn't work, as written; null when it does, or there's none.</param>
/// <param name="Category">Which list it's in.</param>
public sealed record HotkeyRowModel(
    string ActionName,
    string? Argument,
    string? Shortcut,
    string Description,
    string? DefaultShortcut,
    string? Problem = null,
    HotkeyCategory Category = HotkeyCategory.Actions);
