using System.Drawing;
using System.Windows.Forms;
using CincoVertice.Common.WinApi.Libs.Enums;
using CincoVertice.MyTools.Ui.Keyboard.Interfaces;
using CincoVertice.MyTools.Ui.Keyboard.Models;
using CincoVertice.MyTools.Ui.Keyboard.Presenters;
using CincoVertice.MyTools.Ui.Keyboard.Services;
using CincoVertice.MyTools.Ui.Win.Keyboard;
using CincoVertice.MyTools.Ui.Win.Keyboard.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Models;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Keyboard;

/// <summary>The keyboard window with this computer's layout, shown for a moment out of sight.</summary>
public sealed class KeyboardFormTests
{
    private const int LetterRowFirst = 0x1E;

    [Fact]
    public void TheLayout_IsReadThroughWindows_EveryTypingKeyWithAVirtualKey()
    {
        // Act
        KeyboardLayoutModel layout = new WindowsKeyboardLayoutReader().Read(KeyboardGeometry.Of(isIso: true));

        // Assert: whatever this computer's layout is, the first key of the row of A types a letter
        Assert.NotEmpty(layout.Name);
        Assert.Equal(0x20, layout.Keys[0x39].VirtualKey);
        KeyboardLayoutKeyModel letter = layout.Keys[LetterRowFirst];
        Assert.InRange(letter.VirtualKey, 0x41, 0x5A);
        Assert.True(char.IsLetter(letter.Alone!.Text[0]), letter.Alone.Text);
        Assert.Equal(letter.Alone.Text.ToUpperInvariant(), letter.Shift!.Text);
        Assert.All(
            KeyboardGeometry.Of(layout.IsIso).Where(key => key.Name is null),
            key => Assert.NotEqual(0, layout.Keys[key.ScanCode].VirtualKey));
    }

    [Fact]
    public void ClickingAKey_ShowsItsHotkeys_AndTheModifierButtons_ChooseOthers()
    {
        // Arrange: Ctrl+Alt+Space runs one
        using var form = new KeyboardForm(isDark: false)
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-3000, 100),
        };
        var hotkeys = new FixedHotkeys(new KeyboardHotkeyModel(
            "ShowKeyboard", "Ctrl+Alt+Space", KeyboardModifiers.Ctrl | KeyboardModifiers.Alt, 0x20));
        new KeyboardPresenter(form, new WindowsKeyboardLayoutReader(), hotkeys).Start();
        form.Show();
        KeyCapModel space = form.Board.Keys.Single(key => key.ScanCode == 0x39);

        // Act
        Click(form, space);

        // Assert
        Assert.Equal("Ctrl+Alt+Space: ShowKeyboard", form.Details);
        Assert.Equal("ShowKeyboard", form.Board.Keys.Single(key => key.ScanCode == 0x39).TextAt(KeyCapPlace.Note));
        Assert.True(form.ModifierButtons.Ctrl.Checked && form.ModifierButtons.Alt.Checked);

        // Act: Alt up, so Ctrl alone
        form.ModifierButtons.Alt.PerformClick();

        // Assert
        Assert.False(form.ModifierButtons.Alt.Checked);
        Assert.Null(form.Board.Keys.Single(key => key.ScanCode == 0x39).TextAt(KeyCapPlace.Note));
        Assert.StartsWith("Ctrl+Space is free.", form.Details);

        // Act: the characters, where the modifiers don't count
        form.ViewButtons.Characters.PerformClick();

        // Assert
        Assert.False(form.ModifierButtons.Ctrl.Enabled);
        Assert.True(form.ViewButtons.Characters.Checked);
        Assert.False(form.ViewButtons.Hotkeys.Checked);
    }

    [Fact]
    public void TheHotkeysOfTheFile_AreTheActionsWithTheirKeys()
    {
        // Act
        KeyboardHotkeyModel hotkey = ConfiguredHotkeySource.ToModel(new HotkeyBindingModel(
            "MoveToZone",
            "Ctrl+Win+1",
            FSModifiers.MOD_CONTROL | FSModifiers.MOD_WIN,
            KeyCode.D1,
            "1"));

        // Assert
        Assert.Equal(
            new KeyboardHotkeyModel(
                "MoveToZone", "Ctrl+Win+1", KeyboardModifiers.Ctrl | KeyboardModifiers.Win, 0x31, "1"),
            hotkey);
    }

    private static void Click(KeyboardForm form, KeyCapModel key)
    {
        RectangleF bounds = form.Board.BoundsOf(key);
        var center = Point.Round(new PointF(bounds.X + (bounds.Width / 2), bounds.Y + (bounds.Height / 2)));

        Assert.Equal(key.ScanCode, form.Board.KeyAt(center));
        form.Board.ClickAt(center);
    }

    private sealed class FixedHotkeys(params KeyboardHotkeyModel[] hotkeys) : IKeyboardHotkeySource
    {
        public IReadOnlyList<KeyboardHotkeyModel> GetHotkeys() => hotkeys;
    }
}
