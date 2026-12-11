using System.Globalization;
using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     The save dialog's choices, turned into how the save is encoded (<see cref="OptionsOf"/>), and its size. Windows'
///     encoder takes an MP4's bitrate as the most it may use, not what it uses: a still picture takes far less (a
///     plain color, a thousandth; a screen recording at 18 Mbps, a fifth; a lecture at 1 Mbps, all of it; measured).
///     So the size is at most <see cref="MostBytes"/>, and close to <see cref="Estimate"/> of a sample's measure.
/// </summary>
public static class VideoSaveSizes
{
    /// <summary>A megabyte as Windows' Explorer counts it.</summary>
    public const double Megabyte = 1024 * 1024;

    /// <summary>The fewest bits a second an MP4's pictures get, whatever size it's to fit in.</summary>
    public const long MinVideoBitrate = 100_000;

    private const long MaxVideoBitrate = 60_000_000;

    // The sound of a small MP4, or one fitted in a size
    private const long FitAudioBitrate = 96_000;

    /// <summary>How long each sample is that measures a save (<see cref="Samples"/>), in time of its file.</summary>
    public static readonly TimeSpan SampleLength = TimeSpan.FromSeconds(2);

    // How many samples: from the start, middle and end of what plays
    private const int SampleCount = 3;

    /// <summary>The heights offered for an MP4, under the video's own.</summary>
    public static IReadOnlyList<int> Heights { get; } = [2160, 1440, 1080, 720, 480, 360, 240];

    /// <summary>The frame rates offered for an MP4, under the video's own.</summary>
    public static IReadOnlyList<int> FrameRates { get; } = [60, 30, 24, 15, 10];

    /// <summary>The widths offered for a GIF, under the video's own.</summary>
    public static IReadOnlyList<int> GifWidths { get; } = [1280, 960, 800, 640, 480, 320];

    /// <summary>The frame rates offered for a GIF, as recording.cfg allows them (2 to 20).</summary>
    public static IReadOnlyList<int> GifFrameRates { get; } = [20, 15, 12, 10, 8, 5];

    /// <summary>What the save dialog offers for this video, with the words it shows, starting from the choices given.</summary>
    public static VideoSaveDialogModel DialogOf(VideoInfoModel video, VideoSaveChoicesModel choices, TimeSpan length)
    {
        string Fps(double rate) => rate.ToString("0.##", CultureInfo.InvariantCulture) + " fps";
        (int, string) own = (0, $"Original ({video.Width} × {video.Height})");
        (int, string)[] sizes =
            [own, .. Heights.Where(height => height < video.Height).Select(height => (height, Label(ScaledTo(video, null, height))))];
        (int, string)[] rates =
        [
            (0, $"Original ({Fps(video.FramesPerSecond)})"),
            .. FrameRates.Where(rate => rate < video.FramesPerSecond - 0.5).Select(rate => (rate, Fps(rate))),
        ];
        (int, string)[] gifSizes =
            [own, .. GifWidths.Where(width => width < video.Width).Select(width => (width, Label(ScaledTo(video, width, null))))];
        (int, string)[] gifRates = [.. GifFrameRates.Select(rate => (rate, Fps(rate)))];
        (VideoSaveQuality, string)[] qualities =
        [
            (VideoSaveQuality.Best, "Best (Windows' own)"),
            (VideoSaveQuality.High, "High"),
            (VideoSaveQuality.Medium, "Medium"),
            (VideoSaveQuality.Small, "Small"),
            .. video.Bitrate > 0 ? [(VideoSaveQuality.LikeOriginal, "Like the original")] : Array.Empty<(VideoSaveQuality, string)>(),
            (VideoSaveQuality.FitSize, "Fit in a size"),
        ];

        // What isn't offered for this video goes back to the video's own, or the GIF's default rate
        bool Has((int Value, string)[] items, int value) => items.Any(item => item.Value == value);
        VideoSaveChoicesModel start = choices with
        {
            Height = Has(sizes, choices.Height) ? choices.Height : 0,
            FramesPerSecond = Has(rates, choices.FramesPerSecond) ? choices.FramesPerSecond : 0,
            Quality = qualities.Any(item => item.Item1 == choices.Quality) ? choices.Quality : VideoSaveQuality.Best,
            TargetMegabytes = choices.TargetMegabytes > 0 ? choices.TargetMegabytes : VideoSaveChoicesModel.Default.TargetMegabytes,
            GifWidth = Has(gifSizes, choices.GifWidth) ? choices.GifWidth : 0,
            GifFramesPerSecond = Has(gifRates, choices.GifFramesPerSecond)
                ? choices.GifFramesPerSecond
                : VideoSaveChoicesModel.Default.GifFramesPerSecond,
        };

        string file = Path.GetFileName(video.Path);
        string about = video.Bytes > 0
            ? $"{file} is {FormatSize(video.Bytes)}. What you save plays {VideoCuts.FormatLength(length)}."
            : $"What you save plays {VideoCuts.FormatLength(length)}.";

        return new VideoSaveDialogModel(start, sizes, rates, gifSizes, gifRates, qualities, about);
    }

    /// <summary>How the save is encoded, for these choices (an MP4 or a GIF), this video, and a result this long.</summary>
    public static VideoSaveOptionsModel OptionsOf(VideoInfoModel video, VideoSaveChoicesModel choices, TimeSpan length)
    {
        if (choices.IsGif)
        {
            (int gifWidth, int gifHeight) = choices.GifWidth > 0 && choices.GifWidth < video.Width
                ? ScaledTo(video, choices.GifWidth, null)
                : (video.Width, video.Height);

            return new VideoSaveOptionsModel(gifWidth, gifHeight, choices.GifFramesPerSecond, 0, 0);
        }

        (int width, int height) = choices.Height > 0 && choices.Height < video.Height
            ? ScaledTo(video, null, choices.Height)
            : (video.Width, video.Height);
        int framesPerSecond = choices.FramesPerSecond > 0 && choices.FramesPerSecond < video.FramesPerSecond - 0.5
            ? choices.FramesPerSecond
            : 0;
        double rate = framesPerSecond > 0 ? framesPerSecond : video.FramesPerSecond;
        long audio = choices.Quality switch
        {
            VideoSaveQuality.Best => BestAudioBitrate(height),
            VideoSaveQuality.High => 192_000,
            VideoSaveQuality.Medium or VideoSaveQuality.LikeOriginal => 128_000,
            _ => FitAudioBitrate,
        };

        // Bits a pixel takes each frame, at most
        long OfPixels(double bitsPerPixel) => (long)(width * height * rate * bitsPerPixel);
        long bitrate = choices.Quality switch
        {
            VideoSaveQuality.Best => BestVideoBitrate(height),
            VideoSaveQuality.High => OfPixels(0.12),
            VideoSaveQuality.Medium => OfPixels(0.07),
            VideoSaveQuality.Small => OfPixels(0.035),
            VideoSaveQuality.LikeOriginal when video.Bitrate > 0 =>
                (long)(video.Bitrate * (width * height * rate) / (video.Width * video.Height * Math.Max(1, video.FramesPerSecond))),
            VideoSaveQuality.LikeOriginal => OfPixels(0.07),
            _ => FitBitrate(choices.TargetMegabytes, length, audio),
        };

        return new VideoSaveOptionsModel(width, height, framesPerSecond, Math.Clamp(bitrate, MinVideoBitrate, MaxVideoBitrate), audio);
    }

    /// <summary>
    ///     The smallest size, in megabytes, that a result this long fits in with these choices; null when
    ///     <see cref="VideoSaveChoicesModel.TargetMegabytes"/> is enough, or the quality isn't to fit a size.
    /// </summary>
    public static double? TooSmall(VideoSaveChoicesModel choices, TimeSpan length)
    {
        if (choices.IsGif || choices.Quality != VideoSaveQuality.FitSize)
        {
            return null;
        }

        return FitBitrate(choices.TargetMegabytes, length, FitAudioBitrate) >= MinVideoBitrate
            ? null
            : Math.Ceiling((MinVideoBitrate + FitAudioBitrate) / 8.0 * length.TotalSeconds / Margin / Megabyte * 10) / 10;
    }

    /// <summary>The most an MP4 takes: all the bits a second it may use, its sound's too when it has sound.</summary>
    public static long MostBytes(VideoSaveOptionsModel options, TimeSpan length, bool withAudio) =>
        (long)((options.VideoBitrate + (withAudio ? options.AudioBitrate : 0)) / 8.0 * length.TotalSeconds);

    /// <summary>
    ///     About how large the result is, from what a sample of its pictures took a second (for a GIF, all of it), and its
    ///     sound, which takes all its bits.
    /// </summary>
    public static long Estimate(VideoSaveOptionsModel options, TimeSpan length, bool withAudio, double bytesPerSecond) =>
        (long)((bytesPerSecond + (withAudio ? options.AudioBitrate / 8.0 : 0)) * length.TotalSeconds);

    /// <summary>A size as Explorer writes it: 850 KB, 12.4 MB, 1.2 GB.</summary>
    public static string FormatSize(long bytes)
    {
        CultureInfo invariant = CultureInfo.InvariantCulture;

        return bytes switch
        {
            < (long)Megabyte => Math.Max(1, (long)Math.Ceiling(bytes / 1024.0)).ToString(invariant) + " KB",
            < (long)(Megabyte * 1024) => (bytes / Megabyte).ToString(bytes < Megabyte * 100 ? "0.0" : "0", invariant) + " MB",
            _ => (bytes / Megabyte / 1024).ToString("0.0", invariant) + " GB",
        };
    }

    /// <summary>
    ///     Where to measure a save: up to <see cref="SampleCount"/> stretches of <see cref="SampleLength"/> of their files,
    ///     from the start, middle and end of what plays, or every piece whole when they're short. Blanks are left out.
    /// </summary>
    /// <param name="pieces">What plays, as <see cref="VideoTracks.Flattened"/> gives it.</param>
    /// <returns>Each stretch's piece, and where it starts and ends in its file.</returns>
    public static IReadOnlyList<(int Piece, TimeSpan Start, TimeSpan End)> Samples(IReadOnlyList<VideoSegmentModel> pieces)
    {
        int[] kept = [.. Enumerable.Range(0, pieces.Count).Where(index => !pieces[index].IsBlank)];
        TimeSpan total = TimeSpan.FromTicks(kept.Sum(index => pieces[index].Duration.Ticks));

        if (total <= SampleLength * SampleCount)
        {
            return [.. kept.Select(index => (index, pieces[index].Start, pieces[index].End))];
        }

        var samples = new List<(int, TimeSpan, TimeSpan)>();

        for (int sample = 0; sample < SampleCount; sample++)
        {
            // The middle of each third of what plays, and the piece there
            TimeSpan middle = total * (2 * sample + 1) / (2 * SampleCount);
            TimeSpan before = TimeSpan.Zero;

            foreach (int index in kept)
            {
                VideoSegmentModel piece = pieces[index];

                if (before + piece.Duration <= middle && index != kept[^1])
                {
                    before += piece.Duration;

                    continue;
                }

                TimeSpan inFile = piece.Start + piece.FileOffsetOf(middle - before);
                TimeSpan start = Max(piece.Start, Min(inFile - SampleLength / 2, piece.End - SampleLength));
                samples.Add((index, start, Min(piece.End, start + SampleLength)));

                break;
            }
        }

        return samples;
    }

    // Windows' own rates for its quality presets (MediaEncodingProfile.CreateMp4: Qvga, Vga, HD720p, HD1080p; read)
    private static long BestVideoBitrate(int height) => height switch
    {
        <= 240 => 750_000,
        <= 480 => 3_000_000,
        <= 720 => 9_000_000,
        _ => 18_000_000,
    };

    private static long BestAudioBitrate(int height) => height switch
    {
        <= 240 => 96_000,
        <= 480 => 128_000,
        _ => 192_000,
    };

    // What's left of the size wanted for the pictures, a second, with some room for the file's own data
    private const double Margin = 0.97;

    private static long FitBitrate(double megabytes, TimeSpan length, long audio) =>
        (long)(megabytes * Megabyte * 8 * Margin / Math.Max(0.1, length.TotalSeconds)) - audio;

    // The video's size made smaller to a width or a height, in proportion, in even numbers, as encoders want them
    private static (int Width, int Height) ScaledTo(VideoInfoModel video, int? width, int? height) =>
        width is int w
            ? (Even(w), Even((double)video.Height * w / video.Width))
            : (Even((double)video.Width * height!.Value / video.Height), Even(height.Value));

    private static int Even(double value) => Math.Max(2, (int)Math.Round(value / 2) * 2);

    private static string Label((int Width, int Height) size) => $"{size.Width} × {size.Height}";

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;

    private static TimeSpan Max(TimeSpan a, TimeSpan b) => a > b ? a : b;
}
