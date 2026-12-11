using CincoVertice.MyTools.Ui.VideoEditor.Interfaces;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using Windows.Media.Capture;
using Windows.Media.MediaProperties;
using Windows.Storage;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

/// <summary>
///     Records Windows' default microphone into a WAV file with <see cref="MediaCapture"/>, audio only. Desktop apps need
///     Settings > Privacy &amp; security > Microphone to let them; otherwise it says so.
/// </summary>
public sealed class MicrophoneRecorder : IVoiceRecorder
{
    private const string NotAllowed =
        "Windows doesn't let apps use the microphone. Turn on Microphone access, and Let desktop apps access your "
        + "microphone, in Settings > Privacy & security > Microphone.";

    private const string NoMicrophone =
        "No microphone was found. Plug one in, or turn it on in Settings > System > Sound.";

    // MF_E_NO_CAPTURE_DEVICES_AVAILABLE
    private const int NoCaptureDevices = unchecked((int)0xC00DABE0);

    private MediaCapture? _capture;

    public async Task StartAsync(string path)
    {
        await StopAsync();
        var capture = new MediaCapture();

        try
        {
            await capture.InitializeAsync(new MediaCaptureInitializationSettings
            {
                StreamingCaptureMode = StreamingCaptureMode.Audio,
            });
            File.Create(path).Dispose();
            StorageFile file = await StorageFile.GetFileFromPathAsync(path);
            await capture.StartRecordToStorageFileAsync(MediaEncodingProfile.CreateWav(AudioEncodingQuality.High), file);
        }
        catch (Exception ex)
        {
            capture.Dispose();
            TryDelete(path);

            throw ex is UnauthorizedAccessException
                ? new VideoException(NotAllowed)
                : ex.HResult == NoCaptureDevices
                ? new VideoException(NoMicrophone)
                : new VideoException($"Windows can't record from the microphone: {ex.Message.Split('\n')[0].Trim()}");
        }

        _capture = capture;
    }

    public async Task StopAsync()
    {
        if (_capture is not MediaCapture capture)
        {
            return;
        }

        _capture = null;

        try
        {
            await capture.StopRecordAsync();
        }
        finally
        {
            capture.Dispose();
        }
    }

    public void Dispose()
    {
        _capture?.Dispose();
        _capture = null;
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Kept: the user may delete it
        }
        catch (UnauthorizedAccessException)
        {
            // Kept: the user may delete it
        }
    }
}
