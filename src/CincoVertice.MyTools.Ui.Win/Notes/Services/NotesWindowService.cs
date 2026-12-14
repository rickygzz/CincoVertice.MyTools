using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Notes.Presenters;
using CincoVertice.MyTools.Ui.Notes.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Help.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Services;

namespace CincoVertice.MyTools.Ui.Win.Notes.Services;

/// <summary>
///     The one notes window: asking for it while it's open brings it to the front. Its notes are files in the notes
///     folder next to the exe; which are open, in config\notes.json.
/// </summary>
public sealed class NotesWindowService
{
    private readonly AppIconService _appIcon;
    private readonly HelpWindowService _help;

    private NotesForm? _form;
    private NotesPresenter? _presenter;

    public NotesWindowService(AppIconService appIcon, HelpWindowService help)
    {
        _appIcon = appIcon;
        _help = help;
    }

    public static string Folder => Path.Combine(AppContext.BaseDirectory, "notes");

    public void Open()
    {
        if (_form is null)
        {
            _form = new NotesForm { Icon = _appIcon.Current };
            _form.FormClosed += Form_FormClosed;
            _help.OpenOnF1(_form, () => HelpTopics.Notes);
            _form.GuideRequested += Form_GuideRequested;
            _form.CenterOnCursorScreen();
            _presenter = new NotesPresenter(
                _form,
                new DiskNoteFiles(),
                new JsonFileNotesSettingsStore(Path.Combine(AppContext.BaseDirectory, "config", "notes.json")),
                Folder,
                pdf: new PrintedNotePdfWriter());
            _presenter.Start();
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

    /// <summary>The notes window, shown with a new note to type in.</summary>
    public void OpenNew()
    {
        Open();
        _presenter?.NewNote();
    }

    // Its Help menu: the guide at the place chosen, on top as the notes window is, as F1 opens it
    private void Form_GuideRequested(object? sender, string topic) => _help.Open(topic, _form);

    private void Form_FormClosed(object? sender, FormClosedEventArgs e)
    {
        _form = null;
        _presenter = null;
    }
}
