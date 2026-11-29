namespace CincoVertice.MyTools.Ui.Keyboard.Models;

/// <summary>A keyboard layout, as Windows has it: its name, and each key's virtual key and characters.</summary>
/// <param name="Name">As Windows' language list writes it, e.g. "Latin American (Spanish (Mexico))".</param>
/// <param name="Keys">By scan code; a key the layout doesn't know isn't here.</param>
public sealed record KeyboardLayoutModel(string Name, IReadOnlyDictionary<int, KeyboardLayoutKeyModel> Keys)
{
    /// <summary>The key between left Shift and Z, which only ISO keyboards have (Europe, Latin America).</summary>
    public const int IsoKey = 0x56;

    /// <summary>Whether the layout types something on that key, so the keyboard is drawn with it.</summary>
    public bool IsIso => Keys.TryGetValue(IsoKey, out KeyboardLayoutKeyModel? key) && key.Alone is not null;

    /// <summary>Whether any key types something with AltGr: then the right Alt is AltGr, and Ctrl+Alt types.</summary>
    public bool HasAltGr => Keys.Values.Any(key => key.AltGr is not null || key.ShiftAltGr is not null);
}
