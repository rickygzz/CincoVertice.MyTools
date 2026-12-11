using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.VideoEditor.Presenters;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Help.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;
using CincoVertice.MyTools.Ui.Win.Shell.Services;
using CincoVertice.MyTools.Ui.Win.Snipping.Services;
using CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor.Actions;

/// <summary>
///     Opens a new video editor window, on the screen with the pointer. Each run opens another; each disposes itself
///     and its video when closed. No default shortcut, as the regex tester: Ctrl+Alt and a letter is AltGr on many
///     keyboard layouts.
/// </summary>
public sealed class OpenVideoEditorAction : IAppAction
{
    private readonly AppIconService _appIcon;
    private readonly HelpWindowService _help;
    private readonly RecordingSettingsService _recordingSettings;
    private readonly VideoDrawingEditor _drawingEditor;
    private readonly JsonFileVideoEditorSettingsStore _settings =
        new(Path.Combine(AppContext.BaseDirectory, "config", "videoeditor.json"));

    public OpenVideoEditorAction(
        AppIconService appIcon,
        HelpWindowService help,
        RecordingSettingsService recordingSettings,
        VideoDrawingEditor drawingEditor)
    {
        _appIcon = appIcon;
        _help = help;
        _recordingSettings = recordingSettings;
        _drawingEditor = drawingEditor;
    }

    public string Name => "OpenVideoEditor";

    public string? DefaultShortcut => null;

    public Task ExecuteAsync() => OpenAsync(null);

    /// <summary>Opens a window, with this video in it when one is given.</summary>
    public async Task OpenAsync(string? path)
    {
        var form = new VideoEditorForm(_drawingEditor) { Icon = _appIcon.Current };
        var presenter = new VideoEditorPresenter(
            form,
            new WindowsVideoSource(() => _recordingSettings.Load().Settings),
            _settings,
            new MicrophoneRecorder());

        form.FormClosed += (_, _) => presenter.Dispose();
        _help.OpenOnF1(form, () => HelpTopics.VideoEditor);
        presenter.Start();
        form.CenterOnCursorScreen();
        form.ActivateWhenShown();
        form.Show();

        if (path is not null)
        {
            await presenter.OpenAsync(path);
        }
    }
}
