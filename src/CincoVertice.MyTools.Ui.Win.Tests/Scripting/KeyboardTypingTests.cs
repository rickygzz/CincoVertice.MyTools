using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CincoVertice.Common.WinApi.Helpers;
using CincoVertice.Common.WinApi.Hotkey;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Enums;
using CincoVertice.Common.WinApi.Libs.Structs;
using CincoVertice.MyTools.Ui.Hotstrings.Models;
using CincoVertice.MyTools.Ui.Win.Hotstrings.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Scripting;

/// <summary>
///     What keyboard.type and keyboard.press send, as a real window gets it: through Windows, to the text box that has
///     the keyboard focus.
/// </summary>
[Trait("Category", "Desktop")]
[Collection(KeyboardFocusCollection.Name)]
public class KeyboardTypingTests
{
    private const uint MAPVK_VK_TO_VSC = 0;
    private const byte KeyDown = 0x80;
    private const FSModifiers CtrlAlt = FSModifiers.MOD_CONTROL | FSModifiers.MOD_ALT;

    [Fact]
    public void SendUnicodeText_TypesEveryCharacter_WhateverTheLayout()
    {
        // Arrange: @ is AltGr+2 on a Spanish layout and Shift+2 on an English one; ñ and € have no key on some
        using Form form = TypingInTheForeground(out TextBox box);

        // Act
        InputSimulator.SendUnicodeText("a@ñ€\U0001F600(x)+{y}^%~ end");
        Pump();

        // Assert
        Assert.Equal("a@ñ€\U0001F600(x)+{y}^%~ end", box.Text);
    }

    [Fact]
    public void SendUnicodeText_NewLinesAndTabs_PressEnterAndTab()
    {
        // Arrange
        using Form form = TypingInTheForeground(out TextBox box);

        // Act
        InputSimulator.SendUnicodeText("a\tb\nc\r\nd");
        Pump();

        // Assert: Enter in a text box of several lines starts one; Tab, where it's accepted, types one
        Assert.Equal("a\tb\r\nc\r\nd", box.Text);
    }

    [Fact]
    public void Hotstring_Replace_ErasesTheName_ThenTypesTheText_AndTheEndingKey()
    {
        // Arrange: "btw" typed, and its Space kept from the text box by the keyboard hook
        using Form form = TypingInTheForeground(out TextBox box);
        box.Text = "So btw";
        box.SelectionStart = box.TextLength;

        // Act
        HotstringWatcher.Replace(new HotstringModel("btw", "by the way,\nthanks", 1), " ");
        Pump();

        // Assert: Backspace erases, so keyboard.press("Backspace") does too
        Assert.Equal("So by the way,\r\nthanks ", box.Text);
    }

    [Fact]
    public void SendShortcut_WithAltGr_TypesWhatAltGrTypesOnTheLayout()
    {
        // Arrange: what AltGr and the key give on this computer's layout, e.g. @ for 2 on a Spanish one
        using Form form = TypingInTheForeground(out TextBox box);
        (KeyCode key, string expected) = FirstAltGrCharacter();

        // Act
        InputSimulator.SendShortcut(0, key, altGr: true);
        Pump();

        // Assert
        Assert.Equal(expected, box.Text);
    }

    [Theory]
    [InlineData(KeyCode.VK_RMENU, true)]
    [InlineData(KeyCode.VK_LMENU, false)]
    public void ACtrlAltHotkey_WithAltGrHeld_TypesItsCharacter_AndWithLeftAltRuns(KeyCode alt, bool types)
    {
        // Arrange: a hotkey on a key AltGr types with, on a layout that has it
        InputLanguage before = InputLanguage.CurrentInputLanguage;
        using Form form = TypingInTheForeground(out TextBox box);

        try
        {
            InputLanguage.CurrentInputLanguage = InputLanguage.InstalledInputLanguages.Cast<InputLanguage>()
                .FirstOrDefault(l => AltGrTyping.Types(CtrlAlt, KeyCode.D2, l.Handle)) ?? before;
            Pump();
            (KeyCode key, string expected) = FirstAltGrCharacter();
            using var hotkeys = new Hotkey();
            int runs = 0;
            Assert.True(hotkeys.TryRegisterHotKey(
                new HotkeyData(CtrlAlt | FSModifiers.MOD_NOREPEAT, key, (_, _) => runs++), out string error), error);

            // Act: held while the hotkey comes, as by hand; twice, so the hotkey is seen to be back after the first
            Hold(KeyCode.VK_LCONTROL, alt);

            try
            {
                for (int i = 0; i < 2; i++)
                {
                    InputSimulator.SendShortcut(0, key);
                    Pump();
                }
            }
            finally
            {
                Release(alt, KeyCode.VK_LCONTROL);
                Pump();
            }

            // Assert
            Assert.Equal(types ? expected + expected : string.Empty, box.Text);
            Assert.Equal(types ? 0 : 2, runs);
        }
        finally
        {
            InputLanguage.CurrentInputLanguage = before;
        }
    }

    /// <summary>
    ///     A key that types a character with AltGr on the current layout, and the character; skips the test when there
    ///     is none, as on an English (US) layout. Not one another program has as a hotkey with Ctrl+Alt, which AltGr
    ///     is to Windows, such as My Tools' MoveToZone = Ctrl+Alt+1: that program would get it, not the text box.
    /// </summary>
    private static (KeyCode Key, string Text) FirstAltGrCharacter()
    {
        bool isAnyTaken = false;

        var state = new byte[256];
        state[(int)KeyCode.VK_CONTROL] = KeyDown;
        state[(int)KeyCode.VK_LCONTROL] = KeyDown;
        state[(int)KeyCode.VK_MENU] = KeyDown;
        state[(int)KeyCode.VK_RMENU] = KeyDown;

        foreach (KeyCode key in Enumerable.Range((int)KeyCode.D0, 10).Concat(Enumerable.Range((int)KeyCode.A, 26))
            .Select(code => (KeyCode)code))
        {
            var text = new char[8];

            // Keeping the state, so a dead key doesn't change what's typed next
            int length = User32.ToUnicodeEx(
                (uint)key,
                User32.MapVirtualKey((uint)key, MAPVK_VK_TO_VSC),
                state,
                text,
                text.Length,
                User32.TOUNICODE_KEEP_STATE,
                InputLanguage.CurrentInputLanguage.Handle);

            if (length != 1 || char.IsControl(text[0]))
            {
                continue;
            }

            if (IsTakenAsHotkey(key))
            {
                isAnyTaken = true;

                continue;
            }

            return (key, text[0].ToString());
        }

        Assert.Skip(isAnyTaken
            ? "Every key that types something with AltGr is another program's Ctrl+Alt hotkey, e.g. My Tools'."
            : "This keyboard layout types nothing with AltGr on the letters and digits.");

        // Skip throws; the compiler doesn't know it
        return default;
    }

    // Whether Ctrl+Alt and the key is a hotkey already: Windows lets one program have it
    private static bool IsTakenAsHotkey(KeyCode key)
    {
        const int Id = 0xBFFF;

        if (User32.RegisterHotKey(0, Id, FSModifiers.MOD_CONTROL | FSModifiers.MOD_ALT, key) == 0)
        {
            return true;
        }

        User32.UnregisterHotKey(0, Id);

        return false;
    }

    private static void Hold(params KeyCode[] keys) =>
        Send(keys, KeyboardInputDwFlags.KEYEVENTF_KEYDOWN);

    private static void Release(params KeyCode[] keys) =>
        Send(keys, KeyboardInputDwFlags.KEYEVENTF_KEYUP);

    private static void Send(KeyCode[] keys, KeyboardInputDwFlags flags)
    {
        // Right Alt is the extended Alt
        INPUT[] inputs = [.. keys.Select(key => InputSimulator.KeyboardInput(
            key,
            key == KeyCode.VK_RMENU ? flags | KeyboardInputDwFlags.KEYEVENTF_EXTENDEDKEY : flags))];
        User32.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    /// <summary>A text box of several lines in the window in front, with the keyboard focus.</summary>
    private static Form TypingInTheForeground(out TextBox box)
    {
        box = new TextBox { Multiline = true, AcceptsTab = true, AcceptsReturn = true, Dock = DockStyle.Fill };

        var form = new Form
        {
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-5000, 100),
            ClientSize = new Size(300, 200),
        };

        form.Controls.Add(box);
        form.Show();
        WindowHelper.ForceForeground(form.Handle);
        form.Activate();
        box.Focus();
        Pump();

        // Without the focus the keys go elsewhere, e.g. with the computer locked; a held key would add to them
        Assert.SkipUnless(box.Focused && Form.ActiveForm == form, "This window can't get the keyboard focus.");
        Assert.SkipWhen(Control.ModifierKeys != Keys.None, "Shift, Ctrl or Alt is held on the keyboard.");

        return form;
    }

    private static void Pump()
    {
        for (int i = 0; i < 30; i++)
        {
            Application.DoEvents();
        }
    }
}
