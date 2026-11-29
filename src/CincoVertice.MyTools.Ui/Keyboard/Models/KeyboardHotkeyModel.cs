namespace CincoVertice.MyTools.Ui.Keyboard.Models;

/// <summary>A line of hotkeys.cfg: the action, and the keys that run it.</summary>
/// <param name="Shortcut">As the file writes it: "Ctrl+Alt+S".</param>
/// <param name="VirtualKey">The key, as Windows numbers it.</param>
/// <param name="Argument">The value after the shortcut, for a script; null for none.</param>
public sealed record KeyboardHotkeyModel(
    string ActionName,
    string Shortcut,
    KeyboardModifiers Modifiers,
    int VirtualKey,
    string? Argument = null)
{
    /// <summary>The action, with its value when it has one: "PrTemplate (app1)".</summary>
    public string Title => Argument is null ? ActionName : $"{ActionName} ({Argument})";
}
