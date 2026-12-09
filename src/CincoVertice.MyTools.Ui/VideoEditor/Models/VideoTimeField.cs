namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>Which of the time bar's boxes a time was entered in.</summary>
public enum VideoTimeField
{
    /// <summary>The start marker.</summary>
    Start,

    Playhead,

    /// <summary>The end marker.</summary>
    End,

    /// <summary>When the drawing, text or sound selected starts.</summary>
    ItemStart,

    /// <summary>When the drawing, text or sound selected ends.</summary>
    ItemEnd,
}
