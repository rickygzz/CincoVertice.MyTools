using CincoVertice.MyTools.Ui.Keyboard.Models;
using CincoVertice.MyTools.Ui.Keyboard.Views;

namespace CincoVertice.MyTools.Ui.Tests.Keyboard;

/// <summary>Keeps what the presenter shows, and raises the view's events.</summary>
public sealed class FakeKeyboardView : IKeyboardView
{
    public event EventHandler<KeyboardViewKind>? ViewChosen;

    public event EventHandler<KeyboardModifiers>? ModifiersChosen;

    public event EventHandler<int>? KeyClicked;

    public event EventHandler? RefreshNeeded;

    public IReadOnlyList<KeyCapModel> Keys { get; private set; } = [];

    public KeyboardViewKind? View { get; private set; }

    public (KeyboardModifiers Modifiers, bool IsEnabled) Modifiers { get; private set; }

    public string LayoutName { get; private set; } = string.Empty;

    public string Details { get; private set; } = string.Empty;

    public KeyCapModel Key(int scanCode) => Keys.Single(key => key.ScanCode == scanCode);

    public void ShowKeys(IReadOnlyList<KeyCapModel> keys, double width, double height) => Keys = keys;

    public void ShowView(KeyboardViewKind view) => View = view;

    public void ShowModifiers(KeyboardModifiers modifiers, bool isEnabled) => Modifiers = (modifiers, isEnabled);

    public void ShowLayoutName(string name) => LayoutName = name;

    public void ShowDetails(string text) => Details = text;

    public void Choose(KeyboardViewKind view) => ViewChosen?.Invoke(this, view);

    public void Hold(KeyboardModifiers modifiers) => ModifiersChosen?.Invoke(this, modifiers);

    public void Click(int scanCode) => KeyClicked?.Invoke(this, scanCode);

    public void Refresh() => RefreshNeeded?.Invoke(this, EventArgs.Empty);
}
