namespace CincoVertice.MyTools.Ui.VideoEditor.Interfaces;

/// <summary>Records the microphone into a sound file, for a voice over the video.</summary>
public interface IVoiceRecorder : IDisposable
{
    /// <summary>
    ///     Starts recording into this WAV file, replacing it; done once it records. A
    ///     <see cref="Models.VideoException"/> says why it can't: no microphone, or Windows doesn't let apps use it.
    /// </summary>
    Task StartAsync(string path);

    /// <summary>Stops recording, the file complete. Nothing when it isn't recording.</summary>
    Task StopAsync();
}
