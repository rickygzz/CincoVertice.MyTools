namespace CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;

/// <summary>Reads shortcuts as the hotkeys do, with the keyboard layout's keys.</summary>
public interface IShortcutChecker
{
    /// <returns>Why the text isn't a shortcut a hotkey can have; null when it is.</returns>
    string? ProblemOf(string shortcut);

    /// <returns>
    ///     The keys it is, the same however it's written ("Alt+Ctrl+s" and "Ctrl+Alt+S"); null when it isn't one.
    /// </returns>
    string? KeysOf(string shortcut);
}
