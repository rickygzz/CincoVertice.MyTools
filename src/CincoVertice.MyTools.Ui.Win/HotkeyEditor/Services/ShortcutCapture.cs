using CincoVertice.Common.WinApi.Hotkey;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Enums;

namespace CincoVertice.MyTools.Ui.Win.HotkeyEditor.Services;

/// <summary>A key pressed, with the keys held, as hotkeys.cfg writes it: "Ctrl+Alt+S", "Ctrl+Alt+&lt;".</summary>
public static class ShortcutCapture
{
    private const int LeftWin = 0x5B;
    private const int RightWin = 0x5C;

    /// <summary>Whether a Windows key is down now; WinForms' keys don't tell.</summary>
    public static bool IsWinDown() =>
        (User32.GetKeyState(LeftWin) & 0x8000) != 0 || (User32.GetKeyState(RightWin) & 0x8000) != 0;

    /// <param name="keyData">The key and the modifiers held, as ProcessCmdKey gets them.</param>
    /// <param name="isWinDown">Whether a Windows key is held too.</param>
    /// <param name="keyScan">Like VkKeyScan, for the keys that type a character; the layout's when null.</param>
    /// <returns>The shortcut; null for a modifier alone, which isn't one yet.</returns>
    public static string? TextOf(Keys keyData, bool isWinDown, Func<char, short>? keyScan = null)
    {
        Keys key = keyData & Keys.KeyCode;

        if (key is Keys.ShiftKey or Keys.ControlKey or Keys.Menu or Keys.LWin or Keys.RWin or Keys.LShiftKey
            or Keys.RShiftKey or Keys.LControlKey or Keys.RControlKey or Keys.LMenu or Keys.RMenu)
        {
            return null;
        }

        FSModifiers modifiers = 0;

        if (keyData.HasFlag(Keys.Control))
        {
            modifiers |= FSModifiers.MOD_CONTROL;
        }

        if (keyData.HasFlag(Keys.Alt))
        {
            modifiers |= FSModifiers.MOD_ALT;
        }

        if (keyData.HasFlag(Keys.Shift))
        {
            modifiers |= FSModifiers.MOD_SHIFT;
        }

        if (isWinDown)
        {
            modifiers |= FSModifiers.MOD_WIN;
        }

        string text = HotkeyParser.Format(modifiers, (KeyCode)(int)key);

        return CharacterFor(key) is char character
            && WithCharacter(text, character) is { } written
            && Parses(written, modifiers, key, keyScan)
            ? written
            : text;
    }

    // What a punctuation key types alone ("<"), which reads better than its name (OEM_102)
    private static char? CharacterFor(Keys key)
    {
        if (key is < Keys.OemSemicolon or > Keys.OemBackslash)
        {
            return null;
        }

        char character = (char)(User32.MapVirtualKey((uint)key, User32.MAPVK_VK_TO_CHAR) & 0x7FFF);

        return character is '\0' or ' ' || char.IsLetterOrDigit(character) ? null : character;
    }

    private static string? WithCharacter(string text, char character)
    {
        int last = text.LastIndexOf('+');

        return last < 0 ? character.ToString() : text[..(last + 1)] + character;
    }

    // Read back as the same keys: a character that needs Shift on this layout would add Shift
    private static bool Parses(string text, FSModifiers modifiers, Keys key, Func<char, short>? keyScan) =>
        HotkeyParser.TryParse(
            text, keyScan ?? (c => User32.VkKeyScan(c)), out FSModifiers read, out KeyCode readKey, out _)
        && read == modifiers && (int)readKey == (int)key;
}
