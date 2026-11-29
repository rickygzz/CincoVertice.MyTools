namespace CincoVertice.MyTools.Ui.Keyboard.Models;

/// <summary>
///     A key where it is on a full keyboard, in key widths: a letter is 1 by 1. It's known by its scan code, the
///     key's place, which is the same in every layout; what it types or is called depends on the layout.
/// </summary>
/// <param name="ScanCode">As Windows numbers it; an extended key's has 0xE0 above it, Pause 0xE11D.</param>
/// <param name="Name">What it's called when it types nothing: "Tab", "Esc"; null for a key that types.</param>
/// <param name="VirtualKey">
///     Its virtual key when the layout can't say it, as a numeric keypad's digit, which the layout reads as Home or
///     End; 0 to ask the layout.
/// </param>
/// <param name="Modifier">The modifier it is: Ctrl, Alt, Shift or Win; None for any other key.</param>
public sealed record KeyboardKeyModel(
    int ScanCode,
    double X,
    double Y,
    double Width = 1,
    string? Name = null,
    double Height = 1,
    int VirtualKey = 0,
    KeyboardModifiers Modifier = KeyboardModifiers.None);
