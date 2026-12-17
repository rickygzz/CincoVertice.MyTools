using CincoVertice.MyTools.Ui.Notes.Models;

namespace CincoVertice.MyTools.Ui.Notes.Services;

/// <summary>The notes window's zoom, in percent: a step at a time, as browsers zoom.</summary>
public static class NoteZoom
{
    public const int Default = 100;

    public static IReadOnlyList<int> Steps { get; } = [50, 67, 75, 80, 90, 100, 110, 125, 150, 175, 200, 250, 300];

    /// <returns>The zoom after a step from this one; the same at either end.</returns>
    public static int Of(int zoom, NoteZoomStep step)
    {
        int current = Valid(zoom);

        return step switch
        {
            NoteZoomStep.In => Steps.FirstOrDefault(each => each > current, Steps[^1]),
            NoteZoomStep.Out => Steps.LastOrDefault(each => each < current, Steps[0]),
            _ => Default,
        };
    }

    /// <returns>The step nearest to a zoom read from a file, which may have been written by hand.</returns>
    public static int Valid(int zoom) => Steps.MinBy(each => Math.Abs(each - zoom));
}
