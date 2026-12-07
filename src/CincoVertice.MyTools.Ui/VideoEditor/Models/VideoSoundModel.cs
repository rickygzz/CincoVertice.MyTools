namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     A sound file played with the video, such as music or a voice over it: from <paramref name="Start"/> to
///     <paramref name="End"/> of the result (as the timeline shows, so cuts don't move it), from
///     <paramref name="FileStart"/> into the file on, at <paramref name="Volume"/> (1 as the file is, 0 silent).
/// </summary>
/// <param name="FileLength">How long the whole file is, which the sound can't play past.</param>
public sealed record VideoSoundModel(
    string Path,
    TimeSpan Start,
    TimeSpan End,
    TimeSpan FileStart,
    TimeSpan FileLength,
    double Volume = 1)
{
    public string Name => System.IO.Path.GetFileName(Path);
}
