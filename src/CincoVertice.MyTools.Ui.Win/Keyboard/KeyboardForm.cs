using CincoVertice.Common.WinApi.Helpers;
using CincoVertice.MyTools.Ui.Keyboard.Models;
using CincoVertice.MyTools.Ui.Keyboard.Views;
using CincoVertice.MyTools.Ui.Win.Behaviors;

namespace CincoVertice.MyTools.Ui.Win.Keyboard;

/// <summary>
///     The keyboard window: shows what <see cref="Ui.Keyboard.Presenters.KeyboardPresenter"/> gives, a drawn
///     keyboard, the view and modifier buttons, the layout's name and the details of the key clicked.
/// </summary>
public partial class KeyboardForm : Form, IKeyboardView
{
    private readonly bool _isDark;

    public KeyboardForm()
        : this(DarkMode.IsOn())
    {
    }

    /// <param name="isDark">Dark, whatever Windows' mode is; for the tests.</param>
    internal KeyboardForm(bool isDark)
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        new ToolbarIcons
        {
            { HotkeysButton, ToolbarGlyphs.KeyboardShortcut },
            { CharactersButton, ToolbarGlyphs.Font },
        }.Attach(this);
        _isDark = isDark;
        ApplyColors();

        // The keyboard is drawn from its size, so nothing is made from the DPI; this rescales the window at a drop
        DpiFollower.Attach(this, _ => { });
    }

    public event EventHandler<KeyboardViewKind>? ViewChosen;

    public event EventHandler<KeyboardModifiers>? ModifiersChosen;

    public event EventHandler<int>? KeyClicked;

    public event EventHandler? RefreshNeeded;

    /// <summary>The keyboard, for the tests.</summary>
    internal KeyboardControl Board => KeyboardView;

    /// <summary>The details shown, for the tests.</summary>
    internal string Details => DetailsBox.Text;

    /// <summary>The modifier buttons, for the tests.</summary>
    internal (ToolStripButton Ctrl, ToolStripButton Alt, ToolStripButton Shift, ToolStripButton Win) ModifierButtons =>
        (CtrlButton, AltButton, ShiftButton, WinButton);

    /// <summary>The view buttons, for the tests.</summary>
    internal (ToolStripButton Hotkeys, ToolStripButton Characters) ViewButtons => (HotkeysButton, CharactersButton);

    public void ShowKeys(IReadOnlyList<KeyCapModel> keys, double width, double height) =>
        KeyboardView.SetKeys(keys, width, height);

    public void ShowView(KeyboardViewKind view)
    {
        HotkeysButton.Checked = view == KeyboardViewKind.Hotkeys;
        CharactersButton.Checked = view == KeyboardViewKind.Characters;
    }

    public void ShowModifiers(KeyboardModifiers modifiers, bool isEnabled)
    {
        foreach ((ToolStripButton button, KeyboardModifiers modifier) in Modifiers())
        {
            button.Checked = modifiers.HasFlag(modifier);
            button.Enabled = isEnabled;
        }

        HeldLabel.Enabled = isEnabled;
    }

    public void ShowLayoutName(string name) => LayoutLabel.Text = name;

    public void ShowDetails(string text) => DetailsBox.Text = text;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        if (_isDark)
        {
            DarkMode.UseDarkTitleBar(Handle, true);
            DarkMode.UseDarkScrollBars(DetailsBox.Handle, true);
        }
    }

    private (ToolStripButton Button, KeyboardModifiers Modifier)[] Modifiers() =>
    [
        (CtrlButton, KeyboardModifiers.Ctrl), (AltButton, KeyboardModifiers.Alt),
        (ShiftButton, KeyboardModifiers.Shift), (WinButton, KeyboardModifiers.Win),
    ];

    private void ApplyColors()
    {
        KeyboardView.IsDark = _isDark;

        if (!_isDark)
        {
            return;
        }

        BackColor = DarkColorTable.Background;
        ForeColor = DarkColorTable.Text;
        DarkToolStrips.Apply(isDark: true, Tools);
        DetailsBox.BackColor = DarkColorTable.Box;
        DetailsBox.ForeColor = DarkColorTable.Text;
    }

    private void HotkeysButton_Click(object? sender, EventArgs e) => Choose(KeyboardViewKind.Hotkeys);

    private void CharactersButton_Click(object? sender, EventArgs e) => Choose(KeyboardViewKind.Characters);

    private void Choose(KeyboardViewKind view)
    {
        ShowView(view);
        ViewChosen?.Invoke(this, view);
    }

    private void ModifierButton_Click(object? sender, EventArgs e)
    {
        KeyboardModifiers modifiers = Modifiers()
            .Where(pair => pair.Button.Checked)
            .Aggregate(KeyboardModifiers.None, (all, pair) => all | pair.Modifier);

        ModifiersChosen?.Invoke(this, modifiers);
    }

    private void KeyboardView_KeyClicked(object? sender, int scanCode) => KeyClicked?.Invoke(this, scanCode);

    private void KeyboardForm_Activated(object? sender, EventArgs e) => RefreshNeeded?.Invoke(this, EventArgs.Empty);

    private void KeyboardForm_InputLanguageChanged(object? sender, InputLanguageChangedEventArgs e) =>
        RefreshNeeded?.Invoke(this, EventArgs.Empty);
}
