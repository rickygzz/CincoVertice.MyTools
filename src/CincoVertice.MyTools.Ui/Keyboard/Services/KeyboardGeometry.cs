using CincoVertice.MyTools.Ui.Keyboard.Models;

namespace CincoVertice.MyTools.Ui.Keyboard.Services;

/// <summary>
///     Where the keys of a full keyboard are: the function row, the typing keys, the keys to move around and the
///     numeric keypad, in key widths. An ISO keyboard (Europe, Latin America) has a key between left Shift and Z, a
///     tall Enter and the key left of it on the row of A; an ANSI one (US) a wide Shift, a wide Enter and \ above it.
///     Keys that type have no name or virtual key here: the layout tells both.
/// </summary>
public static class KeyboardGeometry
{
    /// <summary>How wide and high the whole keyboard is, in key widths.</summary>
    public const double Width = 22.5;

    public const double Height = 6.5;

    // Virtual keys Windows gives every layout alike
    private const int Numpad0 = 0x60;

    public static IReadOnlyList<KeyboardKeyModel> Of(bool isIso)
    {
        List<KeyboardKeyModel> keys = [];

        void Typing(int scanCode, double x, double y, double width = 1, double height = 1) =>
            keys.Add(new KeyboardKeyModel(scanCode, x, y, width, Height: height));

        void Named(int scanCode, double x, double y, string name, int virtualKey, double width = 1, double height = 1,
            KeyboardModifiers modifier = KeyboardModifiers.None) =>
            keys.Add(new KeyboardKeyModel(scanCode, x, y, width, name, height, virtualKey, modifier));

        // The function row
        Named(0x01, 0, 0, "Esc", 0x1B);

        for (int i = 0; i < 12; i++)
        {
            int scanCode = i < 10 ? 0x3B + i : 0x57 + i - 10;
            double x = 2 + i + (i / 4 * 0.5);
            Named(scanCode, x, 0, $"F{i + 1}", 0x70 + i);
        }

        Named(0xE037, 15.25, 0, "PrtSc", 0x2C);
        Named(0x46, 16.25, 0, "ScrLk", 0x91);
        Named(0xE11D, 17.25, 0, "Pause", 0x13);

        // The digits' row
        Typing(0x29, 0, 1.5);

        for (int i = 0; i < 12; i++)
        {
            Typing(0x02 + i, 1 + i, 1.5);
        }

        Named(0x0E, 13, 1.5, "Backspace", 0x08, 2);

        // The row of Q
        Named(0x0F, 0, 2.5, "Tab", 0x09, 1.5);

        for (int i = 0; i < 12; i++)
        {
            Typing(0x10 + i, 1.5 + i, 2.5);
        }

        // The row of A
        Named(0x3A, 0, 3.5, "Caps Lock", 0x14, 1.75);

        for (int i = 0; i < 11; i++)
        {
            Typing(0x1E + i, 1.75 + i, 3.5);
        }

        // The row of Z
        if (isIso)
        {
            Typing(0x2B, 12.75, 3.5);
            Named(0x1C, 13.75, 2.5, "Enter", 0x0D, 1.25, 2);
            Named(0x2A, 0, 4.5, "Shift", 0xA0, 1.25, modifier: KeyboardModifiers.Shift);
            Typing(KeyboardLayoutModel.IsoKey, 1.25, 4.5);
        }
        else
        {
            Typing(0x2B, 13.5, 2.5, 1.5);
            Named(0x1C, 12.75, 3.5, "Enter", 0x0D, 2.25);
            Named(0x2A, 0, 4.5, "Shift", 0xA0, 2.25, modifier: KeyboardModifiers.Shift);
        }

        for (int i = 0; i < 10; i++)
        {
            Typing(0x2C + i, 2.25 + i, 4.5);
        }

        Named(0x36, 12.25, 4.5, "Shift", 0xA1, 2.75, modifier: KeyboardModifiers.Shift);

        // The bottom row; the right Alt is named by the layout, AltGr or Alt
        Named(0x1D, 0, 5.5, "Ctrl", 0xA2, 1.25, modifier: KeyboardModifiers.Ctrl);
        Named(0xE05B, 1.25, 5.5, "Win", 0x5B, 1.25, modifier: KeyboardModifiers.Win);
        Named(0x38, 2.5, 5.5, "Alt", 0xA4, 1.25, modifier: KeyboardModifiers.Alt);
        Named(0x39, 3.75, 5.5, "Space", 0x20, 6.25);
        Named(0xE038, 10, 5.5, "Alt", 0xA5, 1.25, modifier: KeyboardModifiers.Alt);
        Named(0xE05C, 11.25, 5.5, "Win", 0x5C, 1.25, modifier: KeyboardModifiers.Win);
        Named(0xE05D, 12.5, 5.5, "Menu", 0x5D, 1.25);
        Named(0xE01D, 13.75, 5.5, "Ctrl", 0xA3, 1.25, modifier: KeyboardModifiers.Ctrl);

        // The keys to move around
        Named(0xE052, 15.25, 1.5, "Insert", 0x2D);
        Named(0xE047, 16.25, 1.5, "Home", 0x24);
        Named(0xE049, 17.25, 1.5, "PgUp", 0x21);
        Named(0xE053, 15.25, 2.5, "Delete", 0x2E);
        Named(0xE04F, 16.25, 2.5, "End", 0x23);
        Named(0xE051, 17.25, 2.5, "PgDn", 0x22);
        Named(0xE048, 16.25, 4.5, "↑", 0x26);
        Named(0xE04B, 15.25, 5.5, "←", 0x25);
        Named(0xE050, 16.25, 5.5, "↓", 0x28);
        Named(0xE04D, 17.25, 5.5, "→", 0x27);

        // The numeric keypad, its digits as with Num Lock on
        Named(0x45, 18.5, 1.5, "Num", 0x90);
        Named(0xE035, 19.5, 1.5, "/", 0x6F);
        Named(0x37, 20.5, 1.5, "*", 0x6A);
        Named(0x4A, 21.5, 1.5, "-", 0x6D);
        Named(0x4E, 21.5, 2.5, "+", 0x6B, height: 2);
        Named(0xE01C, 21.5, 4.5, "Enter", 0x0D, height: 2);
        Named(0x52, 18.5, 5.5, "0", Numpad0, 2);
        Named(0x53, 20.5, 5.5, ".", 0x6E);
        int[] digitScanCodes = [0x4F, 0x50, 0x51, 0x4B, 0x4C, 0x4D, 0x47, 0x48, 0x49];

        for (int digit = 1; digit <= 9; digit++)
        {
            int row = (digit - 1) / 3;
            int column = (digit - 1) % 3;
            Named(digitScanCodes[digit - 1], 18.5 + column, 4.5 - row, $"{digit}", Numpad0 + digit);
        }

        return keys;
    }
}
