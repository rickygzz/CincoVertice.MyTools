using CincoVertice.MyTools.Ui.Keyboard.Models;

namespace CincoVertice.MyTools.Ui.Keyboard.Views;

/// <summary>
///     The keyboard window: a drawn keyboard with the hotkeys on its keys, or what the layout types on them; buttons
///     to choose which, and the modifiers of the hotkeys shown; and the details of the key clicked.
/// </summary>
public interface IKeyboardView
{
    event EventHandler<KeyboardViewKind>? ViewChosen;

    /// <summary>The modifier buttons changed: the ones down now.</summary>
    event EventHandler<KeyboardModifiers>? ModifiersChosen;

    /// <summary>A key was clicked: its scan code.</summary>
    event EventHandler<int>? KeyClicked;

    /// <summary>The window came to the front, or its keyboard layout changed: what it shows may be old.</summary>
    event EventHandler? RefreshNeeded;

    /// <param name="width">How wide the whole keyboard is, in key widths.</param>
    void ShowKeys(IReadOnlyList<KeyCapModel> keys, double width, double height);

    void ShowView(KeyboardViewKind view);

    /// <summary>Sets the modifier buttons; they work only for the hotkeys.</summary>
    void ShowModifiers(KeyboardModifiers modifiers, bool isEnabled);

    /// <summary>The layout's name, e.g. "Latin American".</summary>
    void ShowLayoutName(string name);

    /// <summary>What the key clicked does, or a hint when none was.</summary>
    void ShowDetails(string text);
}
