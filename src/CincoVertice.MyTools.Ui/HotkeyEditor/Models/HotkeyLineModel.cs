namespace CincoVertice.MyTools.Ui.HotkeyEditor.Models;

/// <summary>A line of hotkeys.cfg that binds an action, on or commented out with #.</summary>
/// <param name="Index">Which line of the file, from 0.</param>
/// <param name="Name">The action, as the line spells it.</param>
/// <param name="Shortcut">As written, as "Ctrl+Alt+S"; empty when it has none, as "# EditZones = Ctrl+Alt+".</param>
/// <param name="Argument">The value after the shortcut, for a script; null for none.</param>
/// <param name="Comment">What comes after the value, from its #, e.g. " # for work"; empty for none.</param>
public sealed record HotkeyLineModel(
    int Index,
    bool IsCommented,
    string Indent,
    string Name,
    string Shortcut,
    string? Argument,
    string Comment);
