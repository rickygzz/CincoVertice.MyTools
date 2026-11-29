namespace CincoVertice.MyTools.Ui.Keyboard.Models;

/// <summary>A key in a keyboard layout: the virtual key it is, and what it types; null where nothing.</summary>
/// <param name="VirtualKey">What programs and hotkeys know it as, e.g. 0x41 for A; 0 when it has none.</param>
public sealed record KeyboardLayoutKeyModel(
    int VirtualKey,
    KeyboardTypedModel? Alone = null,
    KeyboardTypedModel? Shift = null,
    KeyboardTypedModel? AltGr = null,
    KeyboardTypedModel? ShiftAltGr = null);
