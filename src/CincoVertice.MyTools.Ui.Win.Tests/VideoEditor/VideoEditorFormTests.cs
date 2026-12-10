using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Enums;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Tests.JsonEditor;
using CincoVertice.MyTools.Ui.Win.VideoEditor;
using CincoVertice.MyTools.Ui.Win.VideoEditor.Services;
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
            form.AddTextRequested += (_, _) => raised.Add("Text");

            // Act: before a video, only Ctrl+O and Ctrl+Z
            form.Press(Keys.S);
            form.Press(Keys.Control | Keys.O);
            form.Press(Keys.Control | Keys.Z);
            form.ShowVideo(_video);
            form.ShowCommands(new VideoCommandsModel(true, true, true, false, false, true, CanAddText: true));
            form.Press(Keys.S);
            form.Press(Keys.T);
            form.Press(Keys.Space);
            form.Press(Keys.Delete);
            form.Press(Keys.Shift | Keys.Right);
            form.Press(Keys.Home);

            // Assert
            Assert.Equal(["Open", "Undo", "Split", "Text", "Play", "Delete", "SecondForward", "Start"], raised);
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
    public void Timeline_FindsTheMarkers_OnTheRuler_AndOnTheStripOnceMovedIn()
    {
        StaThread.Run(() =>
        {
            // Arrange: 0-4 and 6-10, 8 s, the markers at the ends
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(4)), new(S(6), S(10))], null);
            form.ShowMarkers(new VideoMarkersModel(S(0), S(8)));
            int ruler = timeline.Strip.Top - 4;
            int strip = timeline.Strip.Top + timeline.Strip.Height / 2;
            int start = (int)timeline.XOf(S(0));
            int end = (int)timeline.XOf(S(8));

            // Assert: on the ruler; on the strip, at an end, the edge trims as before
            Assert.Equal(true, timeline.MarkerAt(new Point(start + 1, ruler)));
            Assert.Equal(false, timeline.MarkerAt(new Point(end - 1, ruler)));
            Assert.Null(timeline.MarkerAt(new Point(start + 1, strip)));
            Assert.Null(timeline.MarkerAt(new Point((int)timeline.XOf(S(3)), ruler)));

            // Moved in, their lines on the strip too
            form.ShowMarkers(new VideoMarkersModel(S(2), S(6)));
            Assert.Equal(true, timeline.MarkerAt(new Point((int)timeline.XOf(S(2)), strip)));
            Assert.Equal(false, timeline.MarkerAt(new Point((int)timeline.XOf(S(6)), strip)));
        });
    }

    [Fact]
    public void TimeBar_ShowsTheMarkersAndPlayhead_AndRaisesWhatIsTypedOrStepped()
    {
        StaThread.Run(() =>
        {
            // Arrange: markers before the parts, as the presenter sends them when a video opens
            using var form = new VideoEditorForm { Size = new Size(1000, 700) };
            form.Show();
            var entered = new List<VideoTimeEntryModel>();
            form.TimeEntered += (_, entry) => entered.Add(entry);
            form.ShowVideo(_video);
            form.ShowMarkers(new VideoMarkersModel(S(0), S(10)));
            form.ShowSegments([new(S(0), S(10))], null);
            form.ShowPlayhead(S(3.5));

            // Assert: shown, nothing raised for it
            Assert.Equal("0:00.00", form.StartTimeBox.Text);
            Assert.Equal("0:03.50", form.PlayheadTimeBox.Text);
            Assert.Equal("0:10.00", form.EndTimeBox.Text);
            Assert.Equal("Length: 10.00 s", form.SelectionLength.Text);
            Assert.Empty(entered);

            // A section selected: its length in seconds, with minutes beside from one
            form.ShowMarkers(new VideoMarkersModel(S(2), S(6.5)));
            Assert.Equal("Length: 4.50 s", form.SelectionLength.Text);
            form.ShowMarkers(new VideoMarkersModel(S(0), S(75.25)));
            Assert.Equal("Length: 75.25 s (1:15.25)", form.SelectionLength.Text);
            form.ShowMarkers(new VideoMarkersModel(S(0), S(10)));

            // Act: typed, then a frame up (25 a second), then over the end
            form.StartTimeBox.Type("0:02");
            form.PlayheadTimeBox.UpButton();
            form.EndTimeBox.Type("75");

            // Assert
            Assert.Equal(
                [
                    new VideoTimeEntryModel(VideoTimeField.Start, S(2)),
                    new VideoTimeEntryModel(VideoTimeField.Playhead, S(3.54)),
                    new VideoTimeEntryModel(VideoTimeField.End, S(10)),
                ],
                entered);
        });
    }

    [Fact]
    public void Timeline_ShowsWhatTheFileLeavesOut_WhereThePartsMeet()
    {
        StaThread.Run(() =>
        {
            // Arrange: 0-4 and 6-10 of a 10 s file, 4-6 cut where they meet
            using var timeline = new VideoTimelineControl { Size = new Size(800, 200) };
            timeline.ShowSegments([new(S(0), S(4)), new(S(6), S(10))], null);
            using var before = new Bitmap(timeline.Width, timeline.Height);
            timeline.DrawToBitmap(before, timeline.ClientRectangle);

            // Act
            timeline.ShowGaps([new VideoGapModel(S(4), S(2))]);
            using var after = new Bitmap(timeline.Width, timeline.Height);
            timeline.DrawToBitmap(after, timeline.ClientRectangle);

            // Assert: a red label at the bottom of the strip, over the joint
            var at = new Point((int)timeline.XOf(S(4)) + 12, timeline.Strip.Bottom - timeline.LogicalToDeviceUnits(6));
            Color label = after.GetPixel(at.X, at.Y);
            Assert.NotEqual(before.GetPixel(at.X, at.Y), label);
            Assert.True(label.R > 120 && label.G < 100, $"{label}");
        });
    }

    [Fact]
    public void TimeBar_ShowsTheSelectedItemsTimes_OnlyWhileOneIsSelected_AndRaisesThemTyped()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm { Size = new Size(1000, 700) };
            form.Show();
            var entered = new List<VideoTimeEntryModel>();
            form.TimeEntered += (_, entry) => entered.Add(entry);
            form.ShowVideo(_video);
            form.ShowSegments([new(S(0), S(10))], null);
            Assert.False(form.ItemStartTimeBox.Visible);

            // Act
            form.ShowSelectedTimes(new VideoItemTimesModel("Drawing", S(4), S(7)));
            form.ItemEndTimeBox.Type("8.5");

            // Assert: "Drawing from: [start] to: [end]", in that order
            Assert.True(form.ItemStartTimeBox.Visible && form.ItemEndTimeBox.Visible);
            Assert.Equal("Drawing fro&m:", form.ItemTimesLabel.Text);
            Assert.Equal("0:04.00", form.ItemStartTimeBox.Text);
            Assert.True(form.ItemTimesLabel.PointToScreen(Point.Empty).X >= form.EndTimeBox.RectangleToScreen(form.EndTimeBox.ClientRectangle).Right);
            Assert.True(form.ItemTimesLabel.Right <= form.ItemStartTimeBox.Left);
            Assert.True(form.ItemStartTimeBox.Right <= form.ItemToTimesLabel.Left);
            Assert.True(form.ItemToTimesLabel.Right <= form.ItemEndTimeBox.Left);
            Assert.Equal([new VideoTimeEntryModel(VideoTimeField.ItemEnd, S(8.5))], entered);

            form.ShowSelectedTimes(null);
            Assert.False(form.ItemStartTimeBox.Visible || form.ItemTimesLabel.Visible);
        });
    }

    [Fact]
    public void TimeBar_TheViewMenuHidesIt_AndTypingInItIsntAShortcut()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm { Size = new Size(1000, 700) };
            form.Show();
            form.ShowVideo(_video);
            form.ShowSegments([new(S(0), S(10))], null);
            var raised = new List<string>();
            form.SplitRequested += (_, _) => raised.Add("Split");

            // Act: S typed in a time box, then in the window
            form.EndTimeBox.Focus();
            form.Press(Keys.S);
            form.TimelineControl.Focus();
            form.Press(Keys.S);
            form.TimeBarMenuItem.PerformClick();

            // Assert
            Assert.Equal(["Split"], raised);
            Assert.False(form.EndTimeBox.Parent!.Visible);
            form.TimeBarMenuItem.PerformClick();
            Assert.True(form.EndTimeBox.Parent!.Visible);
        });
    }

    [Fact]
    public void Timeline_DraggingOnThePictures_SelectsASection_AndAClickDoesNot()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(10))], null);
            form.ShowMarkers(new VideoMarkersModel(S(0), S(10)));
            var sections = new List<VideoSectionDragModel>();
            form.SectionDragged += (_, drag) => sections.Add(drag);
            int strip = timeline.Strip.Top + timeline.Strip.Height / 2;
            void Send(WM message, float x, nint buttons) =>
                User32.SendMessage(timeline.Handle, (uint)message, buttons, (strip << 16) | ((int)x & 0xFFFF));

            // Act: a click, then a drag from 2 s to 6 s
            Send(WM.WM_LBUTTONDOWN, timeline.XOf(S(5)), 1);
            Send(WM.WM_LBUTTONUP, timeline.XOf(S(5)), 0);
            Send(WM.WM_LBUTTONDOWN, timeline.XOf(S(2)), 1);
            Send(WM.WM_MOUSEMOVE, timeline.XOf(S(4)), 1);
            Send(WM.WM_LBUTTONUP, timeline.XOf(S(6)), 0);

            // Assert
            Assert.Equal(2, sections.Count);
            Assert.False(sections[0].IsDone);
            Assert.True(sections[^1].IsDone);
            Assert.InRange(sections[^1].From.TotalSeconds, 1.95, 2.05);
            Assert.InRange(sections[^1].To.TotalSeconds, 5.95, 6.05);
        });
    }

    [Fact]
    public void Timeline_RightClickMenus_SplitAtAMarker_AndDeleteThePartClicked()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(4)), new(S(6), S(10))], null);
            form.ShowMarkers(new VideoMarkersModel(S(2), S(8)));
            var raised = new List<string>();
            form.SplitAtMarkerRequested += (_, isStart) => raised.Add($"Split at {(isStart ? "start" : "end")}");
            form.CutShadedRequested += (_, _) => raised.Add("Cut");
            form.SplitSectionRequested += (_, _) => raised.Add("Split both");
            form.SegmentSelected += (_, index) => raised.Add($"Select {index}");
            form.DeleteRequested += (_, _) => raised.Add("Delete");
            int strip = timeline.Strip.Top + timeline.Strip.Height / 2;

            // Act: the start marker's menu, then the second part's
            ContextMenuStrip marker = timeline.MenuAt(new Point((int)timeline.XOf(S(2)), strip))!;
            ToolStripItem[] markerItems = [.. marker.Items.Cast<ToolStripItem>()];
            markerItems.Single(item => item.Text == "&Split here").PerformClick();
            markerItems.Single(item => item.Text == "&Cut the shaded parts").PerformClick();
            ContextMenuStrip part = timeline.MenuAt(new Point((int)timeline.XOf(S(5)), strip))!;
            ToolStripItem[] partItems = [.. part.Items.Cast<ToolStripItem>()];
            partItems.Single(item => item.Text == "Split at &both ends of the selection").PerformClick();
            partItems.Single(item => item.Text == "&Delete this part").PerformClick();

            // Assert
            Assert.NotSame(marker, part);
            Assert.Equal(["Split at start", "Cut", "Select 1", "Split both", "Delete"], raised);

            // One part: nothing to delete, and nothing selected to split or cut
            form.ShowSegments([new(S(0), S(10))], null);
            form.ShowMarkers(new VideoMarkersModel(S(0), S(10)));
            Assert.All(
                timeline.MenuAt(new Point((int)timeline.XOf(S(5)), strip))!.Items.Cast<ToolStripItem>(),
                item => Assert.False(item.Enabled));
            ContextMenuStrip ends = timeline.MenuAt(new Point((int)timeline.XOf(S(0)) + 1, timeline.Strip.Top - 4))!;
            Assert.All(ends.Items.Cast<ToolStripItem>().Where(item => item is ToolStripMenuItem), item => Assert.False(item.Enabled));
        });
    }

    [Fact]
    public void Picture_FindsTheTextShowingUnderTheMouse_AndADragMovesIt()
    {
        StaThread.Run(() =>
        {
            // Arrange: a text in the middle from 1 s to 4 s
            using var form = new VideoEditorForm { Size = new Size(1000, 700) };
            form.Show();
            form.ShowVideo(_video);
            VideoTextModel text = new("Beach", S(1), S(4), 0.5, 0.5, 0.1, "#FFFFFF", true);
            form.ShowTexts([text], null);
            RectangleF picture = form.PictureArea;
            var middle = Point.Round(new PointF(picture.Left + picture.Width / 2, picture.Top + picture.Height / 2));
            var dragged = new List<VideoTextDragModel>();
            form.TextDragged += (_, drag) => dragged.Add(drag);

            // Act & Assert: only while it shows
            Assert.Null(form.TextAt(middle));
            form.ShowPlayhead(S(2));
            Assert.Equal(0, form.TextAt(middle));
            Assert.Null(form.TextAt(Point.Round(picture.Location)));
            Assert.Equal(640f / 360, picture.Width / picture.Height, 2);

            // A tenth of the picture to the right
            int step = (int)Math.Round(picture.Width / 10);
            form.DragOnPicture(middle, new Point(middle.X + step, middle.Y));
            Assert.True(dragged[^1].IsDone);
            Assert.Equal(0.6, dragged[^1].Text.X, 2);
            Assert.Equal(VideoTextEdge.None, dragged[^1].Edge);
        });
    }

    [Fact]
    public void Timeline_PutsTextsInTheirRow_AndTellsAnEndFromTheMiddle()
    {
        StaThread.Run(() =>
        {
            // Arrange: 10 s, a text from 2 s to 6 s
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(10))], null);
            form.ShowTexts([new("Beach", S(2), S(6), 0.5, 0.85, 0.07, "#FFFFFF", true)], 0);
            RectangleF box = timeline.TextBoxOf(0);
            int y = (int)(box.Top + box.Height / 2);

            // Assert
            Assert.Equal(timeline.XOf(S(2)), box.Left);
            Assert.Equal(timeline.XOf(S(6)), box.Right, 1);
            Assert.Equal((0, VideoTextEdge.Start), timeline.TextAt(new Point((int)box.Left + 1, y)));
            Assert.Equal((0, VideoTextEdge.End), timeline.TextAt(new Point((int)box.Right - 1, y)));
            Assert.Equal((0, VideoTextEdge.None), timeline.TextAt(new Point((int)timeline.XOf(S(4)), y)));
            Assert.Null(timeline.TextAt(new Point((int)timeline.XOf(S(8)), y)));
        });
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    public void TextWindow_ScaledForAMonitor_HasNoRowOverAnother(float scale)
    {
        StaThread.Run(() =>
        {
            // Arrange: as WinForms rescales it on a monitor at this scaling
            VideoTextModel text = new("Hola", S(1), S(4), 0.3, 0.2, 0.07, "#FFFFFF", true);
            using var form = new VideoTextForm(text, isNew: true);
            form.Show();
            form.Scale(new SizeF(scale, scale));
            form.PerformLayout();
            Rectangle BoundsOf(string name) =>
                form.RectangleToClient(form.Controls.Find(name, true).Single().RectangleToScreen(
                    form.Controls.Find(name, true).Single().ClientRectangle));

            // Act
            Rectangle[] rows =
            [
                BoundsOf("TextLabel"), BoundsOf("WordsBox"), BoundsOf("StylePanel"), BoundsOf("BackgroundBox"),
                BoundsOf("ButtonsPanel"),
            ];

            // Assert: each below the one before, all inside the window
            for (int index = 1; index < rows.Length; index++)
            {
                Assert.True(rows[index].Top >= rows[index - 1].Bottom, $"Row {index} overlaps row {index - 1} at {scale}");
            }

            Assert.True(rows[^1].Bottom <= form.ClientSize.Height);
            Assert.True(BoundsOf("WordsBox").Height > 40);
        });
    }

    [Fact]
    public void TextWindow_GivesWhatItSaysAndHowItLooks_AndCtrlEnterIsOk()
    {
        StaThread.Run(() =>
        {
            // Arrange
            VideoTextModel text = new("Beach", S(1), S(4), 0.3, 0.2, 0.07, "#FFCC00", false);
            using var form = new VideoTextForm(text, isNew: false);

            // Act
            form.Box.Text = "Day one\r\nat the beach";
            bool handled = form.Press(Keys.Control | Keys.Enter);

            // Assert
            Assert.True(handled);
            Assert.Equal(DialogResult.OK, form.DialogResult);
            Assert.Equal(text with { Text = "Day one\nat the beach" }, form.Result);
            Assert.Equal("Change text", VersionInTitle.Without(form.Text));
        });
    }

    [Fact]
    public void Renderer_DrawsTheTextOverATransparentPicture_InsideItsBox()
    {
        // Arrange: white on a dark box, in the middle
        VideoTextModel text = new("Beach day", S(0), S(1), 0.5, 0.5, 0.15, "#FFFFFF", true);
        var frame = new RectangleF(0, 0, 640, 360);

        // Act
        using Bitmap image = VideoTextRenderer.Render(text, new Size(640, 360));
        RectangleF box = VideoTextRenderer.BoundsOf(text, frame);

        // Assert: transparent outside its box, dark inside it, centered
        Assert.Equal(0, image.GetPixel(5, 5).A);
        Assert.True(image.GetPixel((int)box.Left + 3, (int)(box.Top + box.Height / 2)).A > 100);
        Assert.Equal(320, box.Left + box.Width / 2, 1);
        Assert.Equal(180, box.Top + box.Height / 2, 1);
        Assert.InRange(box.Height, 54, 54 * 1.5);
    }

    [Fact]
    public void SpeedMenu_ShowsThePartsSpeed_AndRaisesTheOneChosen()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm();
            var chosen = new List<double>();
            form.SpeedRequested += (_, speed) => chosen.Add(speed);

            // Act
            form.ShowCommands(new VideoCommandsModel(true, true, true, false, false, true, true, Speed: 2));
            (string Text, double? Ticked) fast = form.SpeedShown;
            form.ChooseSpeed(0.5);
            form.ShowCommands(new VideoCommandsModel(true, true, true, false, false, true, true, Speed: 1));
            (string Text, double? Ticked) normal = form.SpeedShown;

            // Assert
            Assert.Equal(("Speed 2×", 2), fast);
            Assert.Equal(("Speed", 1), normal);
            Assert.Equal([0.5], chosen);
        });
    }

    [Fact]
    public void VolumeMenu_SaysWhoseVolume_AndRaisesTheOneChosen()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm();
            var chosen = new List<double>();
            form.VolumeRequested += (_, volume) => chosen.Add(volume);

            // Act
            form.ShowCommands(new VideoCommandsModel(true, true, true, false, false, true, Volume: 0.5, IsSoundVolume: true));
            string sound = form.VolumeShown;
            form.ChooseVolume(0);
            form.ShowCommands(new VideoCommandsModel(true, true, true, false, false, true, Volume: 0));
            string video = form.VolumeShown;

            // Assert
            Assert.Equal("Sound 50%", sound);
            Assert.Equal("Video sound Off", video);
            Assert.Equal([0.0], chosen);
        });
    }

    [Fact]
    public void Timeline_PutsSoundsInTheirRow_AndTellsAnEndFromTheMiddle()
    {
        StaThread.Run(() =>
        {
            // Arrange: 10 s, a sound from 2 s to 6 s
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(10))], null);
            form.ShowSounds([new VideoSoundModel(@"C:\Music\beach.mp3", S(2), S(6), S(0), S(30))], null);
            RectangleF box = timeline.SoundBoxOf(0);
            int y = (int)(box.Top + box.Height / 2);

            // Assert: at the bottom, at its times
            Assert.InRange(timeline.ClientSize.Height - box.Bottom, 0, 20);
            Assert.Equal(timeline.XOf(S(2)), box.Left);
            Assert.Equal((0, VideoTextEdge.Start), timeline.SoundAt(new Point((int)box.Left + 1, y)));
            Assert.Equal((0, VideoTextEdge.End), timeline.SoundAt(new Point((int)box.Right - 1, y)));
            Assert.Equal((0, VideoTextEdge.None), timeline.SoundAt(new Point((int)timeline.XOf(S(4)), y)));
            Assert.Null(timeline.SoundAt(new Point((int)timeline.XOf(S(8)), y)));
        });
    }

    [Fact]
    public void Picture_FindsTheDrawingShowingUnderTheMouse_AndADragMovesWhatIsDrawn()
    {
        StaThread.Run(() =>
        {
            // Arrange: a box over the middle of the 640 by 360 video, from 1 s to 4 s
            using var form = new VideoEditorForm { Size = new Size(1000, 700) };
            form.Show();
            form.ShowVideo(_video);
            var box = new Ui.Snipping.Models.RectangleAnnotationModel(new Rectangle(220, 130, 200, 100), Color.Red, 8);
            form.ShowDrawings([new VideoDrawingModel([box], S(1), S(4))], null);
            RectangleF picture = form.PictureArea;
            float scale = picture.Width / 640;
            var onEdge = Point.Round(new PointF(picture.Left + 222 * scale, picture.Top + 180 * scale));
            var dragged = new List<VideoDrawingDragModel>();
            form.DrawingDragged += (_, drag) => dragged.Add(drag);

            // Act & Assert: only while it shows, on what is drawn
            Assert.Null(form.DrawingAt(onEdge));
            form.ShowPlayhead(S(2));
            Assert.Equal(0, form.DrawingAt(onEdge));
            Assert.Null(form.DrawingAt(Point.Round(picture.Location)));

            // A tenth of the picture to the right: 64 of the video's pixels
            int step = (int)Math.Round(picture.Width / 10);
            form.DragOnPicture(onEdge, new Point(onEdge.X + step, onEdge.Y));
            Assert.True(dragged[^1].IsDone);
            Rectangle moved = ((Ui.Snipping.Models.RectangleAnnotationModel)dragged[^1].Drawing.Annotations[0]).Bounds;
            Assert.InRange(moved.X, 282, 286);
            Assert.Equal(130, moved.Y);
        });
    }

    [Fact]
    public void Timeline_PutsDrawingsInTheirRow_BetweenTextsAndSounds()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(10))], null);
            var arrow = new Ui.Snipping.Models.ArrowAnnotationModel(new Point(0, 0), new Point(9, 9), Color.Red, 4);
            form.ShowTexts([new("Beach", S(2), S(6), 0.5, 0.85, 0.07, "#FFFFFF", true)], null);
            form.ShowDrawings([new VideoDrawingModel([arrow], S(2), S(6))], null);
            form.ShowSounds([new VideoSoundModel(@"C:\Music\beach.mp3", S(2), S(6), S(0), S(30))], null);
            RectangleF drawing = timeline.DrawingBoxOf(0);
            int y = (int)(drawing.Top + drawing.Height / 2);

            // Assert
            Assert.True(drawing.Top >= timeline.TextBoxOf(0).Bottom);
            Assert.True(drawing.Bottom <= timeline.SoundBoxOf(0).Top);
            Assert.Equal((0, VideoTextEdge.None), timeline.DrawingAt(new Point((int)timeline.XOf(S(4)), y)));
            Assert.Equal((0, VideoTextEdge.End), timeline.DrawingAt(new Point((int)drawing.Right - 1, y)));
            Assert.Equal("Arrow", VideoTimelineControl.DescriptionOf(new VideoDrawingModel([arrow, arrow], S(0), S(1))));
        });
    }

    [Fact]
    public void Draw_WithoutAnEditor_IsOff_AndTheDKeyDoesNothing()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm();
            int raised = 0;
            form.AddDrawingRequested += (_, _) => raised++;
            form.ShowVideo(_video);

            // Act
            form.ShowCommands(new VideoCommandsModel(true, true, true, false, false, true, CanAddDrawing: true));
            form.Press(Keys.D);

            // Assert
            Assert.Equal(0, raised);
        });
    }

    [Fact]
    public void SnipEditor_OverAVideo_HasDone_AndNoCropCopyOrSave()
    {
        StaThread.Run(() =>
        {
            // Act
            using var form = new Ui.Win.Snipping.SnipEditorForm(new Bitmap(64, 36), VideoDrawingEditor.Title);

            // Assert
            ToolStripItem[] items = [.. form.Controls.OfType<ToolStrip>().SelectMany(strip => strip.Items.Cast<ToolStripItem>())];
            Assert.True(items.Single(item => item.Name == "DoneButton").Available);
            Assert.All(
                items.Where(item => item.Name is "CropButton" or "CopyButton" or "CopyTextButton" or "SaveButton" or "OptionsDropDownButton"),
                item => Assert.False(item.Available));
            Assert.Equal(VideoDrawingEditor.Title, VersionInTitle.Without(form.Text));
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
