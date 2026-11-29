namespace CincoVertice.MyTools.Ui.Keyboard.Models;

/// <summary>The keys a shortcut holds with its key; Alt is either Alt, AltGr included.</summary>
[Flags]
public enum KeyboardModifiers
{
    None = 0,
    Ctrl = 1,
    Alt = 2,
    Shift = 4,
    Win = 8,
}
