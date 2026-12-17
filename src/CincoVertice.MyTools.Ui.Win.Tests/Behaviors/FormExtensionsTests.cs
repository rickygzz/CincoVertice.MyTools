using System.Drawing;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Behaviors;

public class FormExtensionsTests
{
    // A screen right of the main one, as a second monitor is, with a taskbar at the bottom
    private static readonly Rectangle _area = new(1920, 0, 1920, 1040);
    private static readonly Size _window = new(900, 600);

    [Theory]
    [InlineData(2880, 520, 2430, 220)] // the middle: centered on the cursor
    [InlineData(1930, 520, 1920, 220)] // near the left edge: against it
    [InlineData(3830, 520, 2940, 220)] // near the right edge: against it
    [InlineData(2880, 10, 2430, 0)] // near the top: against it
    [InlineData(2880, 1035, 2430, 440)] // near the taskbar: above it
    public void PlacedAt_CentersOnTheCursor_InsideTheScreen(int x, int y, int left, int top)
    {
        Assert.Equal(new Point(left, top), FormExtensions.PlacedAt(new Point(x, y), _window, _area));
    }

    [Fact]
    public void PlacedAt_AWindowLargerThanTheScreen_StartsAtItsTopLeft()
    {
        Assert.Equal(
            new Point(1920, 0),
            FormExtensions.PlacedAt(new Point(3830, 1035), new Size(2000, 1200), _area));
    }
}
