using CincoVertice.Common.WinApi.Helpers;
using CincoVertice.MyTools.Ui.FileExplorer.Presenters;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Help.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Services;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

/// <summary>
///     The one file explorer window: asking for it while it's open brings it to the front, on the screen the
///     mouse is on. Its tabs, favorites and size are kept in config\fileexplorer.json; the user's icon
///     associations are config\fileexplorericons.json.
/// </summary>
public sealed class FileExplorerWindowService
{
    /// <summary>Material Icon Theme's icons, shipped next to the exe: its JSON and its SVG files.</summary>
    public static readonly string MaterialIconsFolder = Path.Combine(AppContext.BaseDirectory, "materialicons");

    private readonly AppIconService _appIcon;
    private readonly HelpWindowService _help;

    private FileExplorerForm? _form;
    private FileExplorerPresenter? _presenter;

    public FileExplorerWindowService(AppIconService appIcon, HelpWindowService help)
    {
        _appIcon = appIcon;
        _help = help;
    }

    public void Open()
    {
        if (_form is null)
        {
            var form = new FileExplorerForm { Icon = _appIcon.Current };
            form.FormClosed += Form_FormClosed;
            form.FolderSizesRequested += Form_FolderSizesRequested;
            _help.OpenOnF1(form, () => HelpTopics.FileExplorer);

            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            _presenter = new FileExplorerPresenter(
                form,
                new DiskFileSystem(),
                new ShellFileOperations(() => form.Handle),
                new WindowsFileClipboard(),
                new ShellFileLauncher(),
                new DiskFolderWatcher(),
                new JsonFileExplorerSettingsStore(
                    Path.Combine(AppContext.BaseDirectory, "config", "fileexplorer.json")),
                DefaultFavorites(profile),
                profile,
                new JsonFileIconThemeStore(
                    Path.Combine(MaterialIconsFolder, "material-icons.json"),
                    Path.Combine(MaterialIconsFolder, "icons"),
                    Path.Combine(AppContext.BaseDirectory, "config", "fileexplorericons.json")));
            _form = form;
            _presenter.Start();

            // At the pointer, at the size the session gave it, where the user is looking
            form.MoveToCursorScreen();
            form.ActivateWhenShown();
            form.Show();
        }

        _form.Restore();
        _form.MoveToCursorScreen();
        _form.Activate();
    }

    // A window per folder asked for; it stays when the explorer closes, and opens it again to show something
    private void Form_FolderSizesRequested(object? sender, string e)
    {
        var form = new FolderSizeForm(_form?.IsShownDark ?? DarkMode.IsOn()) { Icon = _appIcon.Current };
        var presenter = new FolderSizePresenter(form, new DiskFolderSizeReader(), e);
        presenter.ShowRequested += (_, path) =>
        {
            Open();
            _presenter?.Navigate(path);
        };
        form.FormClosed += (_, _) => presenter.Dispose();
        _help.OpenOnF1(form, () => HelpTopics.FolderSizes);
        form.CenterOnCursor();
        form.ActivateWhenShown();
        form.Show();
        presenter.Start();
    }

    // Windows Explorer's Quick access, those that are there
    private static IReadOnlyList<string> DefaultFavorites(string profile) =>
    [
        .. new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                Path.Combine(profile, "Downloads"),
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            }
            .Where(folder => folder.Length > 0 && Directory.Exists(folder)),
    ];

    private void Form_FormClosed(object? sender, FormClosedEventArgs e)
    {
        _presenter?.Dispose();
        _form = null;
        _presenter = null;
    }
}
