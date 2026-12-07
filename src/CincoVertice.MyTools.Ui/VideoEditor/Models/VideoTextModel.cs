namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     A text shown over the video, on a layer above it, from <paramref name="Start"/> to <paramref name="End"/> of the
///     result (the times the timeline shows, not times of the file). Its place and size are parts of the picture, so it
///     looks the same at any size.
/// </summary>
/// <param name="Text">What it says; it may have several lines.</param>
/// <param name="X">Its middle, from 0 at the left edge of the picture to 1 at the right.</param>
/// <param name="Y">Its middle, from 0 at the top of the picture to 1 at the bottom.</param>
/// <param name="Size">How high a line is, as a part of the picture's height.</param>
/// <param name="Color">Its color, as #RRGGBB.</param>
/// <param name="HasBackground">True to put a dark box behind it, so it reads over any picture.</param>
public sealed record VideoTextModel(
    string Text,
    TimeSpan Start,
    TimeSpan End,
    double X,
    double Y,
    double Size,
    string Color,
    bool HasBackground);
