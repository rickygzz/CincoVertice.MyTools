using CincoVertice.Common.WinApi.Hotkey;
using CincoVertice.Common.WinApi.Libs.Enums;
using CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;

namespace CincoVertice.MyTools.Ui.Win.HotkeyEditor.Services;

/// <summary>Shortcuts as the hotkeys read them (<see cref="HotkeyParser"/>), with the keyboard layout's keys.</summary>
public sealed class HotkeyShortcutChecker : IShortcutChecker
{
    private readonly Func<char, short>? _keyScan;

    /// <param name="keyScan">Like VkKeyScan, for tests; the layout's when null.</param>
    public HotkeyShortcutChecker(Func<char, short>? keyScan = null)
    {
        _keyScan = keyScan;
    }

    public string? ProblemOf(string shortcut) => TryParse(shortcut, out _, out _, out string error) ? null : error;

    public string? KeysOf(string shortcut) =>
        TryParse(shortcut, out FSModifiers modifiers, out KeyCode key, out _) ? $"{(int)modifiers}:{(int)key}" : null;

    private bool TryParse(string shortcut, out FSModifiers modifiers, out KeyCode key, out string error) =>
        _keyScan is null
            ? HotkeyParser.TryParse(shortcut, out modifiers, out key, out error)
            : HotkeyParser.TryParse(shortcut, _keyScan, out modifiers, out key, out error);
}
