namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A section dragged across the timeline's pictures, which puts the markers at its ends.</summary>
/// <param name="From">Where the drag started, in times of the result.</param>
/// <param name="To">Where the pointer is now; before <paramref name="From"/> when dragged to the left.</param>
/// <param name="IsDone">True when the mouse is let go.</param>
public sealed record VideoSectionDragModel(TimeSpan From, TimeSpan To, bool IsDone);
