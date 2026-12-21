using System.Globalization;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>A size as people read it: bytes, KB, MB, GB or TB, of 1024 each, as Windows counts.</summary>
public static class FileSizeText
{
    private static readonly string[] Units = ["KB", "MB", "GB", "TB"];

    public static string Of(long bytes, IFormatProvider? format = null)
    {
        format ??= CultureInfo.CurrentCulture;

        if (bytes < 1024)
        {
            return string.Format(format, bytes == 1 ? "{0} byte" : "{0:N0} bytes", bytes);
        }

        double value = bytes;
        int unit = -1;

        while (value >= 1024 && unit < Units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        // Three figures at most, as Windows shows: 1.25 MB, 12.5 MB, 125 MB
        string pattern = value < 10 ? "{0:0.##} {1}" : value < 100 ? "{0:0.#} {1}" : "{0:N0} {1}";

        return string.Format(format, pattern, value, Units[unit]);
    }
}
