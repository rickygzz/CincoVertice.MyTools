namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>
///     A part of the second track shown small over the first (picture in picture): in this corner, as wide as this part
///     of the picture's width, with its own proportions (<see cref="Services.VideoInsets.BoxOf"/>).
/// </summary>
public sealed record VideoInsetModel(VideoCorner Corner, double Size)
{
    /// <summary>The sizes offered: a quarter, a third and half of the picture's width.</summary>
    public const double Small = 0.25;

    public const double Medium = 1.0 / 3;

    public const double Large = 0.5;

    /// <summary>Where a part first goes when it's made small.</summary>
    public static VideoInsetModel Default { get; } = new(VideoCorner.BottomRight, Medium);
}
