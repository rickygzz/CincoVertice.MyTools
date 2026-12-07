namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>Which of the editor's commands can be used now.</summary>
public sealed record VideoCommandsModel(
    bool CanPlay,
    bool CanSplit,
    bool CanDelete,
    bool CanUndo,
    bool CanRedo,
    bool CanExport,
    bool CanAddText = false);
