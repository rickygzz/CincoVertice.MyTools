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
///     plays and encodes H.264 with the graphics card when it can. Frames come from each file as one clip (the video
///     opened, and each one added); playing and saving use the two tracks as one (<see cref="VideoTracks.Flattened"/>),
///     a composition of a copy of its file's clip per piece, each trimmed to it, black for a blank (a piece at another
///     speed is written as a video of its own first, without sound, by <see cref="VideoSpeedRenderer"/>), with each drawing over them as a
///     picture of the video's size on an overlay layer (a PNG's transparency is kept, measured), and each sound as a
///     background audio track, delayed to its start and trimmed to the part of its file it plays. A GIF is made from
///     that saved as an MP4 first, as a recording's is, at the save's rate and width (recording.cfg's without options).
/// </summary>
public sealed class WindowsVideoSource : IVideoSource
{
    private readonly Func<RecordingSettingsModel> _gifSettings;
    private MediaClip? _clip;
    private MediaComposition? _whole;
    private string? _path;
    private Size _size;
    private (uint Numerator, uint Denominator) _frameRate = (30, 1);

    // The folders of the faded sounds playing has written, each play its own: an older player may still read its own
    private readonly List<string> _playFolders = [];

    // The videos added to the one opened, by path: each a clip, and a whole composition of its own for its frames
    private readonly Dictionary<string, (MediaClip Clip, MediaComposition Whole, Size Size)> _added = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="gifSettings">Reads the GIF's rate and width, at each save.</param>
    public WindowsVideoSource(Func<RecordingSettingsModel> gifSettings)
    {
        _gifSettings = gifSettings;
    }

    public async Task<VideoInfoModel> OpenAsync(string path)
    {
        (MediaClip clip, MediaComposition whole, VideoInfoModel info, (uint, uint) frameRate) = await ReadAsync(path);
        _clip = clip;
        _whole = whole;
        _path = info.Path;
        _size = new Size(info.Width, info.Height);
        _frameRate = frameRate;
        _added.Clear();

        return info;
    }

    public async Task<VideoInfoModel> AddAsync(string path)
    {
        (MediaClip clip, MediaComposition whole, VideoInfoModel info, _) = await ReadAsync(path);
        _added[info.Path] = (clip, whole, new Size(info.Width, info.Height));

        return info;
    }

    // A video file as a clip, a composition of it alone, what it is, and its frame rate
    private static async Task<(MediaClip Clip, MediaComposition Whole, VideoInfoModel Info, (uint Numerator, uint Denominator) FrameRate)>
        ReadAsync(string path)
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
            (uint, uint) frameRate = properties.FrameRate.Denominator == 0 || properties.FrameRate.Numerator == 0
                ? (30, 1)
                : (properties.FrameRate.Numerator, properties.FrameRate.Denominator);
            double framesPerSecond = properties.FrameRate.Denominator == 0
                ? 30
                : (double)properties.FrameRate.Numerator / properties.FrameRate.Denominator;

            // The composition can be shorter than the file (sound past the last picture): pictures stop there
            TimeSpan duration = whole.Duration > TimeSpan.Zero && whole.Duration < clip.OriginalDuration
                ? whole.Duration
                : clip.OriginalDuration;
            var info = new VideoInfoModel(path, duration, (int)properties.Width, (int)properties.Height, framesPerSecond)
            {
                Bytes = new FileInfo(path).Length,
                Bitrate = properties.Bitrate,
            };

            return (clip, whole, info, frameRate);
        }
        catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException
            or ArgumentException)
        {
            throw new VideoException(Reason(ex), ex);
        }
    }

    // The whole composition of a file and its size: the video opened for null, else one added
    private (MediaComposition Whole, Size Size) WholeOf(string? file) =>
        file is null
            ? (_whole ?? throw new InvalidOperationException("No video is open."), _size)
            : _added.TryGetValue(file, out (MediaClip _, MediaComposition Whole, Size Size) added)
                ? (added.Whole, added.Size)
                : throw new VideoException($"{Path.GetFileName(file)} isn't added to the video.");

    // The clip of a file and its size: the video opened for null, else one added
    private (MediaClip Clip, Size Size) ClipOf(string? file) =>
        file is null
            ? (_clip ?? throw new InvalidOperationException("No video is open."), _size)
            : _added.TryGetValue(file, out (MediaClip Clip, MediaComposition _, Size Size) added)
                ? (added.Clip, added.Size)
                : throw new VideoException($"{Path.GetFileName(file)} isn't added to the video.");

    public IVideoPlayback Play(VideoEditModel edit, TimeSpan from, int maxWidth, int maxHeight)
    {
        _ = _clip ?? throw new InvalidOperationException("No video is open.");
        double scale = Math.Min(1, Math.Min((double)maxWidth / _size.Width, (double)maxHeight / _size.Height));
        IReadOnlyList<VideoSegmentModel> pieces = VideoTracks.Flattened(edit.Segments, edit.Overlays);
        var playback = new WindowsVideoPlayback(
            pieces,
            from,
            Math.Max(2, (int)(_size.Width * scale)),
            Math.Max(2, (int)(_size.Height * scale)));

        _ = playback.StartAsync(async () =>
        {
            // Every piece at its own speed, which the player changes; the rest placed in that composition's times
            TimeSpan TimeOf(TimeSpan time) => VideoCuts.UnspedOf(pieces, time);
            IReadOnlyList<VideoFadeModel> fades = VideoFades.Of(edit);
            var faded = new List<FadedSound>();
            MediaComposition composition = Composition(
                pieces, new Dictionary<int, MediaClip>(), edit.VideoVolume, fades, isUnsped: true, faded);
            AddLayered(composition, edit.Overlays, new Dictionary<int, MediaClip>(), TimeOf, edit.VideoVolume, _size);
            await AddSoundsAsync(composition, VideoSounds.Kept(edit.Sounds, VideoCuts.LengthOf(pieces)), TimeOf, fades, faded);
            await AddFadedAsync(composition, faded, NewPlayFolder());
            AddFades(composition, fades, TimeOf, _size);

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

    public async Task<byte[]> FrameAtAsync(string? file, TimeSpan time, int maxWidth, int maxHeight)
    {
        (MediaComposition whole, Size size) = WholeOf(file);

        // In the file's own proportions, as large as fits: a video added may have others than the size asked
        double scale = Math.Min((double)maxWidth / Math.Max(1, size.Width), (double)maxHeight / Math.Max(1, size.Height));

        try
        {
            using ImageStream image = await whole.GetThumbnailAsync(
                Inside(whole, time),
                Math.Max(1, (int)Math.Round(size.Width * scale)),
                Math.Max(1, (int)Math.Round(size.Height * scale)),
                VideoFramePrecision.NearestFrame);

            return await BytesOf(image);
        }
        catch (Exception ex) when (ex is COMException or ArgumentException)
        {
            throw new VideoException(Reason(ex), ex);
        }
    }

    public async Task<IReadOnlyList<byte[]>> FramesAtAsync(string? file, IReadOnlyList<TimeSpan> times, int height)
    {
        (MediaComposition whole, Size size) = WholeOf(file);
        int width = Math.Max(1, size.Width * height / Math.Max(1, size.Height));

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

    public Task<VideoWaveformModel?> WaveformAsync(string path, CancellationToken cancellationToken) =>
        Task.Run(() => AudioPeakReader.PeaksOf(path, VideoWaveformModel.DefaultPeaksPerSecond, cancellationToken), cancellationToken);

    public async Task<IReadOnlyList<byte[]>> GreysAtAsync(
        IReadOnlyList<TimeSpan> times,
        int width,
        int height,
        IProgress<double> progress,
        CancellationToken cancellationToken)
    {
        string path = _path ?? throw new InvalidOperationException("No video is open.");
        SynchronizationContext? context = SynchronizationContext.Current;
        double reported = -1;

        // Reported where the search started, as IVideoSource says, at each whole percent
        void Report(double percent)
        {
            double whole = Math.Floor(percent);

            if (Interlocked.Exchange(ref reported, whole) == whole)
            {
                return;
            }

            if (context is null)
            {
                progress.Report(whole);
            }
            else
            {
                context.Post(_ => progress.Report(whole), null);
            }
        }

        try
        {
            // Decoded in order rather than a picture per time, many times quicker (VideoGreySampler)
            return await Task.Run(
                () => VideoGreySampler.GreysAt(path, times, width, height, Report, cancellationToken),
                cancellationToken);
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
        CancellationToken cancellationToken,
        VideoSaveOptionsModel? options = null)
    {
        _ = _clip ?? throw new InvalidOperationException("No video is open.");
        string workFolder = Path.Combine(Path.GetTempPath(), "MyTools-video-" + Guid.NewGuid().ToString("N"));
        bool isGif = path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase);
        IReadOnlyList<VideoSegmentModel> pieces = VideoTracks.Flattened(edit.Segments, edit.Overlays);

        // Each step of the save, a piece at another speed, the video, then the GIF, an equal share of the progress;
        // reported where the save started, as IVideoSource says, whichever thread Windows reports on
        int spedCount = pieces.Count(segment => segment.Speed != 1)
            + edit.Overlays.Count(overlay => overlay.IsLayered && overlay.Part.Speed != 1);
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

            for (int index = 0; index < pieces.Count; index++)
            {
                VideoSegmentModel segment = pieces[index];

                if (segment.Speed == 1 || segment.IsBlank)
                {
                    continue;
                }

                (MediaClip clip, Size size) = ClipOf(segment.File);
                string partPath = Path.Combine(workFolder, $"part{index}.mp4");
                await VideoSpeedRenderer.WriteAsync(clip, segment, size, _frameRate, partPath, Report, cancellationToken);
                spedParts[index] = await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(partPath));
                step++;
            }

            // The parts played over the first track at another speed too, without sound as the others
            var spedLayered = new Dictionary<int, MediaClip>();

            for (int index = 0; index < edit.Overlays.Count; index++)
            {
                VideoOverlayModel overlay = edit.Overlays[index];

                if (!overlay.IsLayered || overlay.Part.Speed == 1)
                {
                    continue;
                }

                (MediaClip clip, Size size) = ClipOf(overlay.Part.File);
                string partPath = Path.Combine(workFolder, $"over{index}.mp4");
                await VideoSpeedRenderer.WriteAsync(clip, overlay.Part, size, _frameRate, partPath, Report, cancellationToken);
                spedLayered[index] = await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(partPath));
                step++;
            }

            TimeSpan length = VideoCuts.LengthOf(pieces);

            // The size of the pictures written, which Windows places overlays in: a GIF is made from one at the video's own
            Size frame = !isGif && options is not null ? new Size(options.Width, options.Height) : _size;
            IReadOnlyList<VideoFadeModel> fades = VideoFades.Of(edit);
            var faded = new List<FadedSound>();
            MediaComposition composition = Composition(pieces, spedParts, edit.VideoVolume, fades, isUnsped: false, faded);
            AddLayered(composition, edit.Overlays, spedLayered, time => time, edit.VideoVolume, frame);
            await AddDrawingsAsync(composition, VideoDrawings.Kept(edit.Drawings, length), edit, workFolder, frame);
            IReadOnlyList<VideoSoundModel> sounds = isGif ? [] : VideoSounds.Kept(edit.Sounds, length);
            await AddSoundsAsync(composition, sounds, time => time, fades, faded);

            if (!isGif)
            {
                await AddFadedAsync(composition, faded, workFolder);
            }

            // Over everything, the drawings too
            AddFades(composition, fades, time => time, frame);

            // Without audio when nothing is heard: an empty audio track is refused by some players
            bool withAudio = (edit.VideoVolume > 0
                    && (pieces.Any(piece => !piece.IsBlank && !piece.IsMuted && piece.Speed == 1
                            && ClipOf(piece.File).Clip.EmbeddedAudioTracks.Count > 0)
                        || edit.Overlays.Any(overlay => overlay.IsLayered && overlay.Sound != VideoOverlaySound.FirstTrack
                            && overlay.Part.Speed == 1 && ClipOf(overlay.Part.File).Clip.EmbeddedAudioTracks.Count > 0)))
                || sounds.Any(sound => sound.Volume > 0);
            await AtomicFile.WriteAsync(path, async temporaryPath =>
            {
                if (isGif)
                {
                    // From the video saved first: a composition's frames come right one at a time but without its
                    // overlays, and with them when asked for several at once, but all as the first one (measured)
                    string video = Path.Combine(workFolder, "video.mp4");
                    await RenderAsync(composition, video, withAudio: false, Report, cancellationToken);
                    step++;
                    await RecordingFileStore.WriteGifAsync(video, temporaryPath, GifSettingsOf(options), Report, cancellationToken);

                    return;
                }

                // Windows takes the container from the extension, which the temporary name hasn't
                string mp4 = temporaryPath + ".mp4";

                try
                {
                    await RenderAsync(composition, mp4, withAudio, Report, cancellationToken, options);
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

        lock (_playFolders)
        {
            _playFolders.ForEach(DeleteFolder);
            _playFolders.Clear();
        }
    }

    public async Task<double> SampleBytesPerSecondAsync(
        VideoEditModel edit,
        VideoSaveOptionsModel options,
        bool isGif,
        CancellationToken cancellationToken)
    {
        _ = _clip ?? throw new InvalidOperationException("No video is open.");
        IReadOnlyList<VideoSegmentModel> pieces = VideoTracks.Flattened(edit.Segments, edit.Overlays);
        IReadOnlyList<(int Piece, TimeSpan Start, TimeSpan End)> samples = VideoSaveSizes.Samples(pieces);

        if (samples.Count == 0)
        {
            // Only blanks, which take next to nothing
            return 0;
        }

        // Each stretch at its file's own speed: a part played faster has more change a second, which this leaves out.
        // A GIF takes a few frames only, two from each stretch: Windows gives its frames one at a time, up to 0.8 s
        // each, and as each frame is written whole, what one takes is what any takes (both measured)
        var composition = new MediaComposition();
        TimeSpan gifFrame = TimeSpan.FromSeconds(0.5);

        foreach ((int piece, TimeSpan start, TimeSpan end) in samples)
        {
            MediaClip clip = ClipOf(pieces[piece].File).Clip;
            TimeSpan middle = start + (end - start) / 2;
            (TimeSpan From, TimeSpan To)[] stretches = !isGif
                ? [(start, end)]
                : middle + gifFrame <= end && middle - start >= gifFrame
                    ? [(start, start + gifFrame), (middle, middle + gifFrame)]
                    : [(start, start + gifFrame < end ? start + gifFrame : end)];

            foreach ((TimeSpan from, TimeSpan to) in stretches)
            {
                MediaClip part = clip.Clone();
                part.TrimTimeFromStart = from;
                part.TrimTimeFromEnd = clip.OriginalDuration - to;
                composition.Clips.Add(part);
            }
        }

        string workFolder = Path.Combine(Path.GetTempPath(), "MyTools-video-" + Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(workFolder);
            string path = Path.Combine(workFolder, isGif ? "sample.gif" : "sample.mp4");

            if (!isGif)
            {
                await RenderAsync(composition, path, withAudio: false, _ => { }, cancellationToken, options);

                return new FileInfo(path).Length / Math.Max(0.1, composition.Duration.TotalSeconds);
            }

            // A frame each half second, the GIF's own size; what a frame takes, times the GIF's frames a second
            const int framesPerSecond = 2;
            RecordingSettingsModel settings = GifSettingsOf(options) with { GifFramesPerSecond = framesPerSecond };
            await RecordingFileStore.WriteGifAsync(composition, _size, path, settings, null, cancellationToken);
            int frames = Math.Max(1, RecordingFileStore.GifFrames(composition.Duration, framesPerSecond).Count());

            return new FileInfo(path).Length / (double)frames * options.FramesPerSecond;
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

    // A GIF's rate and width: the save's, else recording.cfg's
    private RecordingSettingsModel GifSettingsOf(VideoSaveOptionsModel? options) =>
        options is null
            ? _gifSettings()
            : _gifSettings() with { GifFramesPerSecond = options.FramesPerSecond, GifMaxWidth = options.Width };

    // Encodes the composition as an MP4, as the options say, else at the video's own size and rate with Windows'
    // quality for its height
    private async Task RenderAsync(
        MediaComposition composition,
        string mp4,
        bool withAudio,
        Action<double> report,
        CancellationToken cancellationToken,
        VideoSaveOptionsModel? options = null)
    {
        File.Create(mp4).Dispose();
        StorageFile file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(mp4));
        int width = options?.Width ?? _size.Width;
        int height = options?.Height ?? _size.Height;

        // A quality for the height: Auto leaves the profile incomplete for a composition (0xC00D6D60, measured)
        MediaEncodingProfile profile = MediaEncodingProfile.CreateMp4(height switch
        {
            <= 240 => VideoEncodingQuality.Qvga,
            <= 480 => VideoEncodingQuality.Vga,
            <= 720 => VideoEncodingQuality.HD720p,
            _ => VideoEncodingQuality.HD1080p,
        });
        profile.Video.Width = (uint)width;
        profile.Video.Height = (uint)height;
        (uint numerator, uint denominator) = options is { FramesPerSecond: > 0 }
            ? ((uint)options.FramesPerSecond, 1u)
            : _frameRate;
        profile.Video.FrameRate.Numerator = numerator;
        profile.Video.FrameRate.Denominator = denominator;

        if (options is { VideoBitrate: > 0 })
        {
            profile.Video.Bitrate = (uint)options.VideoBitrate;
        }

        if (!withAudio)
        {
            profile.Audio = null;
        }
        else if (options is { AudioBitrate: > 0 })
        {
            profile.Audio.Bitrate = (uint)options.AudioBitrate;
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
    ///     A copy of its file's clip for each piece, trimmed to it, one after the other, and black for a blank; a piece at
    ///     another speed is its own video, written before. Where a fade darkens a piece at its own speed that has sound,
    ///     the clip is cut there and silent, and its sound is put in <paramref name="faded"/>, to play faded instead
    ///     (<see cref="AddFadedAsync"/>). <paramref name="isUnsped"/> when every piece plays at its own speed in the
    ///     composition, as the player's does; else at its speed, as a save's.
    /// </summary>
    private MediaComposition Composition(
        IReadOnlyList<VideoSegmentModel> segments,
        IReadOnlyDictionary<int, MediaClip> spedParts,
        double volume,
        IReadOnlyList<VideoFadeModel> fades,
        bool isUnsped,
        List<FadedSound> faded)
    {
        var composition = new MediaComposition();
        TimeSpan resultStart = TimeSpan.Zero;
        TimeSpan compositionStart = TimeSpan.Zero;

        for (int index = 0; index < segments.Count; index++)
        {
            VideoSegmentModel segment = segments[index];
            TimeSpan resultEnd = resultStart + segment.Duration;

            if (spedParts.TryGetValue(index, out MediaClip? sped))
            {
                composition.Clips.Add(sped);
            }
            else if (segment.IsBlank)
            {
                composition.Clips.Add(MediaClip.CreateFromColor(Windows.UI.Color.FromArgb(255, 0, 0, 0), segment.Duration));
            }
            else
            {
                MediaClip clip = ClipOf(segment.File).Clip;
                bool fadesSound = segment.Speed == 1 && !segment.IsMuted && volume > 0 && clip.EmbeddedAudioTracks.Count > 0;
                TimeSpan[] bounds = fadesSound ? BoundsIn(fades, resultStart, resultEnd) : [resultStart, resultEnd];

                for (int piece = 0; piece + 1 < bounds.Length; piece++)
                {
                    // At its own speed, its time in the composition and in its file go as the result's
                    TimeSpan from = segment.Start + (bounds[piece] - resultStart);
                    TimeSpan to = piece + 2 == bounds.Length ? segment.End : segment.Start + (bounds[piece + 1] - resultStart);
                    bool isFaded = fadesSound && VideoFades.DarknessAt(fades, bounds[piece] + (bounds[piece + 1] - bounds[piece]) / 2) > 0;
                    MediaClip part = clip.Clone();
                    part.TrimTimeFromStart = from;
                    part.TrimTimeFromEnd = clip.OriginalDuration - to;
                    part.Volume = segment.IsMuted || isFaded ? 0 : volume;
                    composition.Clips.Add(part);

                    if (isFaded)
                    {
                        TimeSpan offset = resultStart - segment.Start;
                        faded.Add(new FadedSound(
                            segment.File ?? _path!,
                            from,
                            to,
                            compositionStart + (bounds[piece] - resultStart),
                            fileTime => volume * (1 - VideoFades.DarknessAt(fades, fileTime + offset))));
                    }
                }
            }

            resultStart = resultEnd;
            compositionStart += isUnsped ? segment.FileLength : segment.Duration;
        }

        return composition;
    }

    // The times from one to another where fades start and end, both included, in order
    private static TimeSpan[] BoundsIn(IReadOnlyList<VideoFadeModel> fades, TimeSpan from, TimeSpan to) =>
    [
        .. fades
            .SelectMany(fade => new[] { fade.Start, fade.End })
            .Where(time => time > from && time < to)
            .Append(from)
            .Append(to)
            .Distinct()
            .Order(),
    ];

    /// <summary>
    ///     Each faded sound written as a WAV in <paramref name="folder"/>, as loud as its gain says along it, and played
    ///     at its time in the composition, where its clip or track is silent.
    /// </summary>
    private static async Task AddFadedAsync(MediaComposition composition, IReadOnlyList<FadedSound> faded, string folder)
    {
        for (int index = 0; index < faded.Count; index++)
        {
            FadedSound sound = faded[index];
            Directory.CreateDirectory(folder);
            string wav = Path.Combine(folder, $"fade{index}.wav");

            if (!await Task.Run(() => AudioFader.Write(sound.Path, sound.From, sound.To, sound.Gain, wav)))
            {
                continue;
            }

            BackgroundAudioTrack track = await BackgroundAudioTrack.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(wav));
            track.Delay = sound.At;
            composition.BackgroundAudioTracks.Add(track);
        }
    }

    /// <summary>
    ///     The picture's fades as black over everything, a step at a time (<see cref="VideoFades.Steps"/>), each as
    ///     opaque as dark; <paramref name="timeOf"/> places them in the composition's times.
    /// </summary>
    /// <param name="frame">The size of the pictures made, in whose pixels Windows places overlays (measured).</param>
    private static void AddFades(
        MediaComposition composition,
        IReadOnlyList<VideoFadeModel> fades,
        Func<TimeSpan, TimeSpan> timeOf,
        Size frame)
    {
        var layer = new MediaOverlayLayer();

        foreach ((TimeSpan start, TimeSpan end, double darkness) in VideoFades.Steps(fades))
        {
            TimeSpan from = timeOf(start);
            TimeSpan length = timeOf(end) - from;

            if (length <= TimeSpan.Zero)
            {
                continue;
            }

            MediaClip black = MediaClip.CreateFromColor(Windows.UI.Color.FromArgb(255, 0, 0, 0), length);
            layer.Overlays.Add(new MediaOverlay(black, new Windows.Foundation.Rect(0, 0, frame.Width, frame.Height), darkness)
            {
                Delay = from,
            });
        }

        if (layer.Overlays.Count > 0)
        {
            composition.OverlayLayers.Add(layer);
        }
    }

    /// <summary>
    ///     The parts of the second track played over the first (<see cref="VideoOverlayModel.IsLayered"/>) on a layer of
    ///     their own, under the drawings': each small in its corner (<see cref="VideoInsets.BoxOf"/>) or over the whole
    ///     picture, with its sound unless only the first track's is heard. <paramref name="timeOf"/> places them in the
    ///     composition's times; a part at another speed is its own video, written before.
    /// </summary>
    /// <param name="frame">The size of the pictures made, in whose pixels Windows places overlays (measured).</param>
    private void AddLayered(
        MediaComposition composition,
        IReadOnlyList<VideoOverlayModel> overlays,
        IReadOnlyDictionary<int, MediaClip> spedParts,
        Func<TimeSpan, TimeSpan> timeOf,
        double volume,
        Size frame)
    {
        var layer = new MediaOverlayLayer();

        for (int index = 0; index < overlays.Count; index++)
        {
            VideoOverlayModel overlay = overlays[index];

            if (!overlay.IsLayered)
            {
                continue;
            }

            (MediaClip clip, Size size) = ClipOf(overlay.Part.File);
            MediaClip part;

            if (spedParts.TryGetValue(index, out MediaClip? sped))
            {
                part = sped;
            }
            else
            {
                // Its piece of the file: in playing, at its own speed even when it has another, which only a save
                // writes (Windows' editing has no speed)
                part = clip.Clone();
                part.TrimTimeFromStart = overlay.Part.Start;
                part.TrimTimeFromEnd = clip.OriginalDuration - overlay.Part.End;
                part.Volume = volume;
            }

            (double x, double y, double width, double height) = overlay.Inset is VideoInsetModel inset
                ? VideoInsets.BoxOf(inset, frame.Width, frame.Height, size.Width, size.Height)
                : (0, 0, frame.Width, frame.Height);
            layer.Overlays.Add(new MediaOverlay(part, new Windows.Foundation.Rect(x, y, width, height), 1)
            {
                Delay = timeOf(overlay.At),
                AudioEnabled = overlay.Sound != VideoOverlaySound.FirstTrack,
            });
        }

        if (layer.Overlays.Count > 0)
        {
            composition.OverlayLayers.Add(layer);
        }
    }

    /// <summary>
    ///     Each sound as a track of its own, from its start in the result, trimmed to the part of its file it plays;
    ///     <paramref name="timeOf"/> places its times of the result in the composition's. Where a fade at the video's
    ///     start or end darkens it (<see cref="VideoFadeModel.FadesSounds"/>), that stretch is put in
    ///     <paramref name="faded"/> instead, to play faded.
    /// </summary>
    private static async Task AddSoundsAsync(
        MediaComposition composition,
        IReadOnlyList<VideoSoundModel> sounds,
        Func<TimeSpan, TimeSpan> timeOf,
        IReadOnlyList<VideoFadeModel> fades,
        List<FadedSound> faded)
    {
        IReadOnlyList<VideoFadeModel> soundFades = [.. fades.Where(fade => fade.FadesSounds)];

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

            TimeSpan first = timeOf(sound.Start);
            TimeSpan[] bounds = BoundsIn(soundFades, sound.Start, sound.End);

            for (int piece = 0; piece + 1 < bounds.Length; piece++)
            {
                TimeSpan start = bounds[piece];
                TimeSpan end = bounds[piece + 1];
                TimeSpan at = timeOf(start);
                TimeSpan played = timeOf(end) - at;
                TimeSpan from = sound.FileStart + (at - first);

                if (played <= TimeSpan.Zero)
                {
                    continue;
                }

                if (VideoFades.DarknessAt(soundFades, start + (end - start) / 2) > 0)
                {
                    // Its time in the file back to the result's, along the stretch
                    double volume = sound.Volume;
                    faded.Add(new FadedSound(sound.Path, from, from + played, at, fileTime =>
                        volume * (1 - VideoFades.DarknessAt(
                            soundFades,
                            start + TimeSpan.FromTicks((long)((end - start).Ticks * ((fileTime - from).Ticks / (double)played.Ticks)))))));

                    continue;
                }

                BackgroundAudioTrack track = await BackgroundAudioTrack.CreateFromFileAsync(file);
                track.Delay = at;
                track.TrimTimeFromStart = from;
                track.TrimTimeFromEnd = Max(TimeSpan.Zero, track.OriginalDuration - from - played);
                track.Volume = sound.Volume;
                composition.BackgroundAudioTracks.Add(track);
            }
        }
    }

    // A stretch of a file's sound to play faded, at a time of the composition, as loud as the gain at each time of the file
    private sealed record FadedSound(string Path, TimeSpan From, TimeSpan To, TimeSpan At, Func<TimeSpan, double> Gain);

    private static TimeSpan Max(TimeSpan first, TimeSpan second) => first > second ? first : second;

    // Each drawing as a picture of the whole frame, as the snip editor draws it, on a layer of their own. A blur
    // takes its color from the frame where its drawing starts. Drawn at the video's size, stretched by Windows to
    // <paramref name="frame"/>, the size of the pictures made, in whose pixels it places overlays (measured)
    private async Task AddDrawingsAsync(
        MediaComposition composition,
        IReadOnlyList<VideoDrawingModel> drawings,
        VideoEditModel edit,
        string folder,
        Size frame)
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

            using (Bitmap under = await UnderDrawingAsync(drawing, edit))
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
            layer.Overlays.Add(new MediaOverlay(clip, new Windows.Foundation.Rect(0, 0, frame.Width, frame.Height), 1)
            {
                Delay = drawing.Start,
            });
        }

        composition.OverlayLayers.Add(layer);
    }

    // The frame where a drawing starts, for its blurs (black over a blank); without blurs, nothing reads it
    private async Task<Bitmap> UnderDrawingAsync(VideoDrawingModel drawing, VideoEditModel edit)
    {
        if (!drawing.Annotations.OfType<BlurAnnotationModel>().Any())
        {
            return new Bitmap(1, 1);
        }

        if (VideoTracks.ShownAt(edit.Segments, edit.Overlays, drawing.Start) is not (VideoSegmentModel part, TimeSpan source))
        {
            var black = new Bitmap(_size.Width, _size.Height);
            using Graphics graphics = Graphics.FromImage(black);
            graphics.Clear(Color.Black);

            return black;
        }

        byte[] bytes = await FrameAtAsync(part.File, source, _size.Width, _size.Height);
        using var stream = new MemoryStream(bytes);
        using Image decoded = Image.FromStream(stream);

        return new Bitmap(decoded, _size);
    }

    // A temporary folder for a play's faded sounds, deleted with the source
    private string NewPlayFolder()
    {
        string folder = Path.Combine(Path.GetTempPath(), "MyTools-video-" + Guid.NewGuid().ToString("N"));

        lock (_playFolders)
        {
            _playFolders.Add(folder);
        }

        return folder;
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
