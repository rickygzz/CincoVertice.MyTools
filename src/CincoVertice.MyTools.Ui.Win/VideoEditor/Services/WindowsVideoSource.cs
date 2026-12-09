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
///     composition of a copy of that clip per part, each trimmed to it (a part at another speed is written as a
///     video of its own first, without sound, by <see cref="VideoSpeedRenderer"/>), with each text over them as a
///     picture of the video's size on an overlay layer (a PNG's transparency is kept, measured), and each sound as a
///     background audio track, delayed to its start and trimmed to the part of its file it plays; the drawings as the
///     texts, on a layer under theirs. A GIF is made from
///     that saved as an MP4 first, as a recording's is, with recording.cfg's rate and width.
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

            // The composition can be shorter than the file (sound past the last picture): pictures stop there
            TimeSpan duration = whole.Duration > TimeSpan.Zero && whole.Duration < clip.OriginalDuration
                ? whole.Duration
                : clip.OriginalDuration;

            return new VideoInfoModel(path, duration, _size.Width, _size.Height, framesPerSecond);
        }
        catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException
            or ArgumentException)
        {
            throw new VideoException(Reason(ex), ex);
        }
    }

    public IVideoPlayback Play(VideoEditModel edit, TimeSpan from, int maxWidth, int maxHeight)
    {
        MediaClip clip = _clip ?? throw new InvalidOperationException("No video is open.");
        double scale = Math.Min(1, Math.Min((double)maxWidth / _size.Width, (double)maxHeight / _size.Height));
        var playback = new WindowsVideoPlayback(
            edit.Segments,
            from,
            Math.Max(2, (int)(_size.Width * scale)),
            Math.Max(2, (int)(_size.Height * scale)));

        _ = playback.StartAsync(async () =>
        {
            // Every part at its own speed, which the player changes; the sounds placed in that composition's times
            MediaComposition composition = Composition(clip, edit.Segments, new Dictionary<int, MediaClip>(), edit.VideoVolume);
            IReadOnlyList<VideoSoundModel> sounds =
            [
                .. VideoSounds.Kept(edit.Sounds, VideoCuts.LengthOf(edit.Segments)).Select(sound => sound with
                {
                    Start = VideoCuts.UnspedOf(edit.Segments, sound.Start),
                    End = VideoCuts.UnspedOf(edit.Segments, sound.End),
                }),
            ];
            await AddSoundsAsync(composition, sounds);

            return composition;
        });

        return playback;
    }

    public async Task<TimeSpan> SoundLengthAsync(string path)
    {
        try
        {
            StorageFile file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(path));
            BackgroundAudioTrack track = await BackgroundAudioTrack.CreateFromFileAsync(file);

            if (track.OriginalDuration <= TimeSpan.Zero)
            {
                throw new VideoException("it has no sound.");
            }

            return track.OriginalDuration;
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
                Inside(whole, time),
                maxWidth,
                maxHeight,
                VideoFramePrecision.NearestFrame);

            return await BytesOf(image);
        }
        catch (Exception ex) when (ex is COMException or ArgumentException)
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
                using ImageStream image = await whole.GetThumbnailAsync(
                    Inside(whole, time),
                    width,
                    height,
                    VideoFramePrecision.NearestFrame);
                bytes.Add(await BytesOf(image));
            }

            return bytes;
        }
        catch (Exception ex) when (ex is COMException or ArgumentException)
        {
            throw new VideoException(Reason(ex), ex);
        }
    }

    // A time Windows takes a picture at: it refuses one outside the composition (ArgumentException, "outside of the
    // composition bounds"), whose length can be under the file's, as when its sound goes on after its pictures
    private static TimeSpan Inside(MediaComposition composition, TimeSpan time)
    {
        TimeSpan last = composition.Duration - TimeSpan.FromMilliseconds(1);

        return time < TimeSpan.Zero || last <= TimeSpan.Zero ? TimeSpan.Zero : time > last ? last : time;
    }

    public async Task ExportAsync(
        VideoEditModel edit,
        string path,
        IProgress<double> progress,
        CancellationToken cancellationToken)
    {
        MediaClip clip = _clip ?? throw new InvalidOperationException("No video is open.");
        string workFolder = Path.Combine(Path.GetTempPath(), "MyTools-video-" + Guid.NewGuid().ToString("N"));
        bool isGif = path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase);

        // Each step of the save, a part at another speed, the video, then the GIF, an equal share of the progress;
        // reported where the save started, as IVideoSource says, whichever thread Windows reports on
        int spedCount = edit.Segments.Count(segment => segment.Speed != 1);
        int steps = spedCount + 1 + (isGif ? 1 : 0);
        int step = 0;
        SynchronizationContext? context = SynchronizationContext.Current;
        void Report(double percent)
        {
            double overall = (100.0 * step + Math.Clamp(percent, 0, 100)) / steps;

            if (context is null)
            {
                progress.Report(overall);
            }
            else
            {
                context.Post(_ => progress.Report(overall), null);
            }
        }

        try
        {
            Directory.CreateDirectory(workFolder);
            var spedParts = new Dictionary<int, MediaClip>();

            for (int index = 0; index < edit.Segments.Count; index++)
            {
                VideoSegmentModel segment = edit.Segments[index];

                if (segment.Speed == 1)
                {
                    continue;
                }

                string partPath = Path.Combine(workFolder, $"part{index}.mp4");
                await VideoSpeedRenderer.WriteAsync(clip, segment, _size, _frameRate, partPath, Report, cancellationToken);
                spedParts[index] = await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(partPath));
                step++;
            }

            TimeSpan length = VideoCuts.LengthOf(edit.Segments);
            MediaComposition composition = Composition(clip, edit.Segments, spedParts, edit.VideoVolume);
            await AddDrawingsAsync(composition, VideoDrawings.Kept(edit.Drawings, length), edit.Segments, workFolder);
            await AddTextsAsync(composition, VideoTexts.Kept(edit.Texts, length), workFolder);
            IReadOnlyList<VideoSoundModel> sounds = isGif ? [] : VideoSounds.Kept(edit.Sounds, length);
            await AddSoundsAsync(composition, sounds);

            // Without audio when nothing is heard: an empty audio track is refused by some players
            bool withAudio = (clip.EmbeddedAudioTracks.Count > 0 && edit.VideoVolume > 0)
                || sounds.Any(sound => sound.Volume > 0);
            await AtomicFile.WriteAsync(path, async temporaryPath =>
            {
                if (isGif)
                {
                    // From the video saved first: a composition's frames come right one at a time but without its
                    // texts, and with them when asked for several at once, but all as the first one (measured)
                    string video = Path.Combine(workFolder, "video.mp4");
                    await RenderAsync(composition, video, withAudio: false, Report, cancellationToken);
                    step++;
                    await RecordingFileStore.WriteGifAsync(video, temporaryPath, _gifSettings(), Report, cancellationToken);

                    return;
                }

                // Windows takes the container from the extension, which the temporary name hasn't
                string mp4 = temporaryPath + ".mp4";

                try
                {
                    await RenderAsync(composition, mp4, withAudio, Report, cancellationToken);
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
            DeleteFolder(workFolder);
        }
    }

    public void Dispose()
    {
        // Windows' objects hold the file until they're collected; nothing of ours to free
        _clip = null;
        _whole = null;
    }

    // Encodes the composition as an MP4 at the video's own size and rate
    private async Task RenderAsync(
        MediaComposition composition,
        string mp4,
        bool withAudio,
        Action<double> report,
        CancellationToken cancellationToken)
    {
        File.Create(mp4).Dispose();
        StorageFile file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(mp4));

        // A quality for the height: Auto leaves the profile incomplete for a composition (0xC00D6D60, measured)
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

        if (!withAudio)
        {
            profile.Audio = null;
        }

        TranscodeFailureReason result = await composition
            .RenderToFileAsync(file, MediaTrimmingPreference.Precise, profile)
            .AsTask(cancellationToken, new Progress<double>(report));

        if (result != TranscodeFailureReason.None)
        {
            throw new VideoException($"Windows couldn't encode it ({result}).");
        }
    }

    /// <summary>
    ///     A copy of the clip for each part, trimmed to it, one after the other; a part at another speed is its own video,
    ///     written before.
    /// </summary>
    private static MediaComposition Composition(
        MediaClip clip,
        IReadOnlyList<VideoSegmentModel> segments,
        IReadOnlyDictionary<int, MediaClip> spedParts,
        double volume)
    {
        var composition = new MediaComposition();

        for (int index = 0; index < segments.Count; index++)
        {
            if (spedParts.TryGetValue(index, out MediaClip? sped))
            {
                composition.Clips.Add(sped);

                continue;
            }

            VideoSegmentModel segment = segments[index];
            MediaClip part = clip.Clone();
            part.TrimTimeFromStart = segment.Start;
            part.TrimTimeFromEnd = clip.OriginalDuration - segment.End;
            part.Volume = volume;
            composition.Clips.Add(part);
        }

        return composition;
    }

    // Each sound as a track of its own, from its start in the result, trimmed to the part of its file it plays
    private static async Task AddSoundsAsync(MediaComposition composition, IReadOnlyList<VideoSoundModel> sounds)
    {
        foreach (VideoSoundModel sound in sounds)
        {
            StorageFile file;

            try
            {
                file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(sound.Path));
            }
            catch (FileNotFoundException ex)
            {
                throw new VideoException($"the sound {sound.Name} isn't there any more.", ex);
            }

            BackgroundAudioTrack track = await BackgroundAudioTrack.CreateFromFileAsync(file);
            TimeSpan played = sound.End - sound.Start;
            track.Delay = sound.Start;
            track.TrimTimeFromStart = sound.FileStart;
            track.TrimTimeFromEnd = Max(TimeSpan.Zero, track.OriginalDuration - sound.FileStart - played);
            track.Volume = sound.Volume;
            composition.BackgroundAudioTracks.Add(track);
        }
    }

    private static TimeSpan Max(TimeSpan first, TimeSpan second) => first > second ? first : second;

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

    // Each drawing as a picture of the whole frame, as the snip editor draws it, on a layer under the texts' one. A blur
    // takes its color from the frame where its drawing starts
    private async Task AddDrawingsAsync(
        MediaComposition composition,
        IReadOnlyList<VideoDrawingModel> drawings,
        IReadOnlyList<VideoSegmentModel> segments,
        string folder)
    {
        if (drawings.Count == 0)
        {
            return;
        }

        Directory.CreateDirectory(folder);
        var layer = new MediaOverlayLayer();

        for (int index = 0; index < drawings.Count; index++)
        {
            VideoDrawingModel drawing = drawings[index];
            string png = Path.Combine(folder, $"drawing{index}.png");

            using (Bitmap under = await UnderDrawingAsync(drawing, segments))
            using (var image = new Bitmap(_size.Width, _size.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (var graphics = Graphics.FromImage(image))
                {
                    AnnotationRenderer.Draw(graphics, drawing.Annotations, under);
                }

                image.Save(png, System.Drawing.Imaging.ImageFormat.Png);
            }

            StorageFile file = await StorageFile.GetFileFromPathAsync(png);
            MediaClip clip = await MediaClip.CreateFromImageFileAsync(file, drawing.End - drawing.Start);
            layer.Overlays.Add(new MediaOverlay(clip, new Windows.Foundation.Rect(0, 0, _size.Width, _size.Height), 1)
            {
                Delay = drawing.Start,
            });
        }

        composition.OverlayLayers.Add(layer);
    }

    // The frame where a drawing starts, for its blurs; without blurs, nothing reads it
    private async Task<Bitmap> UnderDrawingAsync(VideoDrawingModel drawing, IReadOnlyList<VideoSegmentModel> segments)
    {
        if (!drawing.Annotations.OfType<BlurAnnotationModel>().Any())
        {
            return new Bitmap(1, 1);
        }

        (int index, TimeSpan source) = VideoCuts.At(segments, drawing.Start);
        TimeSpan last = segments[index].End - TimeSpan.FromMilliseconds(1);
        byte[] bytes = await FrameAtAsync(source > last ? last : source, _size.Width, _size.Height);
        using var stream = new MemoryStream(bytes);
        using Image decoded = Image.FromStream(stream);

        return new Bitmap(decoded, _size);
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
