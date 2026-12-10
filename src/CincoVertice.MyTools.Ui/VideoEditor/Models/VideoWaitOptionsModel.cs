namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>What to do with the waits found.</summary>
/// <param name="Cut">True to cut them out, false to play them at <paramref name="Speed"/>.</param>
/// <param name="Speed">How fast they play when they aren't cut, one of the speeds offered.</param>
/// <param name="Keep">How much of each to leave as it is at each end, so the change isn't abrupt.</param>
/// <param name="MinLength">The shortest wait changed: shorter ones stay as they are.</param>
public sealed record VideoWaitOptionsModel(bool Cut, double Speed, TimeSpan Keep, TimeSpan MinLength)
{
    /// <summary>Waits of 2 s or more, 8 times as fast, keeping half a second at each end.</summary>
    public static VideoWaitOptionsModel Default { get; } =
        new(false, 8, TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(2));
}
