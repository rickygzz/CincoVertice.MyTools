using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;
using CincoVertice.MyTools.Ui.HotkeyEditor.Models;
using CincoVertice.MyTools.Ui.HotkeyEditor.Presenters;
using CincoVertice.MyTools.Ui.HotkeyEditor.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.ConfigEditor.Services;
using CincoVertice.MyTools.Ui.Win.Help.Services;
using CincoVertice.MyTools.Ui.Win.Scripting.Actions;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;
using CincoVertice.MyTools.Ui.Win.Shell.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Services.Config;

namespace CincoVertice.MyTools.Ui.Win.HotkeyEditor.Services;

/// <summary>
///     The one hotkeys window: asking for it while it's open brings it to the front, so two never save over each
///     other. It disposes itself when closed.
/// </summary>
public sealed class HotkeyEditorWindowService
{
    private readonly Func<IReadOnlyCollection<IAppAction>> _actions;
    private readonly HotkeyConfigService _config;
    private readonly Func<IHotkeyPause> _pause;
    private readonly ConfigEditorWindowService _configEditor;
    private readonly AppIconService _appIcon;
    private readonly HelpWindowService _help;
    private readonly JsonFileHotkeyEditorSettingsStore _settings =
        new(Path.Combine(AppContext.BaseDirectory, "config", "hotkeyeditor.json"));

    private HotkeyEditorForm? _form;

    /// <param name="actions">
    ///     The actions and scripts now, asked when they're shown: the actions' catalog holds the one that opens this.
    /// </param>
    /// <param name="pause">
    ///     The hotkeys, asked when the window opens: they read the actions' catalog, which holds this one's.
    /// </param>
    public HotkeyEditorWindowService(
        Func<IReadOnlyCollection<IAppAction>> actions,
        HotkeyConfigService config,
        Func<IHotkeyPause> pause,
        ConfigEditorWindowService configEditor,
        AppIconService appIcon,
        HelpWindowService help)
    {
        _actions = actions;
        _config = config;
        _pause = pause;
        _configEditor = configEditor;
        _appIcon = appIcon;
        _help = help;
    }

    public void Open()
    {
        if (_form is null)
        {
            _form = new HotkeyEditorForm { Icon = _appIcon.Current };
            _form.FormClosed += Form_FormClosed;
            _help.OpenOnF1(_form, () => HelpTopics.HotkeyEditor);
            new HotkeyEditorPresenter(
                _form,
                new HotkeyFileStore(_config, _actions),
                new HotkeyShortcutChecker(),
                _pause(),
                Actions,
                () => _configEditor.Open(_config.FilePath),
                _settings).Start();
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

    private List<HotkeyActionModel> Actions() =>
    [
        .. _actions().Select(action => new HotkeyActionModel(
            action.Name,
            ActionHelp.DescriptionOf(action.Name)
                ?? (action is ScriptAction ? $"Runs the script config\\scripts\\{action.Name}.mts" : string.Empty),
            action.DefaultShortcut,
            HotkeyCategories.Of(action.Name, action is ScriptAction))),
    ];

    private void Form_FormClosed(object? sender, FormClosedEventArgs e)
    {
        _form = null;
    }
}
