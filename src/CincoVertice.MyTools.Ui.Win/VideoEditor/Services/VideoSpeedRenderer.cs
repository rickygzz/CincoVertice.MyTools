using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using Windows.Graphics.Imaging;
using Windows.Media.Core;
using Windows.Media.Editing;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;
using Windows.Storage.Streams;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

/// <summary>
///     Writes a part played faster or slower as a video of its own, without sound: Windows' editing has no speed, so its
///     frames are taken from the file at the times the new speed reaches at each frame of the result (some skipped when
///     faster, some twice when slower) and encoded as the screen recorder encodes its frames. The save then uses that
///     video in place of the part.
/// </summary>
internal static class VideoSpeedRenderer
{
    /// <summary>The time in the file of each frame of the part as it plays, at this many frames a second; one at least.</summary>
    internal static IReadOnlyList<TimeSpan> FileTimes(VideoSegmentModel segment, double framesPerSecond)
    {
        int count = Math.Max(1, (int)Math.Ceiling(segment.Duration.TotalSeconds * framesPerSecond - 1e-6));
        TimeSpan last = segment.End - TimeSpan.FromMilliseconds(1);

        return
        [
            .. Enumerable.Range(0, count).Select(index =>
            {
                TimeSpan time = segment.Start + segment.FileOffsetOf(TimeSpan.FromSeconds(index / framesPerSecond));

                return time > last ? last : time;
            }),
        ];
    }

    /// <param name="clip">The file opened, as one clip.</param>
    /// <param name="size">The video's size, in pixels.</param>
    /// <param name="frameRate">The video's frames a second, which the part keeps.</param>
    /// <param name="progress">How far it got, 0 to 100, on any thread.</param>
    internal static async Task WriteAsync(
        MediaClip clip,
        VideoSegmentModel segment,
        Size size,
        (uint Numerator, uint Denominator) frameRate,
        string path,
        Action<double> progress,
        CancellationToken cancellationToken)
    {
        double framesPerSecond = (double)frameRate.Numerator / frameRate.Denominator;
        IReadOnlyList<TimeSpan> times = FileTimes(segment, framesPerSecond);

        // A composition of its own, so the editor's frames are read meanwhile from another one
        var whole = new MediaComposition();
        whole.Clips.Add(clip.Clone());

        // The encoder takes only even sizes; the save stretches it back to the video's
        uint width = (uint)Math.Max(2, size.Width & ~1);
        uint height = (uint)Math.Max(2, size.Height & ~1);
        VideoEncodingProperties frames = VideoEncodingProperties.CreateUncompressed(MediaEncodingSubtypes.Bgra8, width, height);
        frames.FrameRate.Numerator = frameRate.Numerator;
        frames.FrameRate.Denominator = frameRate.Denominator;

        int next = 0;
        Exception? failure = null;
        var source = new MediaStreamSource(new VideoStreamDescriptor(frames)) { BufferTime = TimeSpan.Zero };
        source.Starting += (_, e) => e.Request.SetActualStartPosition(TimeSpan.Zero);

        // Windows asks for one frame at a time, the next once it has the last; none ends the video
        source.SampleRequested += (sender, args) =>
        {
            MediaStreamSourceSampleRequest request = args.Request;
            MediaStreamSourceSampleRequestDeferral deferral = request.GetDeferral();

            _ = Task.Run(async () =>
            {
                try
                {
                    if (next >= times.Count || cancellationToken.IsCancellationRequested)
                    {
                        request.Sample = null;

                        return;
                    }

                    // One frame a call: given several times, Windows gives the first one's frame for all (measured)
                    byte[] pixels;

                    using (ImageStream image = await whole.GetThumbnailAsync(
                        times[next],
                        (int)width,
                        (int)height,
                        VideoFramePrecision.NearestFrame))
                    {
                        pixels = await PixelsOf(image, width, height);
                    }

                    var time = TimeSpan.FromTicks((long)(next * TimeSpan.TicksPerSecond / framesPerSecond));
                    var frameTime = TimeSpan.FromTicks((long)(TimeSpan.TicksPerSecond / framesPerSecond));
                    MediaStreamSample sample = MediaStreamSample.CreateFromBuffer(pixels.AsBuffer(), time);
                    sample.Duration = frameTime;
                    request.Sample = sample;
                    next++;
                    progress(100.0 * next / times.Count);
                }
                catch (Exception ex) when (ex is COMException or InvalidOperationException or ArgumentException)
                {
                    failure = ex;
                    request.Sample = null;
                }
                finally
                {
                    deferral.Complete();
                }
            });
        };

        // A quality, not Auto, with the size and rate set; enough bits that the part looks as the rest, which the save
        // encodes again
        MediaEncodingProfile profile = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD720p);
        profile.Audio = null;
        profile.Video.Width = width;
        profile.Video.Height = height;
        profile.Video.FrameRate.Numerator = frameRate.Numerator;
        profile.Video.FrameRate.Denominator = frameRate.Denominator;
        profile.Video.Bitrate = (uint)Math.Clamp(width * height * framesPerSecond * 0.5, 1_000_000, 60_000_000);

        File.Create(path).Dispose();
        StorageFile file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(path));

        using (IRandomAccessStream output = await file.OpenAsync(FileAccessMode.ReadWrite))
        {
            // Windows' own encoder, on the processor: a graphics card's took these frames for another pixel format, every
            // color wrong (red came out gray at 720p, dark green at 320 by 240; measured in WindowsVideoSourceTests)
            PrepareTranscodeResult prepared = await new MediaTranscoder { HardwareAccelerationEnabled = false }
                .PrepareMediaStreamSourceTranscodeAsync(source, output, profile);

            if (!prepared.CanTranscode)
            {
                throw new VideoException($"Windows couldn't encode a part at its speed ({prepared.FailureReason}).");
            }

            await prepared.TranscodeAsync().AsTask(cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (failure is not null)
        {
            throw new VideoException($"a frame of a part at its speed couldn't be read ({failure.Message.Trim()})", failure);
        }
    }

    // Blue, green, red and alpha, rows from the bottom: the encoder takes uncompressed frames bottom up
    private static async Task<byte[]> PixelsOf(IRandomAccessStream image, uint width, uint height)
    {
        BitmapDecoder decoder = await BitmapDecoder.CreateAsync(image);
        PixelDataProvider data = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Ignore,
            new BitmapTransform { ScaledWidth = width, ScaledHeight = height },
            ExifOrientationMode.IgnoreExifOrientation,
            ColorManagementMode.DoNotColorManage);
        byte[] pixels = data.DetachPixelData();
        int stride = (int)width * 4;
        byte[] flipped = new byte[pixels.Length];

        for (int y = 0; y < height; y++)
        {
            System.Buffer.BlockCopy(pixels, y * stride, flipped, ((int)height - 1 - y) * stride, stride);
        }

        return flipped;
    }
}
