namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>Where the video editor's dialogs start: the folders of the video and of the sound opened last.</summary>
public sealed record VideoEditorSettingsModel(string OpenFolder, string SoundFolder);
