using CincoVertice.Common.WinApi.Libs;
using CincoVertice.MyTools.Ui.Keyboard.Interfaces;
using CincoVertice.MyTools.Ui.Keyboard.Models;

namespace CincoVertice.MyTools.Ui.Win.Keyboard.Services;

/// <summary>
///     The layout the UI thread types with now (the one the keyboard window shows, as Windows keeps one per window),
///     read through Windows: each key's virtual key, and what it types with ToUnicodeEx, without typing it.
/// </summary>
public sealed class WindowsKeyboardLayoutReader : IKeyboardLayoutReader
{
    private const int Shift = 0x10;
    private const int Control = 0x11;
    private const int Menu = 0x12;
    private const int LeftShift = 0xA0;
    private const int LeftControl = 0xA2;
    private const int RightMenu = 0xA5;
    private const byte Down = 0x80;

    public KeyboardLayoutModel Read(IReadOnlyList<KeyboardKeyModel> keys)
    {
        InputLanguage language = InputLanguage.CurrentInputLanguage;
        nint layout = language.Handle;
        Dictionary<int, KeyboardLayoutKeyModel> read = [];

        foreach (KeyboardKeyModel key in keys)
        {
            int virtualKey = key.VirtualKey != 0
                ? key.VirtualKey
                : (int)User32.MapVirtualKeyEx((uint)key.ScanCode, User32.MAPVK_VSC_TO_VK_EX, layout);

            if (virtualKey == 0)
            {
                continue;
            }

            // Only the keys that type are asked what: Enter's and Tab's characters are no use to show
            read[key.ScanCode] = key.Name is not null
                ? new KeyboardLayoutKeyModel(virtualKey)
                : new KeyboardLayoutKeyModel(
                    virtualKey,
                    Typed(key.ScanCode, virtualKey, layout),
                    Typed(key.ScanCode, virtualKey, layout, Shift, LeftShift),
                    Typed(key.ScanCode, virtualKey, layout, Control, LeftControl, Menu, RightMenu),
                    Typed(key.ScanCode, virtualKey, layout, Shift, LeftShift, Control, LeftControl, Menu, RightMenu));
        }

        return new KeyboardLayoutModel(NameOf(language), read);
    }

    private static string NameOf(InputLanguage language)
    {
        try
        {
            return $"{language.LayoutName} ({language.Culture.DisplayName})";
        }
        catch (ArgumentException)
        {
            return language.LayoutName;
        }
    }

    /// <returns>What the key types with those keys held; null when nothing, or only a control character.</returns>
    private static KeyboardTypedModel? Typed(int scanCode, int virtualKey, nint layout, params int[] held)
    {
        byte[] state = new byte[256];

        foreach (int heldKey in held)
        {
            state[heldKey] = Down;
        }

        char[] buffer = new char[8];
        int count = User32.ToUnicodeEx(
            (uint)virtualKey, (uint)scanCode, state, buffer, buffer.Length, User32.TOUNICODE_KEEP_STATE, layout);

        if (count == 0)
        {
            return null;
        }

        bool isDead = count < 0;

        if (isDead)
        {
            // Windows before 10 1607 kept the dead key, which would go on the next character asked: a space ends it
            User32.ToUnicodeEx(0x20, 0x39, new byte[256], new char[8], 8, User32.TOUNICODE_KEEP_STATE, layout);
        }

        string text = new(buffer, 0, isDead ? 1 : Math.Min(count, buffer.Length));

        return text.All(char.IsControl) ? null : new KeyboardTypedModel(text, isDead);
    }
}
