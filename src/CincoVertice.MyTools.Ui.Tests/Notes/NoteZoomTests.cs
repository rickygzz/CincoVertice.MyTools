using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

public class NoteZoomTests
{
    [Theory]
    [InlineData(100, NoteZoomStep.In, 110)]
    [InlineData(100, NoteZoomStep.Out, 90)]
    [InlineData(300, NoteZoomStep.In, 300)] // the largest stays
    [InlineData(50, NoteZoomStep.Out, 50)] // the smallest stays
    [InlineData(175, NoteZoomStep.Reset, 100)]
    [InlineData(112, NoteZoomStep.In, 125)] // written by hand: from the nearest step
    public void Of_GoesAStep(int zoom, NoteZoomStep step, int expected)
    {
        Assert.Equal(expected, NoteZoom.Of(zoom, step));
    }

    [Theory]
    [InlineData(0, 50)]
    [InlineData(1000, 300)]
    [InlineData(124, 125)]
    [InlineData(100, 100)]
    public void Valid_IsTheNearestStep(int zoom, int expected)
    {
        Assert.Equal(expected, NoteZoom.Valid(zoom));
    }
}
