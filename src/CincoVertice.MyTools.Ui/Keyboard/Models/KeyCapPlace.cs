namespace CincoVertice.MyTools.Ui.Keyboard.Models;

/// <summary>Where a text goes on a key, as on a printed key cap.</summary>
public enum KeyCapPlace
{
    /// <summary>The key's name or character, large, at the top left.</summary>
    Label,

    /// <summary>Small, along the bottom: the actions a hotkey runs, one a line.</summary>
    Note,

    /// <summary>With Shift: top left.</summary>
    Shift,

    /// <summary>Alone: bottom left.</summary>
    Alone,

    /// <summary>With Shift and AltGr: top right.</summary>
    ShiftAltGr,

    /// <summary>With AltGr: bottom right.</summary>
    AltGr,
}
