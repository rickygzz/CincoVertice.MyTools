namespace CincoVertice.MyTools.Ui.Keyboard.Models;

/// <summary>What the keyboard window shows on each key.</summary>
public enum KeyboardViewKind
{
    /// <summary>The My Tools actions each key runs, with the modifiers chosen.</summary>
    Hotkeys,

    /// <summary>What each key types in the keyboard layout: alone, with Shift, with AltGr, with both.</summary>
    Characters,
}
