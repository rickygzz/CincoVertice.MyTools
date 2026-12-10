namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     A stretch of the result that fades from or to black, the video's sound with it: from <paramref name="Start"/> to
///     <paramref name="End"/>, darkening along the ramp from <paramref name="RampStart"/> to <paramref name="RampEnd"/>
///     (the part's whole fade, of which this is all, or what shows of it). A fade in is black at the ramp's start, a fade
///     out at its end. <paramref name="FadesSounds"/> when it's at the start or the end of the whole video: the sounds
///     added fade with it then, and not at a fade between two parts.
/// </summary>
public sealed record VideoFadeModel(
    TimeSpan Start,
    TimeSpan End,
    TimeSpan RampStart,
    TimeSpan RampEnd,
    bool IsIn,
    bool FadesSounds);
