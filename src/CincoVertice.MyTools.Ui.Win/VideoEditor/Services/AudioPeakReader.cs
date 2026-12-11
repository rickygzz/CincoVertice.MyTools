using System.Runtime.InteropServices;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using SharpGen.Runtime;
using Vortice.MediaFoundation;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

/// <summary>
///     How loud a file's sound is along it, decoded in order by Media Foundation's Source Reader as
///     <see cref="VideoGreySampler"/> decodes pictures, as 32-bit floats: each slot's peak is its loudest sample of any
///     channel. Each buffer comes with its own time, so a gap in the sound stays silent where it is. Blocks the calling
///     thread: call it from a task.
/// </summary>
internal static class AudioPeakReader
{
    /// <summary>The file's peaks, <paramref name="peaksPerSecond"/> a second; null when it has no sound.</summary>
    /// <exception cref="VideoException">Its sound couldn't be read.</exception>
    public static VideoWaveformModel? PeaksOf(string path, int peaksPerSecond, CancellationToken cancellationToken)
    {
        MediaFactory.MFStartup(false).CheckError();

        try
        {
            using IMFSourceReader reader = MediaFactory.MFCreateSourceReaderFromURL(Path.GetFullPath(path), null);
            reader.SetStreamSelection(SourceReaderIndex.AllStreams, false);

            try
            {
                reader.SetStreamSelection(SourceReaderIndex.FirstAudioStream, true);
            }
            catch (SharpGenException)
            {
                // A video without sound
                return null;
            }

            using (IMFMediaType wanted = MediaFactory.MFCreateMediaType())
            {
                wanted.Set(MediaTypeAttributeKeys.MajorType, MediaTypeGuids.Audio).CheckError();
                wanted.Set(MediaTypeAttributeKeys.Subtype, AudioFormatGuids.Float).CheckError();
                reader.SetCurrentMediaType(SourceReaderIndex.FirstAudioStream, wanted);
            }

            int channels;
            int rate;

            using (IMFMediaType type = reader.GetCurrentMediaType(SourceReaderIndex.FirstAudioStream))
            {
                channels = Math.Max(1, (int)type.GetUInt32(MediaTypeAttributeKeys.AudioNumChannels));
                rate = Math.Max(1, (int)type.GetUInt32(MediaTypeAttributeKeys.AudioSamplesPerSecond));
            }

            var peaks = new List<byte>();
            float[] floats = [];

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                using IMFSample? sample = reader.ReadSample(
                    SourceReaderIndex.FirstAudioStream,
                    SourceReaderControlFlag.None,
                    out _,
                    out SourceReaderFlag flags,
                    out long time);

                if (sample is null)
                {
                    if ((flags & (SourceReaderFlag.EndOfStream | SourceReaderFlag.Error)) != 0)
                    {
                        break;
                    }

                    continue;
                }

                using IMFMediaBuffer buffer = sample.ConvertToContiguousBuffer();
                buffer.Lock(out nint data, out _, out int length);
                int count = length / sizeof(float);

                try
                {
                    if (floats.Length < count)
                    {
                        floats = new float[count];
                    }

                    Marshal.Copy(data, floats, 0, count);
                }
                finally
                {
                    buffer.Unlock();
                }

                // The buffer's first frame, from its time (in 100 ns, as TimeSpan's ticks)
                long firstFrame = Math.Max(0, time) * rate / TimeSpan.TicksPerSecond;

                for (int frame = 0; frame < count / channels; frame++)
                {
                    float loudest = 0;

                    for (int channel = 0; channel < channels; channel++)
                    {
                        loudest = Math.Max(loudest, Math.Abs(floats[frame * channels + channel]));
                    }

                    int slot = (int)((firstFrame + frame) * peaksPerSecond / rate);

                    while (peaks.Count <= slot)
                    {
                        peaks.Add(0);
                    }

                    peaks[slot] = Math.Max(peaks[slot], (byte)Math.Round(Math.Min(1, loudest) * 255));
                }
            }

            return new VideoWaveformModel(peaksPerSecond, [.. peaks]);
        }
        catch (SharpGenException ex)
        {
            throw new VideoException(ex.Message.Trim(), ex);
        }
        finally
        {
            MediaFactory.MFShutdown();
        }
    }
}
