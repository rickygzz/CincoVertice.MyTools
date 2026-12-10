namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>How a part of the second track is to be seen and heard: its sound, and its corner when shown small (null: the whole picture).</summary>
public sealed record VideoOverlayLookModel(int Index, VideoOverlaySound Sound, VideoInsetModel? Inset);
