using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Keyboard.Interfaces;
using CincoVertice.MyTools.Ui.Keyboard.Presenters;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Help.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Services;

namespace CincoVertice.MyTools.Ui.Win.Keyboard.Services;

/// <summary>
///     The one keyboard window: asking for it while it's open brings it to the front. It disposes itself when closed.
/// </summary>
public sealed class KeyboardWindowService
{
    private readonly IKeyboardHotkeySource _hotkeys;
    private readonly AppIconService _appIcon;
    private readonly HelpWindowService _help;
    private readonly WindowsKeyboardLayoutReader _layouts = new();

    private KeyboardForm? _form;

    public KeyboardWindowService(IKeyboardHotkeySource hotkeys, AppIconService appIcon, HelpWindowService help)
    {
        _hotkeys = hotkeys;
        _appIcon = appIcon;
        _help = help;
    }

    public void Open()
    {
        if (_form is null)
        {
            _form = new KeyboardForm { Icon = _appIcon.Current };
            _form.FormClosed += Form_FormClosed;
            _help.OpenOnF1(_form, () => HelpTopics.Keyboard);
            new KeyboardPresenter(_form, _layouts, _hotkeys).Start();
            _form.CenterOnCursorScreen();
            _form.ActivateWhenShown();
            _form.Show();
        }

        if (_form.WindowState == FormWindowState.Minimized)
        {
            _form.WindowState = FormWindowState.Normal;
        }

        _form.Activate();
    }

    private void Form_FormClosed(object? sender, FormClosedEventArgs e)
    {
        _form = null;
    }
}
