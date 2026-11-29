using CincoVertice.MyTools.Ui.Win.Keyboard.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;

namespace CincoVertice.MyTools.Ui.Win.Keyboard.Actions;

/// <summary>
///     Shows the keyboard window: the hotkeys on a drawn keyboard, or what the keyboard layout types. No default
///     shortcut: Ctrl+Alt and a letter is AltGr on many layouts, which the window itself shows.
/// </summary>
public sealed class ShowKeyboardAction : IAppAction
{
    private readonly KeyboardWindowService _window;

    public ShowKeyboardAction(KeyboardWindowService window)
    {
        _window = window;
    }

    public string Name => "ShowKeyboard";

    public string? DefaultShortcut => null;

    public Task ExecuteAsync()
    {
        _window.Open();

        return Task.CompletedTask;
    }
}
