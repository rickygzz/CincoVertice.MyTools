using CincoVertice.MyTools.Ui.Snipping.Interfaces;
using CincoVertice.MyTools.Ui.Snipping.Models;
using CincoVertice.MyTools.Ui.Snipping.Presenters;
using CincoVertice.MyTools.Ui.Win.Snipping;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

/// <summary>
///     Draws over a video's frame with the snip editor itself, in its overlay mode: every tool, with the same settings
///     and colors as snips, but no crop, clipboard or saving. Closing it, or Done, gives back what's drawn.
/// </summary>
public sealed class VideoDrawingEditor
{
    public const string Title = "Draw over the video";

    private readonly ISnipEditorSettingsStore _settingsStore;
    private readonly ITextRecognizer _textRecognizer;

    public VideoDrawingEditor(ISnipEditorSettingsStore settingsStore, ITextRecognizer textRecognizer)
    {
        _settingsStore = settingsStore;
        _textRecognizer = textRecognizer;
    }

    /// <param name="frame">The frame drawn over, at the video's size; the editor owns it and disposes it.</param>
    /// <param name="annotations">What is drawn already, in the frame's pixels.</param>
    /// <returns>What is drawn when the window closes.</returns>
    public IReadOnlyList<AnnotationModel> Edit(IWin32Window owner, Bitmap frame, IReadOnlyList<AnnotationModel> annotations)
    {
        using var form = new SnipEditorForm(frame, Title);
        var presenter = new SnipEditorPresenter(form, TimeProvider.System, _settingsStore, _textRecognizer, annotations);
        presenter.Start();
        form.ShowDialog(owner);

        return presenter.Annotations;
    }
}
