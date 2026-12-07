using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Interfaces;

/// <summary>
///     The edit playing, with its sound, from <see cref="IVideoSource.Play"/>; the presenter reads it on the view's
///     timer. Disposing it stops it. The texts aren't in its frames: the view draws them.
/// </summary>
public interface IVideoPlayback : IDisposable
{
    /// <summary>Where it is, in times of the result, as the timeline shows them.</summary>
    TimeSpan Position { get; }

    /// <summary>True once it played to the end, or failed (<see cref="Problem"/>).</summary>
    bool IsEnded { get; }

    /// <summary>Why it stopped, when Windows couldn't play it; null otherwise.</summary>
    string? Problem { get; }

    /// <summary>Goes on playing from this time of the result.</summary>
    void Seek(TimeSpan output);

    /// <summary>The newest frame not taken yet; null when none came since.</summary>
    VideoFrameModel? TakeFrame();
}
