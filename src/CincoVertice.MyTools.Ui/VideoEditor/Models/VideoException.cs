namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A video that can't be opened or saved, with why, in words the user reads.</summary>
public sealed class VideoException : Exception
{
    public VideoException(string message)
        : base(message)
    {
    }

    public VideoException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
