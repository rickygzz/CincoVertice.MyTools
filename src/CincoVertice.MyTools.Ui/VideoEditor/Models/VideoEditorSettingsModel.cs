namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     Where the video editor's dialogs start: the folders of the video and of the sound opened last; and what the save
///     dialog chose last.
/// </summary>
public sealed record VideoEditorSettingsModel(string OpenFolder, string SoundFolder)
{
    /// <summary>What the save dialog chose last; null before the first save.</summary>
    public VideoSaveChoicesModel? SaveChoices { get; init; }
}
