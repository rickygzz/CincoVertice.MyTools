namespace CincoVertice.MyTools.Ui.HotkeyEditor.Models;

/// <summary>An action that can have a hotkey: built in, or a script.</summary>
/// <param name="Description">What it does, in a sentence.</param>
/// <param name="DefaultShortcut">The shortcut a new hotkeys.cfg gives it; null for none.</param>
/// <param name="Category">Which list of the hotkeys window it's in.</param>
public sealed record HotkeyActionModel(
    string Name,
    string Description,
    string? DefaultShortcut = null,
    HotkeyCategory Category = HotkeyCategory.Actions);
