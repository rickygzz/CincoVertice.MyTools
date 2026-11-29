using CincoVertice.MyTools.Ui.Keyboard.Interfaces;
using CincoVertice.MyTools.Ui.Keyboard.Models;
using CincoVertice.MyTools.Ui.Keyboard.Presenters;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Keyboard;

public class KeyboardPresenterTests
{
    private const int A = 0x1E;
    private const int E = 0x12;
    private const int S = 0x1F;
    private const int One = 0x02;
    private const int Acute = 0x1A;
    private const int LeftCtrl = 0x1D;
    private const int Space = 0x39;

    private const KeyboardModifiers CtrlAlt = KeyboardModifiers.Ctrl | KeyboardModifiers.Alt;

    private readonly FakeKeyboardView _view = new();
    private readonly FakeLayouts _layouts = new();
    private readonly FakeHotkeys _hotkeys = new();

    public KeyboardPresenterTests()
    {
        // A Spanish-like layout: € on E and | on 1 with AltGr, and a dead acute accent
        _layouts.Layout = new KeyboardLayoutModel("Spanish", new Dictionary<int, KeyboardLayoutKeyModel>
        {
            [A] = new(0x41, new("a"), new("A")),
            [E] = new(0x45, new("e"), new("E"), new("€")),
            [S] = new(0x53, new("s"), new("S")),
            [One] = new(0x31, new("1"), new("!"), new("|")),
            [Acute] = new(0xDE, new("´", IsDead: true), new("¨", IsDead: true), new("{")),
            [KeyboardLayoutModel.IsoKey] = new(0xE2, new("<"), new(">")),
            [Space] = new(0x20),
        });
        _hotkeys.Hotkeys =
        [
            new("SnipAndEdit", "Ctrl+Alt+S", CtrlAlt, 0x53),
            new("Other", "Ctrl+Shift+S", KeyboardModifiers.Ctrl | KeyboardModifiers.Shift, 0x53),
            new("PrTemplate", "Ctrl+Alt+1", CtrlAlt, 0x31, "app1"),
        ];
    }

    private void Start() => new KeyboardPresenter(_view, _layouts, _hotkeys).Start();

    [Fact]
    public void AtStart_TheHotkeysOfCtrlAlt_OnTheirKeys_AndADotWhereOthersAre()
    {
        // Act
        Start();

        // Assert
        Assert.Equal((KeyboardViewKind.Hotkeys, "Spanish"), (_view.View, _view.LayoutName));
        Assert.Equal((CtrlAlt, true), _view.Modifiers);
        Assert.Equal("SnipAndEdit", _view.Key(S).TextAt(KeyCapPlace.Note));
        Assert.Equal("S", _view.Key(S).TextAt(KeyCapPlace.Label));
        Assert.Equal(KeyCapState.Bound, _view.Key(S).State);
        Assert.Equal(KeyCapState.Held, _view.Key(LeftCtrl).State);
        Assert.Equal(KeyCapState.None, _view.Key(A).State);
        Assert.Equal("AltGr", _view.Key(KeyboardPresenter.RightAlt).TextAt(KeyCapPlace.Label));

        // Act: with Ctrl+Shift, S runs the other one, and Ctrl+Alt's is a dot
        _view.Hold(KeyboardModifiers.Ctrl | KeyboardModifiers.Shift);

        // Assert
        Assert.Equal("Other", _view.Key(S).TextAt(KeyCapPlace.Note));
        _view.Hold(KeyboardModifiers.Win);
        Assert.Equal(KeyCapState.BoundOtherwise, _view.Key(S).State);
        Assert.Null(_view.Key(S).TextAt(KeyCapPlace.Note));
    }

    [Fact]
    public void CtrlAlt_OnAKeyTheLayoutTypesWithAltGr_IsMarked_AndSaysWhy()
    {
        // Arrange
        Start();

        // Act
        _view.Click(E);

        // Assert: free, but it would take € away
        Assert.Equal(KeyCapState.TypesWithAltGr | KeyCapState.Chosen, _view.Key(E).State);
        Assert.Equal(KeyCapState.Bound | KeyCapState.TypesWithAltGr, _view.Key(One).State);
        Assert.Equal(
            "Ctrl+Alt+E is free." + Environment.NewLine
            + "But AltGr+E types € in this layout: a hotkey on it would take that character from your typing.",
            _view.Details);
    }

    [Fact]
    public void AKeyClicked_ListsItsHotkeys_TheShownOnesFirst()
    {
        // Arrange
        Start();

        // Act
        _view.Click(S);

        // Assert
        Assert.Equal(
            "Ctrl+Alt+S: SnipAndEdit" + Environment.NewLine + "Ctrl+Shift+S: Other",
            _view.Details);
        Assert.Equal("PrTemplate (app1)", _view.Key(One).TextAt(KeyCapPlace.Note));
    }

    [Fact]
    public void AModifierKeyClicked_AmongTheHotkeys_TogglesIt()
    {
        // Arrange
        Start();

        // Act
        _view.Click(LeftCtrl);

        // Assert
        Assert.Equal((KeyboardModifiers.Alt, true), _view.Modifiers);
        Assert.Equal(KeyCapState.None, _view.Key(LeftCtrl).State);
    }

    [Fact]
    public void TheCharacters_AsAKeyCapShowsThem_ALetterOnce_DeadKeysMarked()
    {
        // Arrange
        Start();

        // Act
        _view.Choose(KeyboardViewKind.Characters);

        // Assert
        Assert.Equal((CtrlAlt, false), _view.Modifiers);
        Assert.Equal([new KeyCapTextModel("A", KeyCapPlace.Label)], _view.Key(A).Texts);
        Assert.Equal(
            [
                new KeyCapTextModel("E", KeyCapPlace.Label),
                new KeyCapTextModel("€", KeyCapPlace.AltGr),
            ],
            _view.Key(E).Texts);
        Assert.Equal(
            [
                new KeyCapTextModel("¨", KeyCapPlace.Shift, IsDead: true),
                new KeyCapTextModel("´", KeyCapPlace.Alone, IsDead: true),
                new KeyCapTextModel("{", KeyCapPlace.AltGr),
            ],
            _view.Key(Acute).Texts);
        Assert.Equal([new KeyCapTextModel("Space", KeyCapPlace.Label)], _view.Key(Space).Texts);
    }

    [Fact]
    public void ACharacterKeyClicked_SaysWhatItTypes_WithTheUnicodeNumbers()
    {
        // Arrange
        Start();
        _view.Choose(KeyboardViewKind.Characters);

        // Act
        _view.Click(Acute);

        // Assert
        Assert.Equal(
            string.Join(
                Environment.NewLine,
                "Alone: ´ (U+00B4), a dead key: it puts this accent on the next letter you type",
                "Shift: ¨ (U+00A8), a dead key: it puts this accent on the next letter you type",
                "AltGr: { (U+007B)"),
            _view.Details);
    }

    [Fact]
    public void AnAnsiLayout_HasNoKeyBesideZ_AndAKeyItLacks_SaysSo()
    {
        // Arrange: a US-like layout, without the ISO key
        _layouts.Layout = new KeyboardLayoutModel("US", new Dictionary<int, KeyboardLayoutKeyModel>
        {
            [A] = new(0x41, new("a"), new("A")),
        });
        Start();

        // Act
        _view.Click(S);

        // Assert
        Assert.DoesNotContain(_view.Keys, key => key.ScanCode == KeyboardLayoutModel.IsoKey);
        Assert.Equal("Alt", _view.Key(KeyboardPresenter.RightAlt).TextAt(KeyCapPlace.Label));
        Assert.Equal("This key isn't in the keyboard layout US.", _view.Details);
    }

    [Fact]
    public void WhenTheWindowComesBack_TheHotkeysAndTheLayout_AreReadAgain()
    {
        // Arrange
        Start();
        _hotkeys.Hotkeys = [new("CompareFiles", "Ctrl+Alt+A", CtrlAlt, 0x41)];

        // Act
        _view.Refresh();

        // Assert
        Assert.Equal(2, _layouts.Reads);
        Assert.Equal("CompareFiles", _view.Key(A).TextAt(KeyCapPlace.Note));
        Assert.Null(_view.Key(S).TextAt(KeyCapPlace.Note));
    }

    [Theory]
    [InlineData(KeyboardModifiers.None, "S")]
    [InlineData(KeyboardModifiers.Ctrl | KeyboardModifiers.Win, "Ctrl+Win+S")]
    [InlineData(KeyboardModifiers.Ctrl | KeyboardModifiers.Alt | KeyboardModifiers.Shift, "Ctrl+Alt+Shift+S")]
    public void ACombination_IsWrittenAsHotkeysCfgDoes(KeyboardModifiers modifiers, string expected)
    {
        // Act / Assert
        Assert.Equal(expected, KeyboardPresenter.Combination(modifiers, "S"));
    }

    private sealed class FakeLayouts : IKeyboardLayoutReader
    {
        public KeyboardLayoutModel Layout { get; set; } = new("None", new Dictionary<int, KeyboardLayoutKeyModel>());

        public int Reads { get; private set; }

        public KeyboardLayoutModel Read(IReadOnlyList<KeyboardKeyModel> keys)
        {
            Reads++;

            return Layout;
        }
    }

    private sealed class FakeHotkeys : IKeyboardHotkeySource
    {
        public IReadOnlyList<KeyboardHotkeyModel> Hotkeys { get; set; } = [];

        public IReadOnlyList<KeyboardHotkeyModel> GetHotkeys() => Hotkeys;
    }
}
