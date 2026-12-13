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
            _form.CenterOnCursorScreen();
            new NotesPresenter(
                _form,
                new DiskNoteFiles(),
                new JsonFileNotesSettingsStore(Path.Combine(AppContext.BaseDirectory, "config", "notes.json")),
                Folder).Start();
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
