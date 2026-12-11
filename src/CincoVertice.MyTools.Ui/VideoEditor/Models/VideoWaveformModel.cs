namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     How loud a file's sound is along it, for the timeline to draw: a peak per slot of a
///     <paramref name="PeaksPerSecond"/>th of a second, the loudest sample of any channel there, 0 silent to 255 full
///     scale.
/// </summary>
public sealed record VideoWaveformModel(int PeaksPerSecond, byte[] Peaks)
{
    /// <summary>How many peaks a second a waveform has: a slot of 10 ms, finer than a pixel at any zoom.</summary>
    public const int DefaultPeaksPerSecond = 100;

    /// <summary>The loudest between these times of the file, 0 silent to 1 full scale; 0 outside the file.</summary>
    public double PeakBetween(TimeSpan from, TimeSpan to)
    {
        int first = (int)Math.Max(0, Math.Floor(from.TotalSeconds * PeaksPerSecond));
        int last = (int)Math.Min(Peaks.Length - 1, Math.Ceiling(to.TotalSeconds * PeaksPerSecond) - 1);
        int peak = 0;

        // At least the slot the start is in, however short the stretch
        for (int slot = first; slot <= Math.Max(first, last) && slot < Peaks.Length; slot++)
        {
            peak = Math.Max(peak, Peaks[slot]);
        }

        return peak / 255.0;
    }
}
