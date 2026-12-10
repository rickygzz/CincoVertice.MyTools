using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     Where a part of the second track shown small goes over the picture: in its corner, a margin from the edges, as wide
///     as its size says and as high as its own proportions make it (Windows stretches an overlay to its box, measured),
///     smaller when that's higher than the picture has room for.
/// </summary>
public static class VideoInsets
{
    /// <summary>The space between the box and the picture's edges, a part of the picture's smaller side.</summary>
    public const double Margin = 0.03;

    /// <summary>The box, in the picture's pixels, of a part this large shown small in a picture this large.</summary>
    public static (double X, double Y, double Width, double Height) BoxOf(
        VideoInsetModel inset,
        double pictureWidth,
        double pictureHeight,
        double partWidth,
        double partHeight)
    {
        double margin = Margin * Math.Min(pictureWidth, pictureHeight);
        double width = Math.Clamp(inset.Size, 0.05, 1) * pictureWidth;
        double height = partWidth > 0 && partHeight > 0 ? width * partHeight / partWidth : width * pictureHeight / pictureWidth;
        double room = Math.Max(1, pictureHeight - 2 * margin);

        if (height > room)
        {
            width *= room / height;
            height = room;
        }

        double x = inset.Corner is VideoCorner.TopLeft or VideoCorner.BottomLeft ? margin : pictureWidth - margin - width;
        double y = inset.Corner is VideoCorner.TopLeft or VideoCorner.TopRight ? margin : pictureHeight - margin - height;

        return (Math.Max(0, x), Math.Max(0, y), width, height);
    }

    /// <summary>What a corner is called in menus and the status bar.</summary>
    public static string NameOf(VideoCorner corner) => corner switch
    {
        VideoCorner.TopLeft => "top left",
        VideoCorner.TopRight => "top right",
        VideoCorner.BottomLeft => "bottom left",
        _ => "bottom right",
    };
}
