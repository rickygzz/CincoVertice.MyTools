using System.Runtime.InteropServices;
using SharpGen.Runtime;
using Vortice.MediaFoundation;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

/// <summary>
///     A stretch of a file's sound written as a WAV, each sample as loud as a gain says: how a fade's sound is made, since
///     Windows' editing has one volume per clip and track, and a clip cut into steps of volume costs a quarter of a second
///     a step to save (measured). Read by Media Foundation's Source Reader as 16-bit samples. Blocks the calling thread.
/// </summary>
internal static class AudioFader
{
    /// <summary>
    ///     Writes the sound of <paramref name="path"/> from <paramref name="from"/> to <paramref name="to"/> to
    ///     <paramref name="wav"/>, each sample times <paramref name="gainOf"/> its time in the file; false, writing
    ///     nothing, when the file has no sound there.
    /// </summary>
    public static bool Write(string path, TimeSpan from, TimeSpan to, Func<TimeSpan, double> gainOf, string wav)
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
                // No sound in it
                return false;
            }

            using (IMFMediaType wanted = MediaFactory.MFCreateMediaType())
            {
                wanted.Set(MediaTypeAttributeKeys.MajorType, MediaTypeGuids.Audio).CheckError();
                wanted.Set(MediaTypeAttributeKeys.Subtype, AudioFormatGuids.Pcm).CheckError();
                wanted.Set(MediaTypeAttributeKeys.AudioBitsPerSample, 16u).CheckError();
                reader.SetCurrentMediaType(SourceReaderIndex.FirstAudioStream, wanted);
            }

            int channels;
            int rate;

            using (IMFMediaType type = reader.GetCurrentMediaType(SourceReaderIndex.FirstAudioStream))
            {
                channels = Math.Max(1, (int)type.GetUInt32(MediaTypeAttributeKeys.AudioNumChannels));
                rate = Math.Max(1, (int)type.GetUInt32(MediaTypeAttributeKeys.AudioSamplesPerSecond));
            }

            if (from > TimeSpan.Zero)
            {
                reader.SetCurrentPosition(from.Ticks);
            }

            var samples = new List<short>();
            bool isDone = false;

            while (!isDone)
            {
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

                short[] read = Read(sample);

                for (int frame = 0; frame < read.Length / channels; frame++)
                {
                    var at = TimeSpan.FromTicks(time + frame * TimeSpan.TicksPerSecond / rate);

                    if (at < from)
                    {
                        continue;
                    }

                    if (at >= to)
                    {
                        isDone = true;

                        break;
                    }

                    double gain = Math.Clamp(gainOf(at), 0, 4);

                    for (int channel = 0; channel < channels; channel++)
                    {
                        samples.Add((short)Math.Clamp(Math.Round(read[frame * channels + channel] * gain), short.MinValue, short.MaxValue));
                    }
                }
            }

            if (samples.Count == 0)
            {
                return false;
            }

            WriteWav(wav, samples, channels, rate);

            return true;
        }
        finally
        {
            MediaFactory.MFShutdown();
        }
    }

    private static short[] Read(IMFSample sample)
    {
        using IMFMediaBuffer buffer = sample.ConvertToContiguousBuffer();
        buffer.Lock(out nint pointer, out _, out int length);

        try
        {
            var read = new short[length / 2];
            Marshal.Copy(pointer, read, 0, read.Length);

            return read;
        }
        finally
        {
            buffer.Unlock();
        }
    }

    // 16-bit PCM, as Windows reads it back
    private static void WriteWav(string wav, List<short> samples, int channels, int rate)
    {
        using var writer = new BinaryWriter(File.Create(wav));
        writer.Write("RIFF"u8);
        writer.Write(36 + samples.Count * 2);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)channels);
        writer.Write(rate);
        writer.Write(rate * channels * 2);
        writer.Write((short)(channels * 2));
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(samples.Count * 2);

        foreach (short sample in samples)
        {
            writer.Write(sample);
        }
    }
}
