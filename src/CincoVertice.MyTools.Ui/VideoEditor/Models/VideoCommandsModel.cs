namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>Which of the editor's commands can be used now.</summary>
/// <param name="Speed">
///     The speed of the part Speed would change (the one selected, or else the one at the playhead); null when it can't
///     be used.
/// </param>
public sealed record VideoCommandsModel(
    bool CanPlay,
    bool CanSplit,
    bool CanDelete,
    bool CanUndo,
    bool CanRedo,
    bool CanExport,
    bool CanAddText = false,
    double? Speed = null);
