namespace CincoVertice.MyTools.Ui.Keyboard.Models;

/// <summary>How a key is drawn, besides its texts; several can go together.</summary>
[Flags]
public enum KeyCapState
{
    None = 0,

    /// <summary>A modifier the hotkeys shown hold.</summary>
    Held = 1,

    /// <summary>Runs an action with the modifiers shown.</summary>
    Bound = 2,

    /// <summary>Runs an action with other modifiers.</summary>
    BoundOtherwise = 4,

    /// <summary>With Ctrl+Alt shown: the layout types a character on it with AltGr, which Ctrl+Alt is too.</summary>
    TypesWithAltGr = 8,

    /// <summary>The key clicked last, whose details are shown.</summary>
    Chosen = 16,
}
