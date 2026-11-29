using System.Text;
using CincoVertice.MyTools.Ui.Keyboard.Interfaces;
using CincoVertice.MyTools.Ui.Keyboard.Models;
using CincoVertice.MyTools.Ui.Keyboard.Services;
using CincoVertice.MyTools.Ui.Keyboard.Views;

namespace CincoVertice.MyTools.Ui.Keyboard.Presenters;

/// <summary>
///     The keyboard window: a drawn keyboard with the My Tools hotkeys on its keys, for the modifiers chosen, or what
///     the keyboard layout types on each, as a printed key cap shows it; and the details of the key clicked. Reads
///     the layout and hotkeys.cfg again whenever the window comes to the front, or its layout changes.
/// </summary>
public sealed class KeyboardPresenter
{
    /// <summary>The right Alt, which is AltGr in a layout that types with it.</summary>
    public const int RightAlt = 0xE038;

    private const string HotkeysHint =
        "Click a key to see its hotkeys. The Ctrl, Alt, Shift and Win buttons choose the keys held with it; "
        + "a key with a dot runs something with other ones.";

    private const string CharactersHint =
        "Click a key to see what it types, and each character's Unicode number. "
        + "Shift is at the top left, AltGr at the right; a dead key's accent goes on the next letter.";

    private readonly IKeyboardView _view;
    private readonly IKeyboardLayoutReader _layouts;
    private readonly IKeyboardHotkeySource _hotkeySource;

    private KeyboardViewKind _shown = KeyboardViewKind.Hotkeys;
    private KeyboardModifiers _modifiers = KeyboardModifiers.Ctrl | KeyboardModifiers.Alt;
    private int? _chosen;
    private IReadOnlyList<KeyboardKeyModel> _keys = [];
    private KeyboardLayoutModel _layout = new(string.Empty, new Dictionary<int, KeyboardLayoutKeyModel>());
    private IReadOnlyList<KeyboardHotkeyModel> _hotkeys = [];

    public KeyboardPresenter(IKeyboardView view, IKeyboardLayoutReader layouts, IKeyboardHotkeySource hotkeys)
    {
        _view = view;
        _layouts = layouts;
        _hotkeySource = hotkeys;
    }

    public void Start()
    {
        _view.ViewChosen += View_ViewChosen;
        _view.ModifiersChosen += View_ModifiersChosen;
        _view.KeyClicked += View_KeyClicked;
        _view.RefreshNeeded += View_RefreshNeeded;

        Read();
        _view.ShowView(_shown);
        Show();
    }

    private void Read()
    {
        // Read with every key there is, then drawn as the layout's keyboard is: with the ISO key or without it
        _layout = _layouts.Read(KeyboardGeometry.Of(isIso: true));
        _keys = KeyboardGeometry.Of(_layout.IsIso);
        _hotkeys = _hotkeySource.GetHotkeys();
        _view.ShowLayoutName(_layout.Name);
    }

    private void Show()
    {
        _view.ShowModifiers(_modifiers, _shown == KeyboardViewKind.Hotkeys);
        _view.ShowKeys([.. _keys.Select(CapOf)], KeyboardGeometry.Width, KeyboardGeometry.Height);
        _view.ShowDetails(_chosen is int scanCode && _keys.FirstOrDefault(key => key.ScanCode == scanCode) is { } key
            ? DetailsOf(key)
            : _shown == KeyboardViewKind.Hotkeys ? HotkeysHint : CharactersHint);
    }

    private KeyCapModel CapOf(KeyboardKeyModel key)
    {
        KeyCapState state = key.ScanCode == _chosen ? KeyCapState.Chosen : KeyCapState.None;
        List<KeyCapTextModel> texts = [];

        if (_shown == KeyboardViewKind.Characters)
        {
            texts.AddRange(CharactersOf(key));
        }
        else
        {
            texts.Add(new KeyCapTextModel(NameOf(key), KeyCapPlace.Label));
            state |= HotkeyStateOf(key, texts);
        }

        return new KeyCapModel(key.ScanCode, key.X, key.Y, key.Width, key.Height, texts, state);
    }

    private KeyCapState HotkeyStateOf(KeyboardKeyModel key, List<KeyCapTextModel> texts)
    {
        if (key.Modifier != KeyboardModifiers.None)
        {
            return _modifiers.HasFlag(key.Modifier) ? KeyCapState.Held : KeyCapState.None;
        }

        List<KeyboardHotkeyModel> onKey = HotkeysOn(key);
        List<KeyboardHotkeyModel> shown = [.. onKey.Where(hotkey => hotkey.Modifiers == _modifiers)];
        KeyCapState state = KeyCapState.None;

        if (shown.Count > 0)
        {
            texts.Add(new KeyCapTextModel(string.Join("\n", shown.Select(hotkey => hotkey.Title)), KeyCapPlace.Note));
            state |= KeyCapState.Bound;
        }
        else if (onKey.Count > 0)
        {
            state |= KeyCapState.BoundOtherwise;
        }

        if (TypedWithAltGr(key) is not null)
        {
            state |= KeyCapState.TypesWithAltGr;
        }

        return state;
    }

    // With Ctrl+Alt, what the layout types with AltGr on the key, which Windows types for Ctrl+Alt too
    private KeyboardTypedModel? TypedWithAltGr(KeyboardKeyModel key)
    {
        bool isAltGr = _modifiers.HasFlag(KeyboardModifiers.Ctrl) && _modifiers.HasFlag(KeyboardModifiers.Alt)
            && !_modifiers.HasFlag(KeyboardModifiers.Win);

        if (!isAltGr || !_layout.Keys.TryGetValue(key.ScanCode, out KeyboardLayoutKeyModel? typed))
        {
            return null;
        }

        return _modifiers.HasFlag(KeyboardModifiers.Shift) ? typed.ShiftAltGr : typed.AltGr;
    }

    private List<KeyboardHotkeyModel> HotkeysOn(KeyboardKeyModel key)
    {
        int virtualKey = VirtualKeyOf(key);

        return virtualKey == 0 ? [] : [.. _hotkeys.Where(hotkey => hotkey.VirtualKey == virtualKey)];
    }

    private int VirtualKeyOf(KeyboardKeyModel key) =>
        key.VirtualKey != 0 ? key.VirtualKey : _layout.Keys.GetValueOrDefault(key.ScanCode)?.VirtualKey ?? 0;

    /// <summary>What a key is called: its name, AltGr for a layout's right Alt, or what it types alone.</summary>
    private string NameOf(KeyboardKeyModel key)
    {
        if (key.ScanCode == RightAlt && _layout.HasAltGr)
        {
            return "AltGr";
        }

        if (key.Name is not null)
        {
            return key.Name;
        }

        return _layout.Keys.GetValueOrDefault(key.ScanCode)?.Alone?.Text.ToUpperInvariant() ?? string.Empty;
    }

    // As a printed key cap: a letter once, as a capital; other keys Shift's above alone's, AltGr's on the right
    private List<KeyCapTextModel> CharactersOf(KeyboardKeyModel key)
    {
        if (key.Name is not null || !_layout.Keys.TryGetValue(key.ScanCode, out KeyboardLayoutKeyModel? typed))
        {
            return [new KeyCapTextModel(NameOf(key), KeyCapPlace.Label)];
        }

        List<KeyCapTextModel> texts = [];

        if (IsLetter(typed))
        {
            texts.Add(new KeyCapTextModel(typed.Shift!.Text, KeyCapPlace.Label));
        }
        else
        {
            Add(texts, typed.Shift, KeyCapPlace.Shift);
            Add(texts, typed.Alone, KeyCapPlace.Alone);
        }

        Add(texts, typed.ShiftAltGr, KeyCapPlace.ShiftAltGr);
        Add(texts, typed.AltGr, KeyCapPlace.AltGr);

        return texts;
    }

    private static void Add(List<KeyCapTextModel> texts, KeyboardTypedModel? typed, KeyCapPlace place)
    {
        if (typed is not null)
        {
            texts.Add(new KeyCapTextModel(typed.Text, place, typed.IsDead));
        }
    }

    // A letter key: alone a small letter, with Shift its capital
    private static bool IsLetter(KeyboardLayoutKeyModel typed) =>
        typed.Alone is { IsDead: false, Text: { Length: 1 } alone } && char.IsLetter(alone[0])
        && typed.Shift is { IsDead: false } shift && shift.Text == alone.ToUpperInvariant();

    private string DetailsOf(KeyboardKeyModel key)
    {
        string name = NameOf(key);

        return _shown == KeyboardViewKind.Hotkeys ? HotkeyDetailsOf(key, name) : CharacterDetailsOf(key, name);
    }

    private string HotkeyDetailsOf(KeyboardKeyModel key, string name)
    {
        if (VirtualKeyOf(key) == 0)
        {
            return $"This key isn't in the keyboard layout {_layout.Name}.";
        }

        List<string> lines = [];
        string combination = Combination(_modifiers, name);
        List<KeyboardHotkeyModel> onKey = HotkeysOn(key);
        List<KeyboardHotkeyModel> shown = [.. onKey.Where(hotkey => hotkey.Modifiers == _modifiers)];

        if (shown.Count == 0)
        {
            lines.Add($"{combination} is free.");
        }

        if (TypedWithAltGr(key) is { } typed)
        {
            lines.Add($"But {(_layout.HasAltGr ? "AltGr" : "Ctrl+Alt")}+{name} types {Shown(typed.Text)} in this "
                + "layout: a hotkey on it would take that character from your typing.");
        }

        lines.AddRange(onKey
            .OrderBy(hotkey => hotkey.Modifiers != _modifiers)
            .ThenBy(hotkey => hotkey.Shortcut, StringComparer.OrdinalIgnoreCase)
            .Select(hotkey => $"{hotkey.Shortcut}: {hotkey.Title}"));

        return string.Join(Environment.NewLine, lines);
    }

    private string CharacterDetailsOf(KeyboardKeyModel key, string name)
    {
        if (key.Name is not null || !_layout.Keys.TryGetValue(key.ScanCode, out KeyboardLayoutKeyModel? typed))
        {
            return $"{Who(name)} types no character.";
        }

        List<string> lines = [];
        Describe(lines, "Alone", typed.Alone);
        Describe(lines, "Shift", typed.Shift);
        Describe(lines, _layout.HasAltGr ? "AltGr" : "Ctrl+Alt", typed.AltGr);
        Describe(lines, _layout.HasAltGr ? "Shift+AltGr" : "Ctrl+Alt+Shift", typed.ShiftAltGr);

        return lines.Count == 0
            ? $"{Who(name)} types no character in this layout."
            : string.Join(Environment.NewLine, lines);
    }

    // A key by its name; one the layout doesn't name, as this key
    private static string Who(string name) => name.Length == 0 ? "This key" : name;

    private static void Describe(List<string> lines, string keys, KeyboardTypedModel? typed)
    {
        if (typed is null)
        {
            return;
        }

        string dead = typed.IsDead ? ", a dead key: it puts this accent on the next letter you type" : string.Empty;
        lines.Add($"{keys}: {Shown(typed.Text)} ({CodesOf(typed.Text)}){dead}");
    }

    /// <summary>The characters, but those that show nothing, as a space, by their name.</summary>
    public static string Shown(string text) => text switch
    {
        " " => "a space",
        " " => "a no-break space",
        _ => text,
    };

    /// <summary>The Unicode numbers of the characters: "U+20AC".</summary>
    public static string CodesOf(string text) =>
        string.Join(" ", text.EnumerateRunes().Select(rune => $"U+{rune.Value:X4}"));

    /// <summary>A shortcut as hotkeys.cfg writes it: "Ctrl+Alt+S".</summary>
    public static string Combination(KeyboardModifiers modifiers, string key)
    {
        var text = new StringBuilder();

        foreach ((KeyboardModifiers modifier, string name) in new[]
        {
            (KeyboardModifiers.Ctrl, "Ctrl"), (KeyboardModifiers.Alt, "Alt"),
            (KeyboardModifiers.Shift, "Shift"), (KeyboardModifiers.Win, "Win"),
        })
        {
            if (modifiers.HasFlag(modifier))
            {
                text.Append(name).Append('+');
            }
        }

        return text.Append(key).ToString();
    }

    private void View_ViewChosen(object? sender, KeyboardViewKind view)
    {
        _shown = view;
        Show();
    }

    private void View_ModifiersChosen(object? sender, KeyboardModifiers modifiers)
    {
        _modifiers = modifiers;
        Show();
    }

    private void View_KeyClicked(object? sender, int scanCode)
    {
        KeyboardKeyModel? key = _keys.FirstOrDefault(candidate => candidate.ScanCode == scanCode);

        // A modifier, among the hotkeys, is a button too
        if (key is { Modifier: not KeyboardModifiers.None } && _shown == KeyboardViewKind.Hotkeys)
        {
            _modifiers ^= key.Modifier;
        }
        else
        {
            _chosen = scanCode;
        }

        Show();
    }

    private void View_RefreshNeeded(object? sender, EventArgs e)
    {
        Read();
        Show();
    }
}
