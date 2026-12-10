using System.Runtime.InteropServices;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using SharpGen.Runtime;
using Vortice.MediaFoundation;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

/// <summary>
///     The pictures of a video file as small greys, decoded in order by Media Foundation's Source Reader: many times
///     faster than a picture asked for at each time (a seek and a decode from the key frame before it, about a third
///     of a second each at 1080p, measured), and each frame comes with its own time, which a player playing fast
///     doesn't give (its position was up to half a second off the frame shown, measured). Frames are asked for as
///     NV12, whose first plane is the brightness: the grey, read without converting colors, and only for the frames
///     a time asks for. Blocks the calling thread: call it from a task.
/// </summary>
internal static class VideoGreySampler
{
    /// <summary>
    ///     The pictures seen at these times of the file (the last frame at or before each, else the first), as grey
    ///     bytes this large, read from the first time to the last. <paramref name="report"/> gets the percent done.
    /// </summary>
    public static IReadOnlyList<byte[]> GreysAt(
        string path,
        IReadOnlyList<TimeSpan> times,
        int width,
        int height,
        Action<double> report,
        CancellationToken cancellationToken)
    {
        if (times.Count == 0)
        {
            return [];
        }

        // The times in order, each with where its grey goes; Media Foundation's times are TimeSpan's ticks
        int[] order = [.. Enumerable.Range(0, times.Count).OrderBy(index => times[index])];
        var greys = new byte[times.Count][];
        long from = times[order[0]].Ticks;
        long to = times[order[^1]].Ticks;

        MediaFactory.MFStartup(false).CheckError();
        IMFSample? last = null;

        try
        {
            using IMFAttributes attributes = MediaFactory.MFCreateAttributes(1);
            // Lets the reader convert a decoder's other formats (10 bits, 4:2:2) to NV12
            attributes.Set(SourceReaderAttributeKeys.EnableAdvancedVideoProcessing, true).CheckError();
            using IMFSourceReader reader = MediaFactory.MFCreateSourceReaderFromURL(Path.GetFullPath(path), attributes);
            reader.SetStreamSelection(SourceReaderIndex.AllStreams, false);
            reader.SetStreamSelection(SourceReaderIndex.FirstVideoStream, true);

            using (IMFMediaType wanted = MediaFactory.MFCreateMediaType())
            {
                wanted.Set(MediaTypeAttributeKeys.MajorType, MediaTypeGuids.Video).CheckError();
                wanted.Set(MediaTypeAttributeKeys.Subtype, VideoFormatGuids.NV12).CheckError();
                reader.SetCurrentMediaType(SourceReaderIndex.FirstVideoStream, wanted);
            }

            (int Width, int Height) frame = FrameSizeOf(reader);
            (int Width, int Height) lastFrame = frame;
            byte[]? lastGrey = null;
            int next = 0;

            if (from > 0)
            {
                // To the key frame before it: the frames from there come first, and are read past
                reader.SetCurrentPosition(from);
            }

            // The grey of the frame kept, made once however many times it stands for
            byte[] LastGrey() => lastGrey ??= GreyOf(last!, lastFrame.Width, lastFrame.Height, width, height);

            while (next < order.Length)
            {
                cancellationToken.ThrowIfCancellationRequested();

                IMFSample? sample = reader.ReadSample(
                    SourceReaderIndex.FirstVideoStream,
                    SourceReaderControlFlag.None,
                    out _,
                    out SourceReaderFlag flags,
                    out long time);

                if ((flags & SourceReaderFlag.CurrentMediaTypeChanged) != 0)
                {
                    frame = FrameSizeOf(reader);
                }

                if (sample is null)
                {
                    if ((flags & (SourceReaderFlag.EndOfStream | SourceReaderFlag.Error)) != 0)
                    {
                        break;
                    }

                    continue;
                }

                // The frame before this one stands for every time before it
                while (last is not null && next < order.Length && times[order[next]].Ticks < time)
                {
                    greys[order[next++]] = LastGrey();
                }

                last?.Dispose();
                last = sample;
                lastFrame = frame;
                lastGrey = null;
                report(Math.Clamp(100.0 * (time - from) / Math.Max(1, to - from), 0, 100));
            }

            if (last is null)
            {
                throw new VideoException("Windows gave no pictures of it.");
            }

            // Times past the last frame see it; times before the first see the first
            while (next < order.Length)
            {
                greys[order[next++]] = LastGrey();
            }

            byte[] first = greys[order[0]] ?? LastGrey();
            report(100);

            return [.. greys.Select(grey => grey ?? first)];
        }
        catch (SharpGenException ex)
        {
            throw new VideoException(ex.Message.Trim(), ex);
        }
        finally
        {
            last?.Dispose();
            MediaFactory.MFShutdown();
        }
    }

    private static (int Width, int Height) FrameSizeOf(IMFSourceReader reader)
    {
        using IMFMediaType type = reader.GetCurrentMediaType(SourceReaderIndex.FirstVideoStream);
        ulong size = type.GetUInt64(MediaTypeAttributeKeys.FrameSize);

        return ((int)(size >> 32), (int)(size & 0xFFFFFFFF));
    }

    // The brightness plane of an NV12 frame, each grey pixel the mean of the part of it that it stands for
    private static byte[] GreyOf(IMFSample sample, int frameWidth, int frameHeight, int width, int height)
    {
        using IMFMediaBuffer buffer = sample.ConvertToContiguousBuffer();
        using IMF2DBuffer? planes = buffer.QueryInterfaceOrNull<IMF2DBuffer>();
        nint scanline;
        int pitch;

        if (planes is not null)
        {
            planes.Lock2D(out scanline, out pitch);
        }
        else
        {
            buffer.Lock(out scanline, out _, out _);
            pitch = frameWidth;
        }

        var row = new byte[frameWidth];
        var sums = new long[width * height];
        var counts = new int[width * height];

        try
        {
            for (int y = 0; y < frameHeight; y++)
            {
                Marshal.Copy(scanline + (nint)y * pitch, row, 0, frameWidth);
                int at = y * height / frameHeight * width;

                for (int x = 0; x < frameWidth; x++)
                {
                    int cell = at + x * width / frameWidth;
                    sums[cell] += row[x];
                    counts[cell]++;
                }
            }
        }
        finally
        {
            if (planes is not null)
            {
                planes.Unlock2D();
            }
            else
            {
                buffer.Unlock();
            }
        }

        var grey = new byte[width * height];

        for (int cell = 0; cell < grey.Length; cell++)
        {
            grey[cell] = counts[cell] == 0 ? (byte)0 : (byte)(sums[cell] / counts[cell]);
        }

        return grey;
    }
}
