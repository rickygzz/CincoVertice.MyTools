using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Enums;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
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
            int ruler = timeline.SecondTrack.Top - 6;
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
    public void Timeline_RightClickOnAPart_SplitsItWhereClicked_OrAtThePlayheadNearBy()
    {
        StaThread.Run(() =>
        {
            // Arrange: two parts, the playhead at 7 s, and a part of the second track from 1 s to 4 s
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(4)), new(S(6), S(10))], null);
            form.ShowOverlays([new VideoOverlayModel(new VideoSegmentModel(S(0), S(3)), S(1))], null);
            form.ShowPlayhead(S(7));
            var raised = new List<string>();
            form.PlayheadMoved += (_, time) => raised.Add($"Playhead {time.TotalSeconds:0.0}");
            form.SegmentSelected += (_, index) => raised.Add($"Select {index}");
            form.OverlaySelected += (_, index) => raised.Add($"Select second {index}");
            form.SplitRequested += (_, _) => raised.Add("Split");
            int strip = timeline.Strip.Top + timeline.Strip.Height / 2;
            int second = timeline.SecondTrack.Top + timeline.SecondTrack.Height / 2;
            ToolStripItem SplitHere(ContextMenuStrip menu) =>
                menu.Items.Cast<ToolStripItem>().Single(item => item.Text == "&Split here");

            // Act: on the first part at 2 s, then a pixel beside the playhead, then on the second track at 2.5 s
            SplitHere(timeline.MenuAt(new Point((int)timeline.XOf(S(2)), strip))!).PerformClick();
            SplitHere(timeline.MenuAt(new Point((int)timeline.XOf(S(7)) + 1, strip))!).PerformClick();
            SplitHere(timeline.MenuAt(new Point((int)timeline.XOf(S(2.5)), second))!).PerformClick();

            // Assert
            Assert.Equal(
                [
                    "Select 0", "Playhead 2.0", "Split",
                    "Select 1", "Playhead 7.0", "Split",
                    "Select second 0", "Playhead 2.5", "Split",
                ],
                raised);

            // At a part's very edge there's nothing to split
            Assert.False(SplitHere(timeline.MenuAt(new Point((int)timeline.XOf(S(4)) - 1, strip))!).Enabled);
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

            // One part: nothing to delete, and nothing selected to split or cut; it can still be split where clicked, go up a
            // track, and fade
            form.ShowSegments([new(S(0), S(10))], null);
            form.ShowMarkers(new VideoMarkersModel(S(0), S(10)));
            Assert.All(
                timeline.MenuAt(new Point((int)timeline.XOf(S(5)), strip))!.Items.Cast<ToolStripItem>()
                    .Where(item => item is ToolStripMenuItem
                        && item.Text is not ("&Split here" or "&Move to the second track" or "Fade &in" or "Fade &out")),
                item => Assert.False(item.Enabled));
            ContextMenuStrip ends = timeline.MenuAt(new Point((int)timeline.XOf(S(0)) + 1, timeline.SecondTrack.Top - 6))!;
            Assert.All(ends.Items.Cast<ToolStripItem>().Where(item => item is ToolStripMenuItem), item => Assert.False(item.Enabled));

            // A blank can't go up
            form.ShowSegments([new(S(0), S(4)), VideoSegmentModel.Blank(S(6))], null);
            Assert.False(timeline.MenuAt(new Point((int)timeline.XOf(S(7)), strip))!.Items.Cast<ToolStripItem>()
                .Single(item => item.Text == "&Move to the second track").Enabled);
        });
    }

    [Fact]
    public void Timeline_Zooms_FollowsThePlayhead_ScrollsWithTheWheel_AndShowsAllAgain()
    {
        StaThread.Run(() =>
        {
            // Arrange: 10 s
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(10))], null);
            form.ShowPlayhead(S(1));
            float playhead = timeline.XOf(S(1));

            // Act: in twice (10 / 2.25 s shown), around the playhead
            timeline.ZoomIn();
            timeline.ZoomIn();

            // Assert: the playhead stays where it was on the screen, a tenth across, so 0.56 s to 5 s shows
            Assert.True(timeline.IsZoomed);
            Assert.InRange(timeline.View.VisibleOf(S(10)).TotalSeconds, 4.4, 4.5);
            Assert.InRange(timeline.XOf(S(1)), playhead - 1, playhead + 1);
            Assert.InRange(timeline.TimeAt(timeline.Strip.Right).TotalSeconds, 4.95, 5.05);

            // The playhead past what shows: the view turns the page to it
            form.ShowPlayhead(S(8));
            Assert.InRange(timeline.XOf(S(8)), timeline.Strip.Left, timeline.Strip.Right);

            // The wheel scrolls back an eighth of what shows
            TimeSpan before = timeline.View.Start;
            Point screen = timeline.PointToScreen(new Point(timeline.Strip.Left + 50, timeline.Strip.Top + 5));
            User32.SendMessage(timeline.Handle, (uint)WM.WM_MOUSEWHEEL, 120 << 16, (screen.Y << 16) | (screen.X & 0xFFFF));
            Assert.InRange((before - timeline.View.Start).TotalSeconds, 0.5, 0.6);

            // Whole video shows all of it
            timeline.ZoomToFit();
            Assert.False(timeline.IsZoomed);
            Assert.Equal(S(0), timeline.TimeAt(timeline.Strip.Left));
        });
    }

    [Fact]
    public void Timeline_DraggingAMarker_SnapsToAnEdgeInReach_UnlessSnappingIsOff()
    {
        StaThread.Run(() =>
        {
            // Arrange: 0-4 and 6-10, so the parts meet at 4 s
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(4)), new(S(6), S(10))], null);
            form.ShowMarkers(new VideoMarkersModel(S(0), S(8)));
            form.ShowPlayhead(S(7));
            var moved = new List<TimeSpan>();
            form.MarkerMoved += (_, drag) => moved.Add(drag.Time);
            int ruler = timeline.SecondTrack.Top - 6;
            void Drag(float to)
            {
                void Send(WM message, float x, nint buttons) =>
                    User32.SendMessage(timeline.Handle, (uint)message, buttons, (ruler << 16) | ((int)x & 0xFFFF));
                Send(WM.WM_LBUTTONDOWN, timeline.XOf(S(0)) + 1, 1);
                Send(WM.WM_MOUSEMOVE, to, 1);
                Send(WM.WM_LBUTTONUP, to, 0);
            }

            // Act & Assert: 4 pixels past where the parts meet, the start marker lands on it; near the playhead, on it
            Drag(timeline.XOf(S(4)) + 4);
            Assert.Equal(S(4), moved[^1]);
            Drag(timeline.XOf(S(7)) - 5);
            Assert.Equal(S(7), moved[^1]);

            // Snapping off: where it's let go
            timeline.SnapEnabled = false;
            Drag(timeline.XOf(S(4)) + 4);
            Assert.NotEqual(S(4), moved[^1]);
            Assert.InRange(moved[^1].TotalSeconds, 4.01, 4.1);
        });
    }

    [Fact]
    public void Timeline_SecondTrack_SelectsItsParts_DragsThemBetweenTracks_AndTrimsTheirEdges()
    {
        StaThread.Run(() =>
        {
            // Arrange: 0-4 and 6-10 on the first track (8 s), 2 s of another file at 5 s on the second
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(4)), new(S(6), S(10))], null);
            form.ShowOverlays([new VideoOverlayModel(new VideoSegmentModel(S(0), S(2)) { File = @"C:\Videos\b.mp4" }, S(5))], null);
            var raised = new List<string>();
            form.OverlaySelected += (_, index) => raised.Add($"Overlay {index}");
            form.SegmentSelected += (_, index) => raised.Add($"Part {index}");
            form.PartMoved += (_, move) => raised.Add(
                $"Move {(move.FromSecondTrack ? 2 : 1)}:{move.Index} to {(move.ToSecondTrack ? 2 : 1)} at {Math.Round(move.At.TotalSeconds)}");
            form.TrimRequested += (_, trim) => raised.Add($"Trim {(trim.OnSecondTrack ? 2 : 1)}:{trim.Index} {(trim.IsStart ? "start" : "end")}");
            form.SectionDragged += (_, _) => raised.Add("Section");
            int second = timeline.SecondTrack.Top + timeline.SecondTrack.Height / 2;
            int first = timeline.Strip.Top + timeline.Strip.Height / 2;
            void Send(WM message, float x, int y, nint buttons) =>
                User32.SendMessage(timeline.Handle, (uint)message, buttons, (y << 16) | ((int)x & 0xFFFF));

            // Assert: its part found, its ends told from its middle
            Assert.Equal((0, VideoTextEdge.None), timeline.OverlayAt(new Point((int)timeline.XOf(S(6)), second)));
            Assert.Equal((0, VideoTextEdge.Start), timeline.OverlayAt(new Point((int)timeline.XOf(S(5)) + 1, second)));
            Assert.Null(timeline.OverlayAt(new Point((int)timeline.XOf(S(2)), second)));
            Assert.Null(timeline.MarkerAt(new Point((int)timeline.XOf(S(0)) + 1, second)));

            // Act: its part dragged a second later, down to the first track, then a part of the first dragged up
            Send(WM.WM_LBUTTONDOWN, timeline.XOf(S(6)), second, 1);
            Send(WM.WM_MOUSEMOVE, timeline.XOf(S(6.5)), second, 1);
            Send(WM.WM_LBUTTONUP, timeline.XOf(S(7)), second, 0);
            Send(WM.WM_LBUTTONDOWN, timeline.XOf(S(6)), second, 1);
            Send(WM.WM_MOUSEMOVE, timeline.XOf(S(6)), first, 1);
            Send(WM.WM_LBUTTONUP, timeline.XOf(S(6)), first, 0);
            Send(WM.WM_LBUTTONDOWN, timeline.XOf(S(1)), first, 1);
            Send(WM.WM_MOUSEMOVE, timeline.XOf(S(1)), second, 1);
            Send(WM.WM_LBUTTONUP, timeline.XOf(S(2)), second, 0);

            // Its start's edge trims it
            Send(WM.WM_LBUTTONDOWN, timeline.XOf(S(5)) + 1, second, 1);
            Send(WM.WM_LBUTTONUP, timeline.XOf(S(5)) + 10, second, 0);

            // Assert: no section from a part dragged up
            Assert.Equal(
            [
                "Overlay 0", "Move 2:0 to 2 at 6",
                "Overlay 0", "Move 2:0 to 1 at 5",
                "Part 0", "Move 1:0 to 2 at 1",
                "Overlay 0", "Trim 2:0 start",
            ], raised);

            // Its menu moves it down
            raised.Clear();
            ContextMenuStrip menu = timeline.MenuAt(new Point((int)timeline.XOf(S(6)), second))!;
            menu.Items.Cast<ToolStripItem>().Single(item => item.Text == "&Move to the first track").PerformClick();
            Assert.Equal(["Overlay 0", "Move 2:0 to 1 at 5"], raised);
        });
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
            form.ShowCommands(new VideoCommandsModel(true, true, true, false, false, true, Speed: 2));
            (string Text, double? Ticked) fast = form.SpeedShown;
            form.ChooseSpeed(0.5);
            form.ShowCommands(new VideoCommandsModel(true, true, true, false, false, true, Speed: 1));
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
    public void Timeline_PutsDrawingsInTheirRow_BetweenThePartsAndTheSounds()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(10))], null);
            var arrow = new Ui.Snipping.Models.ArrowAnnotationModel(new Point(0, 0), new Point(9, 9), Color.Red, 4);
            form.ShowDrawings([new VideoDrawingModel([arrow], S(2), S(6))], null);
            form.ShowSounds([new VideoSoundModel(@"C:\Music\beach.mp3", S(2), S(6), S(0), S(30))], null);
            RectangleF drawing = timeline.DrawingBoxOf(0);
            int y = (int)(drawing.Top + drawing.Height / 2);

            // Assert
            Assert.True(drawing.Top >= timeline.Strip.Bottom);
            Assert.True(drawing.Bottom <= timeline.SoundBoxOf(0).Top);
            Assert.Equal((0, VideoTextEdge.None), timeline.DrawingAt(new Point((int)timeline.XOf(S(4)), y)));
            Assert.Equal((0, VideoTextEdge.End), timeline.DrawingAt(new Point((int)drawing.Right - 1, y)));
            Assert.Equal("Arrow", VideoTimelineControl.DescriptionOf(new VideoDrawingModel([arrow, arrow], S(0), S(1))));
        });
    }

    [Fact]
    public void WaitsDialog_StartsFromTheOptionsGiven_AndSaysWhatEachChoiceDoes()
    {
        StaThread.Run(() =>
        {
            // Arrange: describe says what it's given
            using var dialog = new VideoWaitsForm(
                VideoWaitOptionsModel.Default with { Speed = 16 },
                options => $"{(options.Cut ? "cut" : $"{options.Speed}x")} from {options.MinLength.TotalSeconds} s");
            dialog.Show();

            // Assert
            Assert.Equal(VideoWaitOptionsModel.Default with { Speed = 16 }, dialog.Options);
            Assert.Equal("16x from 2 s", dialog.Description);

            // Act: cut, of 5 s or more
            dialog.Cut.Checked = true;
            dialog.MinLength.Value = 5;

            // Assert
            Assert.Equal("cut from 5 s", dialog.Description);
            Assert.Equal(new VideoWaitOptionsModel(true, 16, TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(5)), dialog.Options);
        });
    }

    [Fact]
    public void SaveDialog_StartsFromTheChoicesGiven_SaysTheSizeAtOnce_ThenMeasured_AndSwitchesToAGifAndBack()
    {
        StaThread.Run(() =>
        {
            // Arrange: describe and measure say what they're given
            var video = new VideoInfoModel(@"C:\Videos\trip.mp4", S(95), 1280, 720, 30);
            VideoSaveDialogModel model = VideoSaveSizes.DialogOf(video, VideoSaveChoicesModel.Default with { Height = 480 }, S(95));
            using var dialog = new VideoSaveForm(
                model,
                choices => choices.IsGif ? $"gif {choices.GifWidth}" : $"at once {choices.Height} {choices.Quality}",
                (choices, _) => Task.FromResult($"measured {choices.Height} {choices.Quality}"));
            dialog.Show();

            // Assert
            Assert.False(dialog.Gif.Checked);
            Assert.Equal(480, dialog.Choices.Height);
            Assert.Equal("at once 480 Best", dialog.Estimate);
            Assert.False(dialog.TargetChoice.Enabled);

            // Act: fit in 8 MB
            dialog.QualityChoice.SelectedIndex = model.Qualities.Select(quality => quality.Value).ToList().IndexOf(VideoSaveQuality.FitSize);
            dialog.TargetChoice.Value = 8;

            // Assert: said at once, then measured
            Assert.True(dialog.TargetChoice.Enabled);
            Assert.Equal("at once 480 FitSize", dialog.Estimate);
            dialog.MeasureNowAsync().GetAwaiter().GetResult();
            Assert.Equal("measured 480 FitSize", dialog.Estimate);
            Assert.Equal(
                VideoSaveChoicesModel.Default with { Height = 480, Quality = VideoSaveQuality.FitSize, TargetMegabytes = 8 },
                dialog.Choices);

            // Act: a GIF, its own width the video's
            dialog.Gif.Checked = true;
            dialog.SizeChoice.SelectedIndex = 0;

            // Assert: its widths, and no quality
            Assert.Equal(model.GifSizes.Count, dialog.SizeChoice.Items.Count);
            Assert.False(dialog.QualityChoice.Enabled);
            Assert.False(dialog.TargetChoice.Enabled);
            Assert.Equal("gif 0", dialog.Estimate);
            Assert.True(dialog.Choices.IsGif);
            Assert.Equal(0, dialog.Choices.GifWidth);

            // Back to an MP4: its choices as they were
            dialog.Mp4.Checked = true;
            Assert.Equal(model.Sizes.Count, dialog.SizeChoice.Items.Count);
            Assert.Equal("at once 480 FitSize", dialog.Estimate);
            Assert.Equal(
                VideoSaveChoicesModel.Default with { Height = 480, Quality = VideoSaveQuality.FitSize, TargetMegabytes = 8, GifWidth = 0 },
                dialog.Choices);
        });
    }

    [Fact]
    public void FindWaits_TheButtonAndW_RaiseItOnlyWhenItCanBeUsed()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            form.ShowVideo(_video);
            int raised = 0;
            form.FindWaitsRequested += (_, _) => raised++;
            form.TimelineControl.Focus();

            // Act & Assert: off, then on
            form.ShowCommands(new VideoCommandsModel(true, true, true, true, true, true));
            Assert.False(form.Press(Keys.W));
            form.ShowCommands(new VideoCommandsModel(true, true, true, true, true, true, CanFindWaits: true));
            Assert.True(form.Press(Keys.W));
            Assert.Equal(1, raised);

            // The waits marked on the timeline draw
            form.ShowSegments([new(S(0), S(10))], null);
            form.ShowWaits([(S(2), S(6))]);
            form.ShowWaits([]);
        });
    }

    [Fact]
    public void Timeline_DrawsTheSoundsLoudness_OnTheVideosPartsAndOnASound()
    {
        StaThread.Run(() =>
        {
            // Arrange: 10 s, a sound from 2 s to 6 s
            using var timeline = new VideoTimelineControl { Size = new Size(800, 260) };
            timeline.ShowSegments([new(S(0), S(10))], null);
            timeline.ShowSounds([new VideoSoundModel(@"C:\Music\beach.mp3", S(2), S(6), S(0), S(30))], null);
            using var before = new Bitmap(timeline.Width, timeline.Height);
            timeline.DrawToBitmap(before, timeline.ClientRectangle);

            // Act: both loud all along
            timeline.ShowWaveform(null, new VideoWaveformModel(100, [.. Enumerable.Repeat((byte)255, 1000)]));
            timeline.ShowWaveform(@"C:\Music\beach.mp3", new VideoWaveformModel(100, [.. Enumerable.Repeat((byte)255, 3000)]));
            using var after = new Bitmap(timeline.Width, timeline.Height);
            timeline.DrawToBitmap(after, timeline.ClientRectangle);

            // Assert: blue along the bottom of the pictures, green across the sound
            var onPart = new Point((int)timeline.XOf(S(1)), (int)(timeline.Strip.Bottom - timeline.Strip.Height * 0.2f));
            Color part = after.GetPixel(onPart.X, onPart.Y);
            Assert.NotEqual(before.GetPixel(onPart.X, onPart.Y), part);
            Assert.True(part.B > 150 && part.B > part.R, $"{part}");

            RectangleF box = timeline.SoundBoxOf(0);
            var onSound = new Point((int)timeline.XOf(S(5)), (int)(box.Top + box.Height / 2));
            Color sound = after.GetPixel(onSound.X, onSound.Y);
            Assert.NotEqual(before.GetPixel(onSound.X, onSound.Y), sound);
            Assert.True(sound.G > 150, $"{sound}");
        });
    }

    [Fact]
    public void RecordVoice_TheButtonRAndEsc_ToggleIt_AndTheTimelineShowsWhatIsRecorded()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            form.ShowVideo(_video);
            form.ShowSegments([new(S(0), S(10))], null);
            int raised = 0;
            form.RecordVoiceToggled += (_, _) => raised++;
            form.TimelineControl.Focus();

            // Act & Assert: off without a microphone, then on, then stopped by Esc while recording
            form.ShowCommands(new VideoCommandsModel(true, true, true, true, true, true));
            Assert.False(form.Press(Keys.R));
            form.ShowCommands(new VideoCommandsModel(true, true, true, true, true, true, CanRecord: true));
            Assert.True(form.Press(Keys.R));
            Assert.False(form.Press(Keys.Escape));
            form.ShowCommands(new VideoCommandsModel(true, false, false, false, false, false, CanRecord: true, IsRecording: true));
            Assert.True(form.Press(Keys.Escape));
            Assert.Equal(2, raised);

            // A red bar from where it started to the playhead
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowRecording(S(2));
            form.ShowPlayhead(S(6));
            using var drawn = new Bitmap(timeline.Width, timeline.Height);
            timeline.DrawToBitmap(drawn, timeline.ClientRectangle);
            Rectangle row = timeline.SoundRow;
            Color inside = drawn.GetPixel((int)timeline.XOf(S(5)), row.Top + row.Height / 2);
            Color after = drawn.GetPixel((int)timeline.XOf(S(8)), row.Top + row.Height / 2);
            Assert.True(inside.R > 150 && inside.G < 80, $"{inside}");
            Assert.False(after.R > 150 && after.G < 80, $"{after}");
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
            form.ShowFrame(png.ToArray(), null, 0);
            form.ShowExporting(40);
            form.Press(Keys.Escape);

            // Assert
            Assert.Equal(new Size(64, 36), form.Frame!.Size);
            Assert.True(cancelled);
            form.ShowFrame(null, null, 0);
            Assert.Null(form.Frame);
        });
    }

    [Fact]
    public void PictureOf_PutsAFrameOfAnotherShapeBetweenBlackBars_AndAPartShownSmallInItsBox()
    {
        // Arrange: a red 4:3 frame and a yellow one, in a 16:9 still, the yellow in the bottom right quarter
        using var red = new Bitmap(64, 48);
        using var yellow = new Bitmap(16, 9);

        using (Graphics graphics = Graphics.FromImage(red))
        {
            graphics.Clear(Color.Red);
        }

        using (Graphics graphics = Graphics.FromImage(yellow))
        {
            graphics.Clear(Color.Yellow);
        }

        // Act
        using Bitmap picture = VideoEditorForm.PictureOf(
            Png(red),
            new VideoInsetFrameModel(Png(yellow), 0.5, 0.5, 0.25, 0.25),
            new Size(160, 90));

        // Assert: 120 by 90 of red in the middle, black at the sides
        Assert.Equal(new Size(160, 90), picture.Size);
        Assert.Equal(Color.Black.ToArgb(), picture.GetPixel(5, 45).ToArgb());
        Assert.Equal(Color.Red.ToArgb(), picture.GetPixel(40, 20).ToArgb());
        Assert.Equal(Color.Yellow.ToArgb(), picture.GetPixel(100, 56).ToArgb());
        Assert.Equal(Color.Red.ToArgb(), picture.GetPixel(100, 75).ToArgb());
    }

    [Fact]
    public void Timeline_DraggingThePartSelected_MovesItAlongTheFirstTrack_WithALineWhereItGoes()
    {
        StaThread.Run(() =>
        {
            // Arrange: 0-3, 3-6 and 6-10, the first selected
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(3)), new(S(3), S(6)), new(S(6), S(10))], 0);
            var raised = new List<string>();
            form.SegmentSelected += (_, index) => raised.Add($"Part {index}");
            form.PartMoved += (_, move) => raised.Add(
                $"Move {(move.FromSecondTrack ? 2 : 1)}:{move.Index} to {(move.ToSecondTrack ? 2 : 1)} at {Math.Round(move.At.TotalSeconds)}");
            form.SectionDragged += (_, drag) => raised.Add(drag.IsDone ? "Section done" : "Section");
            int first = timeline.Strip.Top + timeline.Strip.Height / 2;
            void Send(WM message, float x, int y, nint buttons) =>
                User32.SendMessage(timeline.Handle, (uint)message, buttons, (y << 16) | ((int)x & 0xFFFF));

            // Act: the selected part dragged 7 s later
            Send(WM.WM_LBUTTONDOWN, timeline.XOf(S(1.5)), first, 1);
            Send(WM.WM_MOUSEMOVE, timeline.XOf(S(8.5)), first, 1);
            bool showsWhere = timeline.IsMovingPart;
            Send(WM.WM_LBUTTONUP, timeline.XOf(S(8.5)), first, 0);

            // A part not selected: dragged along, it selects a section instead
            Send(WM.WM_LBUTTONDOWN, timeline.XOf(S(4)), first, 1);
            Send(WM.WM_MOUSEMOVE, timeline.XOf(S(5)), first, 1);
            Send(WM.WM_LBUTTONUP, timeline.XOf(S(5)), first, 0);

            // Assert
            Assert.True(showsWhere);
            Assert.Equal(["Part 0", "Move 1:0 to 1 at 7", "Part 1", "Section", "Section done"], raised);
        });
    }

    [Fact]
    public void Timeline_SecondTracksMenu_ShowsAPartSmallInACorner_AndChoosesWhatIsHeard()
    {
        StaThread.Run(() =>
        {
            // Arrange: a part of the second track, small at the top left
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(10))], null);
            form.ShowOverlays(
            [
                new VideoOverlayModel(new VideoSegmentModel(S(0), S(2)) { File = @"C:\Videos\b.mp4" }, S(5))
                {
                    Inset = new VideoInsetModel(VideoCorner.TopLeft, VideoInsetModel.Small),
                },
            ], null);
            var looks = new List<VideoOverlayLookModel>();
            form.OverlayLookChanged += (_, look) => looks.Add(look);
            var point = new Point((int)timeline.XOf(S(6)), timeline.SecondTrack.Top + timeline.SecondTrack.Height / 2);
            ToolStripMenuItem Item(string menu, string text) =>
                timeline.MenuAt(point)!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == menu)
                    .DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == text);

            // Assert: its corner, size and sound ticked
            Assert.True(Item("&Picture", "Small at the &top left").Checked);
            Assert.True(Item("&Picture", "&Small (a quarter of the width)").Checked);
            Assert.False(Item("&Picture", "&Whole picture").Checked);
            Assert.True(Item("&Sound", "&Its own sound only").Checked);

            // Act: another corner, a larger size, both sounds, the whole picture
            Item("&Picture", "Small at the bottom ri&ght").PerformClick();
            Item("&Picture", "&Large (half)").PerformClick();
            Item("&Sound", "Its sound &and the first track's").PerformClick();
            Item("&Picture", "&Whole picture").PerformClick();

            // Assert
            Assert.Equal(
            [
                new VideoOverlayLookModel(0, VideoOverlaySound.Own, new VideoInsetModel(VideoCorner.BottomRight, VideoInsetModel.Small)),
                new VideoOverlayLookModel(0, VideoOverlaySound.Own, new VideoInsetModel(VideoCorner.TopLeft, VideoInsetModel.Large)),
                new VideoOverlayLookModel(0, VideoOverlaySound.Both, new VideoInsetModel(VideoCorner.TopLeft, VideoInsetModel.Small)),
                new VideoOverlayLookModel(0, VideoOverlaySound.Own, null),
            ], looks);
        });
    }

    [Fact]
    public void PictureOf_InAFade_IsAsDarkAsAsked()
    {
        using var red = new Bitmap(16, 9);

        using (Graphics graphics = Graphics.FromImage(red))
        {
            graphics.Clear(Color.Red);
        }

        using Bitmap half = VideoEditorForm.PictureOf(Png(red), null, new Size(16, 9), 0.5);
        using Bitmap black = VideoEditorForm.PictureOf(Png(red), null, new Size(16, 9), 1);

        Assert.InRange(half.GetPixel(8, 4).R, 120, 135);
        Assert.Equal(Color.Black.ToArgb(), black.GetPixel(8, 4).ToArgb());
    }

    [Fact]
    public void Timeline_FadeMenus_TickHowAPartFades_OfferWhatFits_AndNothingForABlankOrASmallPart()
    {
        StaThread.Run(() =>
        {
            // Arrange: a 1.5 s part fading in for half a second, a blank, and a small part of the second track
            using var form = new VideoEditorForm { Size = new Size(1000, 600) };
            form.Show();
            VideoTimelineControl timeline = form.TimelineControl;
            form.ShowSegments([new(S(0), S(1.5)) { FadeIn = S(0.5) }, VideoSegmentModel.Blank(S(8.5))], null);
            form.ShowOverlays(
                [new VideoOverlayModel(new VideoSegmentModel(S(0), S(2)), S(5)) { Inset = VideoInsetModel.Default }], null);
            var fades = new List<VideoFadeRequestModel>();
            form.FadeRequested += (_, fade) => fades.Add(fade);
            int strip = timeline.Strip.Top + timeline.Strip.Height / 2;
            ToolStripMenuItem Menu(Point point, string menu) =>
                timeline.MenuAt(point)!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == menu);
            ToolStripMenuItem Item(string menu, string text) =>
                Menu(new Point((int)timeline.XOf(S(1)), strip), menu).DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == text);

            // Assert: half a second in ticked; out, only what's left of its 1.5 s
            Assert.True(Item("Fade &in", "0.5 s").Checked);
            Assert.True(Item("Fade &out", "&None").Checked);
            Assert.True(Item("Fade &out", "1 s").Enabled);
            Assert.False(Item("Fade &out", "2 s").Enabled);
            Assert.False(Menu(new Point((int)timeline.XOf(S(3)), strip), "Fade &in").Enabled);
            var small = new Point((int)timeline.XOf(S(6)), timeline.SecondTrack.Top + timeline.SecondTrack.Height / 2);
            Assert.False(Menu(small, "Fade &out").Enabled);

            // Act
            Item("Fade &out", "1 s").PerformClick();
            Item("Fade &in", "&None").PerformClick();

            // Assert
            Assert.Equal([new VideoFadeRequestModel(false, 0, false, S(1)), new VideoFadeRequestModel(false, 0, true, TimeSpan.Zero)], fades);
        });
    }

    private static byte[] Png(Bitmap bitmap)
    {
        using var png = new MemoryStream();
        bitmap.Save(png, ImageFormat.Png);

        return png.ToArray();
    }
}
