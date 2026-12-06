using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.Win.Tests.JsonEditor;
using CincoVertice.MyTools.Ui.Win.VideoEditor;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.VideoEditor;

public sealed class VideoEditorFormTests
{
    private static readonly VideoInfoModel _video = new(@"C:\Videos\trip.mp4", TimeSpan.FromSeconds(10), 640, 360, 25);

    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void Keys_DoNothingBeforeAVideo_ThenRaiseTheirCommands()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm();
            var raised = new List<string>();
            form.SplitRequested += (_, _) => raised.Add("Split");
            form.PlayToggled += (_, _) => raised.Add("Play");
            form.DeleteRequested += (_, _) => raised.Add("Delete");
            form.StepRequested += (_, step) => raised.Add(step.ToString());
            form.OpenRequested += (_, _) => raised.Add("Open");
            form.UndoRequested += (_, _) => raised.Add("Undo");

            // Act: before a video, only Ctrl+O and Ctrl+Z
            form.Press(Keys.S);
            form.Press(Keys.Control | Keys.O);
            form.Press(Keys.Control | Keys.Z);
            form.ShowVideo(_video);
            form.ShowCommands(new VideoCommandsModel(true, true, true, false, false, true));
            form.Press(Keys.S);
            form.Press(Keys.Space);
            form.Press(Keys.Delete);
            form.Press(Keys.Shift | Keys.Right);
            form.Press(Keys.Home);

            // Assert
            Assert.Equal(["Open", "Undo", "Split", "Play", "Delete", "SecondForward", "Start"], raised);
        });
    }

    [Fact]
    public void Timeline_PlacesThePartsAcrossItsWidth_AndFindsTheirEdges()
    {
        StaThread.Run(() =>
        {
            // Arrange: 0-4 and 6-10, 8 s across the timeline
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(4)), new(S(6), S(10))], null);
            float start = timeline.XOf(S(0));
            float end = timeline.XOf(S(8));
            int middle = (int)timeline.XOf(S(4));

            // Assert
            Assert.InRange(timeline.TimeAt(middle).TotalSeconds, 3.95, 4.05);
            Assert.Equal(S(0), timeline.TimeAt(-50));
            Assert.Equal(S(8), timeline.TimeAt(5000));
            Assert.Equal((0, true), timeline.EdgeAt((int)start + 2));
            Assert.Equal((0, false), timeline.EdgeAt(middle - 2));
            Assert.Equal((1, true), timeline.EdgeAt(middle + 2));
            Assert.Equal((1, false), timeline.EdgeAt((int)end - 1));
            Assert.Null(timeline.EdgeAt((int)timeline.XOf(S(2))));
        });
    }

    [Fact]
    public void ShowFrame_ShowsTheImage_AndExportingShowsCancel()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm();
            using var bitmap = new Bitmap(64, 36);
            using var png = new MemoryStream();
            bitmap.Save(png, ImageFormat.Png);
            bool cancelled = false;
            form.ExportCancelled += (_, _) => cancelled = true;

            // Act
            form.ShowFrame(png.ToArray());
            form.ShowExporting(40);
            form.Press(Keys.Escape);

            // Assert
            Assert.Equal(new Size(64, 36), form.Frame!.Size);
            Assert.True(cancelled);
            form.ShowFrame(null);
            Assert.Null(form.Frame);
        });
    }
}
