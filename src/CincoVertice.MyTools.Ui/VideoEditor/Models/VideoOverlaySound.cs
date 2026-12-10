namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>What is heard while a part of the second track plays.</summary>
public enum VideoOverlaySound
{
    /// <summary>Its own sound only: the first track's is silent meanwhile.</summary>
    Own,

    /// <summary>Its sound and the first track's, together.</summary>
    Both,

    /// <summary>The first track's sound only: its own is silent.</summary>
    FirstTrack,
}
