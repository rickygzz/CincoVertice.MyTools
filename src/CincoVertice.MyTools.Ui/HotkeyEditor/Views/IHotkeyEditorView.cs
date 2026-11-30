using CincoVertice.MyTools.Ui.HotkeyEditor.Models;

namespace CincoVertice.MyTools.Ui.HotkeyEditor.Views;

/// <summary>
///     The hotkeys window: every action with its shortcut, buttons to assign one by pressing it and to remove it, and a
///     line saying what happened.
/// </summary>
public interface IHotkeyEditorView
{
    /// <summary>The user wants to press a new shortcut for the row.</summary>
    event EventHandler<HotkeyRowModel>? AssignRequested;

    event EventHandler<HotkeyRowModel>? RemoveRequested;

    /// <summary>While waiting for one, a shortcut was pressed: as hotkeys.cfg writes it, e.g. "Ctrl+Alt+S".</summary>
    event EventHandler<string>? ShortcutPressed;

    /// <summary>Esc, or the window left, while waiting for a shortcut.</summary>
    event EventHandler? CaptureCancelled;

    /// <summary>The user wants hotkeys.cfg itself, in the config editor.</summary>
    event EventHandler? EditAsTextRequested;

    /// <summary>The window came to the front: hotkeys.cfg may have changed meanwhile.</summary>
    event EventHandler? RefreshNeeded;

    /// <summary>The user asks for the other colors, dark or light.</summary>
    event EventHandler? ThemeToggled;

    /// <summary>Whether it's shown dark: as Windows' mode when it opened, until <see cref="ShowTheme"/>.</summary>
    bool IsDark { get; }

    void ShowTheme(bool isDark);

    /// <param name="selected">The row to select; null to keep the one selected, as far as it's still there.</param>
    void ShowRows(IReadOnlyList<HotkeyRowModel> rows, HotkeyRowModel? selected = null);

    /// <summary>Waits for a shortcut for the row, saying so; null to stop waiting.</summary>
    void ShowCapturing(HotkeyRowModel? row);

    void ShowStatus(string text, bool isProblem = false);

    /// <returns>Whether to take the shortcut from the action that has it.</returns>
    bool AskReplace(string shortcut, string otherAction);
}
