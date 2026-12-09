using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Interfaces;

/// <summary>
///     Keeps the folders the video editor opened from last, so the next Open starts there, in any window, even after a
///     restart.
/// </summary>
public interface IVideoEditorSettingsStore
{
    /// <summary>What was saved last; null when there's nothing, or it can't be read.</summary>
    VideoEditorSettingsModel? Load();

    /// <summary>Saves it. A failure only loses it: it never stops the window.</summary>
    void Save(VideoEditorSettingsModel settings);
}
