using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.Snipping.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Interfaces;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using CincoVertice.MyTools.Ui.Win.Snipping.Services;
using Windows.Graphics.Imaging;
using Windows.Media.Editing;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;
using Windows.Storage.Streams;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

/// <summary>
///     A video read and saved with Windows' own editing (<see cref="MediaComposition"/>), which plays what Windows
///     plays and encodes H.264 with the graphics card when it can. Frames come from the file as one clip; a save is a
///     composition of a copy of that clip per part, each trimmed to it, with each text over them as a
///     picture of the video's size on an overlay layer (a PNG's transparency is kept, measured). GIFs are made as recordings' are, with
///     recording.cfg's rate and width.
/// </summary>
public sealed class WindowsVideoSource : IVideoSource
{
    private readonly Func<RecordingSettingsModel> _gifSettings;
    private MediaClip? _clip;
    private MediaComposition? _whole;
    private Size _size;
    private (uint Numerator, uint Denominator) _frameRate = (30, 1);

    /// <param name="gifSettings">Reads the GIF's rate and width, at each save.</param>
    public WindowsVideoSource(Func<RecordingSettingsModel> gifSettings)
    {
        _gifSettings = gifSettings;
    }

    public async Task<VideoInfoModel> OpenAsync(string path)
    {
        try
        {
            StorageFile file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(path));
            MediaClip clip = await MediaClip.CreateFromFileAsync(file);
            VideoEncodingProperties properties = clip.GetVideoEncodingProperties();

            if (properties.Width == 0 || properties.Height == 0 || clip.OriginalDuration <= TimeSpan.Zero)
            {
                throw new VideoException("it has no pictures.");
            }

            var whole = new MediaComposition();
            whole.Clips.Add(clip);
            _clip = clip;
            _whole = whole;
            _size = new Size((int)properties.Width, (int)properties.Height);
            _frameRate = properties.FrameRate.Denominator == 0 || properties.FrameRate.Numerator == 0
                ? (30, 1)
                : (properties.FrameRate.Numerator, properties.FrameRate.Denominator);
            double framesPerSecond = properties.FrameRate.Denominator == 0
                ? 30
                : (double)properties.FrameRate.Numerator / properties.FrameRate.Denominator;

            return new VideoInfoModel(path, clip.OriginalDuration, _size.Width, _size.Height, framesPerSecond);
        }
        catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException
            or ArgumentException)
        {
            throw new VideoException(Reason(ex), ex);
        }
    }

    public async Task<byte[]> FrameAtAsync(TimeSpan time, int maxWidth, int maxHeight)
    {
        MediaComposition whole = _whole ?? throw new InvalidOperationException("No video is open.");

        try
        {
            using ImageStream image = await whole.GetThumbnailAsync(
                time,
                maxWidth,
                maxHeight,
                VideoFramePrecision.NearestFrame);

            return await BytesOf(image);
        }
        catch (COMException ex)
        {
            throw new VideoException(Reason(ex), ex);
        }
    }

    public async Task<IReadOnlyList<byte[]>> FramesAtAsync(IReadOnlyList<TimeSpan> times, int height)
    {
        MediaComposition whole = _whole ?? throw new InvalidOperationException("No video is open.");
        int width = Math.Max(1, _size.Width * height / Math.Max(1, _size.Height));

        try
        {
            // One at a time: GetThumbnailsAsync gives the first time's frame for all of times far apart (measured),
            // though it's right for times close together, as a GIF's
            var bytes = new List<byte[]>(times.Count);

            foreach (TimeSpan time in times)
            {
                using ImageStream image = await whole.GetThumbnailAsync(time, width, height, VideoFramePrecision.NearestFrame);
                bytes.Add(await BytesOf(image));
            }

            return bytes;
        }
        catch (COMException ex)
        {
            throw new VideoException(Reason(ex), ex);
        }
    }

    public async Task ExportAsync(
        VideoEditModel edit,
        string path,
        IProgress<double> progress,
        CancellationToken cancellationToken)
    {
        MediaClip clip = _clip ?? throw new InvalidOperationException("No video is open.");
        MediaComposition composition = Composition(clip, edit.Segments);
        string textFolder = Path.Combine(Path.GetTempPath(), "MyTools-video-texts-" + Guid.NewGuid().ToString("N"));

        // Reported where the save started, as IVideoSource says, whichever thread Windows reports on
        SynchronizationContext? context = SynchronizationContext.Current;
        void Report(double percent)
        {
            if (context is null)
            {
                progress.Report(percent);
            }
            else
            {
                context.Post(_ => progress.Report(percent), null);
            }
        }

        try
        {
            await AddTextsAsync(composition, VideoTexts.Kept(edit.Texts, VideoCuts.LengthOf(edit.Segments)), textFolder);
            await AtomicFile.WriteAsync(path, async temporaryPath =>
            {
                if (path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
                {
                    await RecordingFileStore.WriteGifAsync(
                        composition,
                        _size,
                        temporaryPath,
                        _gifSettings(),
                        Report,
                        cancellationToken);

                    return;
                }

                // Windows takes the container from the extension, which the temporary name hasn't
                string mp4 = temporaryPath + ".mp4";

                try
                {
                    File.Create(mp4).Dispose();
                    StorageFile file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(mp4));
                    // A quality for the height, at the video's own size and rate: Auto leaves the profile
                    // incomplete for a composition (0xC00D6D60, measured)
                    MediaEncodingProfile profile = MediaEncodingProfile.CreateMp4(_size.Height switch
                    {
                        <= 240 => VideoEncodingQuality.Qvga,
                        <= 480 => VideoEncodingQuality.Vga,
                        <= 720 => VideoEncodingQuality.HD720p,
                        _ => VideoEncodingQuality.HD1080p,
                    });
                    profile.Video.Width = (uint)_size.Width;
                    profile.Video.Height = (uint)_size.Height;
                    profile.Video.FrameRate.Numerator = _frameRate.Numerator;
                    profile.Video.FrameRate.Denominator = _frameRate.Denominator;

                    // Without audio when the file has none: an empty audio track is refused by some players
                    if (clip.EmbeddedAudioTracks.Count == 0)
                    {
                        profile.Audio = null;
                    }

                    TranscodeFailureReason result = await composition
                        .RenderToFileAsync(file, MediaTrimmingPreference.Precise, profile)
                        .AsTask(cancellationToken, new Progress<double>(Report));

                    if (result != TranscodeFailureReason.None)
                    {
                        throw new VideoException($"Windows couldn't encode it ({result}).");
                    }

                    File.Move(mp4, temporaryPath, overwrite: true);
                }
                finally
                {
                    File.Delete(mp4);
                }
            });
        }
        catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException)
        {
            throw new VideoException(Reason(ex), ex);
        }
        finally
        {
            DeleteFolder(textFolder);
        }
    }

    public void Dispose()
    {
        // Windows' objects hold the file until they're collected; nothing of ours to free
        _clip = null;
        _whole = null;
    }

    /// <summary>A copy of the clip for each part, trimmed to it, one after the other.</summary>
    internal static MediaComposition Composition(MediaClip clip, IReadOnlyList<VideoSegmentModel> segments)
    {
        var composition = new MediaComposition();

        foreach (VideoSegmentModel segment in segments)
        {
            MediaClip part = clip.Clone();
            part.TrimTimeFromStart = segment.Start;
            part.TrimTimeFromEnd = clip.OriginalDuration - segment.End;
            composition.Clips.Add(part);
        }

        return composition;
    }

    // Each text as a picture of the whole frame, shown from its start for as long as it lasts, on one layer
    private async Task AddTextsAsync(MediaComposition composition, IReadOnlyList<VideoTextModel> texts, string folder)
    {
        if (texts.Count == 0)
        {
            return;
        }

        Directory.CreateDirectory(folder);
        var layer = new MediaOverlayLayer();

        for (int index = 0; index < texts.Count; index++)
        {
            VideoTextModel text = texts[index];
            string png = Path.Combine(folder, $"text{index}.png");

            using (Bitmap image = VideoTextRenderer.Render(text, _size))
            {
                image.Save(png, System.Drawing.Imaging.ImageFormat.Png);
            }

            StorageFile file = await StorageFile.GetFileFromPathAsync(png);
            MediaClip clip = await MediaClip.CreateFromImageFileAsync(file, text.End - text.Start);
            layer.Overlays.Add(new MediaOverlay(clip, new Windows.Foundation.Rect(0, 0, _size.Width, _size.Height), 1)
            {
                Delay = text.Start,
            });
        }

        composition.OverlayLayers.Add(layer);
    }

    // Windows may still hold a picture until its objects are collected: the temporary folder is cleaned up anyway
    private static void DeleteFolder(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static async Task<byte[]> BytesOf(IRandomAccessStream image)
    {
        using var memory = new MemoryStream();
        using Stream stream = image.AsStreamForRead();
        await stream.CopyToAsync(memory);

        return memory.ToArray();
    }

    // Windows' messages end with a new line and sometimes say nothing more than a number
    private static string Reason(Exception ex) => ex switch
    {
        FileNotFoundException => "the file isn't there.",
        UnauthorizedAccessException => "it can't be read or written here.",
        COMException com when (uint)com.HResult == 0xC00D36C4 =>
            "its format isn't one Windows plays (an add-on from the Microsoft Store may play it).",
        COMException com when com.Message.Trim().Length == 0 => $"Windows gave error 0x{com.HResult:X8}.",
        _ => ex.Message.Trim().TrimEnd('.') + ".",
    };
}
