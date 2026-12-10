namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>Which of the editor's commands can be used now.</summary>
/// <param name="Speed">
///     The speed of the part Speed would change (the one selected, or else the one at the playhead); null when it can't
///     be used.
/// </param>
/// <param name="Volume">
///     The volume Volume would change: the sound selected's, or else the video's own sound's; null when it can't be used.
/// </param>
/// <param name="IsSoundVolume">True when <paramref name="Volume"/> is a sound's, false when it's the video's.</param>
public sealed record VideoCommandsModel(
    bool CanPlay,
    bool CanSplit,
    bool CanDelete,
    bool CanUndo,
    bool CanRedo,
    bool CanExport,
    double? Speed = null,
    bool CanAddSound = false,
    double? Volume = null,
    bool IsSoundVolume = false,
    bool CanAddDrawing = false,
    bool CanAddVideo = false,
    bool CanFindWaits = false);
