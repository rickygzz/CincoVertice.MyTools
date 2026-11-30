using CincoVertice.MyTools.Ui.Win.HotkeyEditor.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;

namespace CincoVertice.MyTools.Ui.Win.HotkeyEditor.Actions;

/// <summary>
///     Opens the hotkeys window: every action with its shortcut, to assign one by pressing it or remove it. EditHotkeys
///     still opens hotkeys.cfg as text.
/// </summary>
public sealed class OpenHotkeyEditorAction : IAppAction
{
    private readonly HotkeyEditorWindowService _window;

    public OpenHotkeyEditorAction(HotkeyEditorWindowService window)
    {
        _window = window;
    }

    public string Name => "OpenHotkeyEditor";

    public string? DefaultShortcut => null;

    public Task ExecuteAsync()
    {
        _window.Open();

        return Task.CompletedTask;
    }
}
