using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using CincoVertice.MyTools.Ui.VideoEditor.Interfaces;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using Windows.Graphics.Imaging;
using Windows.Media;
using Windows.Media.Core;
using Windows.Media.Editing;
using Windows.Media.Playback;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

/// <summary>
///     The edit played by Windows' <see cref="MediaPlayer"/>, with its sound: a composition of the parts, each at its
///     own speed, and the sounds, played from its preview stream (<see cref="MediaComposition.GenerateMediaStreamSource()"/>).
///     Windows' editing has no speed, so a part at another speed is played at that rate (its sounds too, meanwhile).
///     Frames are copied as they come (frame server mode) onto a surface of the size asked, and kept for
///     <see cref="TakeFrame"/>: about 30 a second, measured without a window. Windows calls on its own threads.
/// </summary>
public sealed class WindowsVideoPlayback : IVideoPlayback
{
    private readonly object _gate = new();
    private readonly IReadOnlyList<VideoSegmentModel> _segments;
    private readonly TimeSpan _length;
    private readonly MediaPlayer _player;
    private readonly VideoFrame _surface;

    // Where it's asked to play from, until Windows has opened the stream
    private TimeSpan _start;
    private VideoFrameModel? _frame;
    private volatile bool _isOpen;
    private volatile bool _isEnded;
    private bool _isCopying;

    // Frames are dropped from a jump until Windows has made it: the one shown before comes first
    private volatile bool _isSeeking;
    private volatile bool _isDisposed;
    private volatile string? _problem;

    /// <param name="segments">The parts, as the composition played has them, each at its own speed.</param>
    internal WindowsVideoPlayback(IReadOnlyList<VideoSegmentModel> segments, TimeSpan from, int width, int height)
    {
        _segments = segments;
        _length = VideoCuts.LengthOf(segments);
        _start = from;
        _surface = VideoFrame.CreateAsDirect3D11SurfaceBacked(
            Windows.Graphics.DirectX.DirectXPixelFormat.B8G8R8A8UIntNormalized,
            Math.Max(2, width),
            Math.Max(2, height));
        _player = new MediaPlayer { IsVideoFrameServerEnabled = true, AutoPlay = false };
        _player.MediaOpened += OnMediaOpened;
        _player.MediaEnded += (_, _) => _isEnded = true;
        _player.MediaFailed += (_, e) => Fail(e.ErrorMessage.Trim().Length > 0 ? e.ErrorMessage.Trim() : e.Error.ToString());
        _player.VideoFrameAvailable += OnVideoFrameAvailable;
        _player.PlaybackSession.SeekCompleted += (_, _) => _isSeeking = false;
    }

    public TimeSpan Position
    {
        get
        {
            if (!_isOpen || _isDisposed)
            {
                return _start;
            }

            (int index, TimeSpan output) = VideoCuts.OutputOfUnsped(_segments, _player.PlaybackSession.Position);
            KeepRate(index);

            return _isEnded ? _length : output;
        }
    }

    public bool IsEnded => _isEnded;

    public string? Problem => _problem;

    public void Seek(TimeSpan output)
    {
        _start = output;

        if (!_isOpen || _isDisposed)
        {
            return;
        }

        SeekTo(VideoCuts.UnspedOf(_segments, output));
        KeepRate(VideoCuts.At(_segments, output).Index);

        if (_isEnded && output < _length)
        {
            _isEnded = false;
            _player.Play();
        }
    }

    public VideoFrameModel? TakeFrame()
    {
        lock (_gate)
        {
            VideoFrameModel? frame = _frame;
            _frame = null;

            return frame;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            // A frame being copied disposes the surface once done
            if (!_isCopying)
            {
                _surface.Dispose();
            }
        }

        _player.Pause();
        _player.Dispose();
    }

    /// <summary>Plays what the composition gives once it's made; a failure to make it is the <see cref="Problem"/>.</summary>
    internal async Task StartAsync(Func<Task<MediaComposition>> compose)
    {
        try
        {
            MediaComposition composition = await compose();

            if (!_isDisposed)
            {
                _player.Source = MediaSource.CreateFromMediaStreamSource(composition.GenerateMediaStreamSource());
            }
        }
        catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException
            or VideoException or ObjectDisposedException)
        {
            Fail(ex.Message.Trim());
        }
    }

    private void Fail(string problem)
    {
        _problem = problem.Length > 0 ? problem.TrimEnd('.') + "." : "Windows couldn't play it.";
        _isEnded = true;
    }

    private void OnMediaOpened(MediaPlayer sender, object args)
    {
        if (_isDisposed)
        {
            return;
        }

        SeekTo(VideoCuts.UnspedOf(_segments, _start));
        KeepRate(VideoCuts.At(_segments, _start).Index);
        _isOpen = true;
        sender.Play();
    }

    // To this time of the composition, dropping the frames that come until Windows is there
    private void SeekTo(TimeSpan unsped)
    {
        if (_player.PlaybackSession.Position == unsped)
        {
            return;
        }

        _isSeeking = true;

        lock (_gate)
        {
            _frame = null;
        }

        _player.PlaybackSession.Position = unsped;
    }

    // The part playing at its speed
    private void KeepRate(int index)
    {
        if (index < 0 || index >= _segments.Count)
        {
            return;
        }

        double speed = _segments[index].Speed;

        if (_player.PlaybackSession.PlaybackRate != speed)
        {
            _player.PlaybackSession.PlaybackRate = speed;
        }
    }

    // One copy at a time: a frame that comes meanwhile is skipped, the next one is shown
    private async void OnVideoFrameAvailable(MediaPlayer sender, object args)
    {
        lock (_gate)
        {
            if (_isCopying || _isDisposed || _isSeeking)
            {
                return;
            }

            _isCopying = true;
        }

        try
        {
            sender.CopyFrameToVideoSurface(_surface.Direct3DSurface);
            using SoftwareBitmap bitmap = await SoftwareBitmap.CreateCopyFromSurfaceAsync(
                _surface.Direct3DSurface,
                BitmapAlphaMode.Ignore);
            byte[] pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyToBuffer(pixels.AsBuffer());

            lock (_gate)
            {
                // Not one copied from before a jump that started meanwhile
                if (!_isSeeking)
                {
                    _frame = new VideoFrameModel(bitmap.PixelWidth, bitmap.PixelHeight, pixels);
                }
            }
        }
        catch (Exception ex) when (ex is COMException or ObjectDisposedException or InvalidOperationException)
        {
            // A frame that can't be copied, as while stopping, is skipped
        }
        finally
        {
            lock (_gate)
            {
                _isCopying = false;

                if (_isDisposed)
                {
                    _surface.Dispose();
                }
            }
        }
    }
}
