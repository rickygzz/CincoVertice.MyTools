using System.ComponentModel;
using System.Drawing;
using CincoVertice.MyTools.Ui.Snipping.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Interfaces;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Presenters;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using CincoVertice.MyTools.Ui.VideoEditor.Views;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoEditorPresenterTests
{
    private const string VideoPath = @"C:\Videos\trip.mp4";

    private static readonly AnnotationModel _box = new RectangleAnnotationModel(new Rectangle(10, 10, 100, 50), Color.Red, 4);

    private readonly FakeView _view = new();
    private readonly FakeSource _source = new();
    private readonly VideoEditorPresenter _presenter;

    public VideoEditorPresenterTests()
    {
        _presenter = new VideoEditorPresenter(_view, _source);
        _presenter.Start();
    }

    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    private static VideoSegmentModel Part(double start, double end) => new(S(start), S(end));

    private Task OpenTenSeconds() => _presenter.OpenAsync(VideoPath);

    [Fact]
    public void AtFirst_NothingIsOpen_AndOnlyOpenWorks()
    {
        Assert.Null(_view.Video);
        Assert.Equal(VideoEditorPresenter.Title, _view.Title);
        Assert.Equal(new VideoCommandsModel(false, false, false, false, false, false), _view.Commands);
        Assert.Contains("Open a video", _view.Status);
    }

    [Fact]
    public async Task Open_ShowsTheWholeVideoAsOnePart_ItsFirstFrame_AndItsPictures()
    {
        // Act
        await OpenTenSeconds();

        // Assert
        Assert.Equal(VideoPath, _view.Video!.Path);
        Assert.Equal([Part(0, 10)], _view.Segments);
        Assert.Equal("trip.mp4 - Video editor", _view.Title);
        Assert.Equal(S(0), _source.Frames[^1]);
        Assert.NotNull(_view.Frame);
        Assert.Equal(10, _view.Thumbnails.Count);
        Assert.Equal(S(0.5), _view.Thumbnails[0].Time);
        Assert.True(_view.Commands!.CanPlay && _view.Commands.CanExport);
        Assert.False(_view.Commands.CanDelete);
        Assert.Equal("0:00.0 / 0:10.0", _view.Status);
    }

    [Fact]
    public async Task Open_AFileWindowsCantPlay_SaysWhy_AndKeepsWhatWasOpen()
    {
        // Arrange
        await OpenTenSeconds();
        _source.OpenProblem = "its format isn't one Windows plays.";

        // Act
        await _presenter.OpenAsync(@"C:\Videos\clip.webm");

        // Assert
        Assert.Equal("clip.webm can't be opened: its format isn't one Windows plays.", _view.Problems.Single());
        Assert.Equal(VideoPath, _view.Video!.Path);
    }

    [Fact]
    public void ThumbnailTimes_AreAboutOneASecond_InTheMiddleOfEach_WithinBounds()
    {
        Assert.Equal(8, VideoEditorPresenter.ThumbnailTimes(S(2)).Count);
        Assert.Equal(60, VideoEditorPresenter.ThumbnailTimes(S(59.5)).Count);
        Assert.Equal(VideoEditorPresenter.MaxThumbnails, VideoEditorPresenter.ThumbnailTimes(S(3600)).Count);
        Assert.Equal(S(59.5), VideoEditorPresenter.ThumbnailTimes(S(60))[^1]);
    }

    [Fact]
    public async Task Split_AtThePlayhead_ThenDelete_LeavesThatPartOut_AsTwoStepsToUndo()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(3));
        _view.RaiseSplitRequested();
        _view.MovePlayhead(S(7));
        _view.RaiseSplitRequested();

        // Act: the middle part, selected
        _view.SelectSegment(1);
        _view.RaiseDeleteRequested();

        // Assert
        Assert.Equal([Part(0, 3), Part(7, 10)], _view.Segments);
        Assert.Equal(S(3), _view.Playhead);
        Assert.Equal("trip.mp4 * - Video editor", _view.Title);
        Assert.Contains("2 parts kept of 0:10.0", _view.Status);

        _view.RaiseUndoRequested();
        Assert.Equal([Part(0, 3), Part(3, 7), Part(7, 10)], _view.Segments);
        _view.RaiseUndoRequested();
        _view.RaiseUndoRequested();
        Assert.Equal([Part(0, 10)], _view.Segments);
        Assert.Equal("trip.mp4 - Video editor", _view.Title);

        _view.RaiseRedoRequested();
        Assert.Equal([Part(0, 3), Part(3, 10)], _view.Segments);
    }

    [Fact]
    public async Task Delete_WithNothingSelected_DeletesThePartAtThePlayhead()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();
        _view.MovePlayhead(S(1));

        // Act
        _view.RaiseDeleteRequested();

        // Assert
        Assert.Equal([Part(4, 10)], _view.Segments);
        Assert.False(_view.Commands!.CanDelete);
    }

    [Fact]
    public async Task Trim_DraggingAnEdge_ShowsItsFrameAsItGoes_AndIsOneStepToUndo()
    {
        // Arrange
        await OpenTenSeconds();

        // Act: the start dragged to 1 s, then 2 s, then let go
        _view.Trim(new VideoTrimModel(0, true, S(1), false));
        _view.Trim(new VideoTrimModel(0, true, S(2), false));
        _view.Trim(new VideoTrimModel(0, true, S(2), true));

        // Assert: the playhead on the edge, whose frame is shown
        Assert.Equal([Part(2, 10)], _view.Segments);
        Assert.Equal(S(0), _view.Playhead);
        Assert.Equal(S(2), _source.Frames[^1]);
        Assert.Equal(0, _view.Selected);

        _view.RaiseUndoRequested();
        Assert.Equal([Part(0, 10)], _view.Segments);
        Assert.False(_view.Commands!.CanUndo);
    }

    [Fact]
    public async Task Trim_FromASplit_ShowsHowMuchOfTheFileItLeavesOut_AsItGoes()
    {
        // Arrange: split at 4 s
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();
        Assert.Empty(_view.Gaps);

        // Act: the second part's start dragged from 4 s to 6.5 s, not let go yet
        _view.Trim(new VideoTrimModel(1, true, S(6.5), false));

        // Assert: 2.5 s of the file left out where the parts meet, at 4 s of the result
        Assert.Equal([new VideoGapModel(S(4), S(2.5))], _view.Gaps);
        Assert.Contains("This part plays 3.50 s, from 0:06.50 to 0:10.00 of the file, 2.50 s left out before it", _view.Status);

        // And the first part's end trimmed back to 3 s: 3.5 s there now
        _view.Trim(new VideoTrimModel(1, true, S(6.5), true));
        _view.Trim(new VideoTrimModel(0, false, S(3), true));
        Assert.Equal([new VideoGapModel(S(3), S(3.5))], _view.Gaps);
        Assert.Contains("This part plays 3.00 s, from 0:00.00 to 0:03.00 of the file, 3.50 s left out after it", _view.Status);
    }

    [Fact]
    public async Task Trim_TheEnd_ShowsThePartsLastFrame()
    {
        // Arrange
        await OpenTenSeconds();

        // Act
        _view.Trim(new VideoTrimModel(0, false, S(6), true));

        // Assert: the playhead at the end, the frame just before it
        Assert.Equal(S(6), _view.Playhead);
        Assert.True(_source.Frames[^1] < S(6) && _source.Frames[^1] > S(5.9));
    }

    [Fact]
    public async Task Markers_StartAtTheEnds_AndMovingOneShowsItsFrame_ShadesWithoutCutting()
    {
        // Arrange
        await OpenTenSeconds();
        Assert.Equal(new VideoMarkersModel(S(0), S(10)), _view.Markers);

        // Act: the start marker dragged in to 2 s
        _view.MoveMarker(isStart: true, S(1), isDone: false);
        _view.MoveMarker(isStart: true, S(2));

        // Assert: shaded, nothing cut, the playhead on the marker
        Assert.Equal(new VideoMarkersModel(S(2), S(10)), _view.Markers);
        Assert.Equal([Part(0, 10)], _view.Segments);
        Assert.Equal(S(2), _view.Playhead);
        Assert.Equal(S(2), _source.Frames[^1]);
        Assert.False(_view.Commands!.CanUndo);
        Assert.Contains("Markers keep 0:02.0 to 0:10.0, 8.00 s", _view.Status);
    }

    [Fact]
    public async Task Markers_NeverCrossEachOther()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MoveMarker(isStart: false, S(4));

        // Act
        _view.MoveMarker(isStart: true, S(9));

        // Assert
        Assert.Equal(new VideoMarkersModel(S(4) - VideoCuts.MinLength, S(4)), _view.Markers);
    }

    [Fact]
    public async Task CutShaded_KeepsOnlyBetweenTheMarkers_AsOneStepToUndo_AndPutsThemBackAtTheEnds()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MoveMarker(isStart: true, S(2));
        _view.MoveMarker(isStart: false, S(7));

        // Act
        _view.RaiseCutShadedRequested();

        // Assert: the playhead stays on its frame, now 2 s sooner
        Assert.Equal([Part(2, 7)], _view.Segments);
        Assert.Equal(new VideoMarkersModel(S(0), S(5)), _view.Markers);
        Assert.Equal(S(5), _view.Playhead);

        _view.RaiseUndoRequested();
        Assert.Equal([Part(0, 10)], _view.Segments);
        Assert.Equal(new VideoMarkersModel(S(0), S(10)), _view.Markers);
    }

    [Fact]
    public async Task SplitAtMarker_ThenDeletingTheShadedPart_LeavesTheOtherMarkerWhereItWas()
    {
        // Arrange: both markers in
        await OpenTenSeconds();
        _view.MoveMarker(isStart: true, S(2));
        _view.MoveMarker(isStart: false, S(8));

        // Act: split at the start marker, then the part before it right-clicked and deleted
        _view.SplitAtMarker(isStart: true);
        Assert.Equal([Part(0, 2), Part(2, 10)], _view.Segments);
        _view.SelectSegment(0);
        _view.RaiseDeleteRequested();

        // Assert: the end marker is still on the same frame (8 s of the file), now 2 s sooner
        Assert.Equal([Part(2, 10)], _view.Segments);
        Assert.Equal(new VideoMarkersModel(S(0), S(6)), _view.Markers);
    }

    [Fact]
    public async Task DraggingASection_PutsTheMarkersAtItsEnds_EitherWay_AndShowsTheFrameUnderThePointer()
    {
        // Arrange
        await OpenTenSeconds();

        // Act: from 7 s back to 3 s
        _view.DragSection(S(7), S(5), isDone: false);
        _view.DragSection(S(7), S(3));

        // Assert
        Assert.Equal(new VideoMarkersModel(S(3), S(7)), _view.Markers);
        Assert.Equal(S(3), _view.Playhead);
        Assert.Equal([Part(0, 10)], _view.Segments);
    }

    [Fact]
    public async Task DraggingASection_IsNeverShorterThanAPart()
    {
        // Arrange
        await OpenTenSeconds();

        // Act: none at the very end
        _view.DragSection(S(10), S(10));

        // Assert
        Assert.Equal(new VideoMarkersModel(S(10) - VideoCuts.MinLength, S(10)), _view.Markers);
    }

    [Fact]
    public async Task SplitSection_MakesTheSelectionAPartOfItsOwn_Selected_AsOneStepToUndo()
    {
        // Arrange
        await OpenTenSeconds();
        _view.DragSection(S(3), S(7));

        // Act
        _view.RaiseSplitSectionRequested();

        // Assert: Delete then takes the section out
        Assert.Equal([Part(0, 3), Part(3, 7), Part(7, 10)], _view.Segments);
        Assert.Equal(1, _view.Selected);

        _view.RaiseDeleteRequested();
        Assert.Equal([Part(0, 3), Part(7, 10)], _view.Segments);
        Assert.Equal(new VideoMarkersModel(S(0), S(6)), _view.Markers);

        _view.RaiseUndoRequested();
        _view.RaiseUndoRequested();
        Assert.Equal([Part(0, 10)], _view.Segments);
    }

    [Fact]
    public async Task SplitSection_AtAnEndOfTheVideo_SplitsOnlyAtTheOther()
    {
        // Arrange
        await OpenTenSeconds();
        _view.DragSection(S(6), S(10));

        // Act
        _view.RaiseSplitSectionRequested();

        // Assert
        Assert.Equal([Part(0, 6), Part(6, 10)], _view.Segments);
        Assert.Equal(1, _view.Selected);
    }

    [Fact]
    public async Task TimeEntered_MovesTheMarkerOrThePlayhead_AsIfDragged()
    {
        // Arrange
        await OpenTenSeconds();

        // Act
        _view.EnterTime(VideoTimeField.Start, S(2.5));
        _view.EnterTime(VideoTimeField.End, S(8));
        _view.EnterTime(VideoTimeField.Playhead, S(4));

        // Assert
        Assert.Equal(new VideoMarkersModel(S(2.5), S(8)), _view.Markers);
        Assert.Equal(S(4), _view.Playhead);
        Assert.Equal(S(4), _source.Frames[^1]);
    }

    [Fact]
    public async Task SelectedTimes_AreTheDrawingsOrSounds_OnlyWhileOneIsSelected()
    {
        // Arrange: a drawing from 4 s to 7 s, selected
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseAddDrawingRequested();
        Assert.Equal(new VideoItemTimesModel("Drawing", S(4), S(7)), _view.SelectedTimes);

        // Act and assert: a sound, then nothing
        _view.MovePlayhead(S(1));
        _view.RaiseAddSoundRequested();
        Assert.Equal("Sound", _view.SelectedTimes!.Kind);
        _view.SelectSound(null);
        Assert.Null(_view.SelectedTimes);
        _view.SelectDrawing(0);
        Assert.Equal(new VideoItemTimesModel("Drawing", S(4), S(7)), _view.SelectedTimes);
    }

    [Fact]
    public async Task ItemTimes_Entered_MoveTheSelectedDrawingsEnds_InsideTheVideo_EachOneStepToUndo()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseAddDrawingRequested();

        // Act
        _view.EnterTime(VideoTimeField.ItemStart, S(2.5));
        _view.EnterTime(VideoTimeField.ItemEnd, S(99));

        // Assert
        VideoDrawingModel drawing = _view.Drawings.Single();
        Assert.Equal((S(2.5), S(10)), (drawing.Start, drawing.End));
        Assert.Equal(new VideoItemTimesModel("Drawing", S(2.5), S(10)), _view.SelectedTimes);
        Assert.Equal(0, _view.SelectedDrawing);

        _view.RaiseUndoRequested();
        Assert.Equal((S(2.5), S(7)), (_view.Drawings.Single().Start, _view.Drawings.Single().End));
    }

    [Fact]
    public async Task ItemTimes_TheSoundsStart_MovesWhereInItsFileItStarts_AsDraggingDoes()
    {
        // Arrange: a 30 s sound from 4 s, so its file plays from 0
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseAddSoundRequested();

        // Act
        _view.EnterTime(VideoTimeField.ItemStart, S(6));

        // Assert: what plays at its end stays
        VideoSoundModel sound = _view.Sounds.Single();
        Assert.Equal((S(6), S(10), S(2)), (sound.Start, sound.End, sound.FileStart));
    }

    [Fact]
    public async Task ItemTimes_WithNothingSelected_ChangeNothing()
    {
        // Arrange
        await OpenTenSeconds();

        // Act
        _view.EnterTime(VideoTimeField.ItemStart, S(2));

        // Assert
        Assert.False(_view.Commands!.CanUndo);
    }

    [Fact]
    public async Task TimeEntered_PastTheOtherMarkerOrTheEnd_IsBroughtBack()
    {
        // Arrange
        await OpenTenSeconds();
        _view.EnterTime(VideoTimeField.End, S(5));

        // Act
        _view.EnterTime(VideoTimeField.Start, S(9));
        _view.EnterTime(VideoTimeField.Playhead, S(99));

        // Assert
        Assert.Equal(new VideoMarkersModel(S(5) - VideoCuts.MinLength, S(5)), _view.Markers);
        Assert.Equal(S(10), _view.Playhead);
    }

    [Fact]
    public async Task MarkersReset_PutsThemBackAtTheEnds()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MoveMarker(isStart: false, S(5));

        // Act
        _view.RaiseMarkersReset();

        // Assert
        Assert.Equal(new VideoMarkersModel(S(0), S(10)), _view.Markers);
        Assert.DoesNotContain("Markers keep", _view.Status);
    }

    [Fact]
    public async Task Save_WithShadedParts_AsksWhetherToCutThemFirst()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MoveMarker(isStart: true, S(3));
        _view.ExportPath = null;

        // Act: yes, then the save dialog is cancelled
        _view.RaiseExportRequested();

        // Assert: cut all the same, which Undo takes back
        Assert.Equal("Cut the shaded parts before saving? No saves them too.", _view.Questions.Single());
        Assert.Equal([Part(3, 10)], _view.Segments);
    }

    [Fact]
    public async Task Save_WithShadedParts_SavesThemToo_WhenTheUserSaysNo()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MoveMarker(isStart: true, S(3));
        _view.ExportPath = null;
        _view.ConfirmAnswer = false;

        // Act
        _view.RaiseExportRequested();

        // Assert
        Assert.Single(_view.Questions);
        Assert.Equal([Part(0, 10)], _view.Segments);
    }

    [Fact]
    public async Task Play_PlaysTheEditFromThePlayhead_FollowsThePlayer_AndStopsAtTheEnd()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(8));
        int stills = _source.Frames.Count;

        // Act
        _view.RaisePlayToggled();
        FakePlayback playback = _source.Playbacks.Single();
        playback.Position = S(9.5);
        playback.Frame = new VideoFrameModel(2, 2, new byte[16]);
        _view.RaisePlaybackTicked();

        // Assert: its frames shown, no still asked for meanwhile
        Assert.True(_view.IsPlaying);
        Assert.Equal(S(8), playback.From);
        Assert.Equal([new VideoSegmentModel(S(0), S(10))], playback.Edit.Segments);
        Assert.Equal(S(9.5), _view.Playhead);
        Assert.Single(_view.PlaybackFrames);
        Assert.Equal(stills, _source.Frames.Count);

        playback.IsEnded = true;
        _view.RaisePlaybackTicked();
        Assert.False(_view.IsPlaying);
        Assert.True(playback.IsDisposed);
        Assert.Equal(S(10), _view.Playhead);
        Assert.Equal(S(10) - TimeSpan.FromMilliseconds(1), _source.Frames[^1]);

        // From the start again once at the end
        _view.RaisePlayToggled();
        Assert.Equal(S(0), _source.Playbacks[^1].From);
    }

    [Fact]
    public async Task Play_WithTheMarkersMovedIn_PlaysFromTheStartMarker_AndStopsAtTheEndOne()
    {
        // Arrange: 2 s to 6 s kept, the playhead last on the end marker
        await OpenTenSeconds();
        _view.MoveMarker(isStart: true, S(2));
        _view.MoveMarker(isStart: false, S(6));

        // Act
        _view.RaisePlayToggled();
        FakePlayback playback = _source.Playbacks.Single();
        playback.Position = S(6.03);
        _view.RaisePlaybackTicked();

        // Assert: from the start marker, stopped on the end one
        Assert.Equal(S(2), playback.From);
        Assert.False(_view.IsPlaying);
        Assert.True(playback.IsDisposed);
        Assert.Equal(S(6), _view.Playhead);

        // From inside, it starts where the playhead is
        _view.MovePlayhead(S(4));
        _view.RaisePlayToggled();
        Assert.Equal(S(4), _source.Playbacks[^1].From);
    }

    [Fact]
    public async Task Play_PuttingThePlayheadOutsideTheMarkers_StopsThere()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MoveMarker(isStart: false, S(6));
        _view.MovePlayhead(S(1));
        _view.RaisePlayToggled();

        // Act
        _view.MovePlayhead(S(8));

        // Assert
        Assert.False(_view.IsPlaying);
        Assert.Equal(S(8), _view.Playhead);
        Assert.Equal(S(8), _source.Frames[^1]);
    }

    [Fact]
    public async Task Play_Paused_StopsThePlayer_AndShowsTheStillAtThePlayhead()
    {
        // Arrange
        await OpenTenSeconds();
        _view.RaisePlayToggled();
        _source.Playbacks[0].Position = S(3);
        _view.RaisePlaybackTicked();

        // Act
        _view.RaisePlayToggled();

        // Assert
        Assert.False(_view.IsPlaying);
        Assert.True(_source.Playbacks[0].IsDisposed);
        Assert.Equal(S(3), _source.Frames[^1]);
    }

    [Fact]
    public async Task Play_MovingThePlayhead_Seeks_AndAnEdit_PlaysWhatIsMadeNow()
    {
        // Arrange
        await OpenTenSeconds();
        _view.RaisePlayToggled();

        // Act
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();

        // Assert: the first player went to 4 s, then another plays the two parts from there
        Assert.Equal([S(4)], _source.Playbacks[0].Seeks);
        Assert.True(_source.Playbacks[0].IsDisposed);
        Assert.Equal(2, _source.Playbacks[1].Edit.Segments.Count);
        Assert.Equal(S(4), _source.Playbacks[1].From);
        Assert.True(_view.IsPlaying);
    }

    [Fact]
    public async Task Play_WhatWindowsCantPlay_SaysWhy()
    {
        // Arrange
        await OpenTenSeconds();
        _source.PlayProblem = "no player.";

        // Act
        _view.RaisePlayToggled();
        _source.PlayProblem = null;
        _view.RaisePlayToggled();
        _source.Playbacks[0].Problem = "Windows couldn't decode it.";
        _source.Playbacks[0].IsEnded = true;
        _view.RaisePlaybackTicked();

        // Assert
        Assert.Equal(["trip.mp4 can't be played: no player.", "trip.mp4 can't be played: Windows couldn't decode it."], _view.Problems);
        Assert.False(_view.IsPlaying);
        Assert.Equal(S(0), _view.Playhead);
    }

    [Theory]
    [InlineData(VideoStep.NextFrame, 5.04)]
    [InlineData(VideoStep.PreviousFrame, 4.96)]
    [InlineData(VideoStep.SecondForward, 6)]
    [InlineData(VideoStep.SecondBack, 4)]
    [InlineData(VideoStep.Start, 0)]
    [InlineData(VideoStep.End, 10)]
    public async Task Steps_MoveThePlayheadByAFrameASecondOrToAnEnd(VideoStep step, double expected)
    {
        // Arrange: 25 frames a second
        await OpenTenSeconds();
        _view.MovePlayhead(S(5));

        // Act
        _view.Step(step);

        // Assert
        Assert.Equal(S(expected), _view.Playhead);
    }

    [Fact]
    public async Task Export_SavesTheParts_SaysSo_AndTheyreNoLongerChanges()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();
        _view.RaiseDeleteRequested();
        _view.ExportPath = @"C:\Videos\trip short.mp4";

        // Act
        _view.RaiseExportRequested();

        // Assert
        Assert.Equal(("trip (edited).mp4", @"C:\Videos"), _view.ExportAsked);
        Assert.Equal([Part(0, 4)], _source.Exported!.Value.Edit.Segments);
        Assert.Equal(@"C:\Videos\trip short.mp4", _source.Exported.Value.Path);
        Assert.Equal([0, 0, 50, 100], _view.Progress.OfType<double>());
        Assert.Null(_view.Progress[^1]);
        Assert.Equal("Saved trip short.mp4", _view.Notice);
        Assert.Equal("trip.mp4 - Video editor", _view.Title);
    }

    [Fact]
    public async Task Export_OverTheVideoOpen_IsRefused()
    {
        // Arrange
        await OpenTenSeconds();
        _view.ExportPath = VideoPath;

        // Act
        _view.RaiseExportRequested();

        // Assert
        Assert.Null(_source.Exported);
        Assert.Contains("Choose another name", _view.Problems.Single());
    }

    [Fact]
    public async Task Export_Cancelled_KeepsTheChanges_AndCommandsComeBack()
    {
        // Arrange: a save that waits until cancelled
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();
        _view.ExportPath = @"C:\Videos\out.gif";
        _view.SaveAnswer = choices => choices with { IsGif = true };
        _source.WaitForCancel = true;

        // Act
        _view.RaiseExportRequested();
        Assert.False(_view.Commands!.CanExport);
        Assert.False(_view.Commands.CanSplit);
        _view.RaiseExportCancelled();

        // Assert
        Assert.Equal("Not saved: cancelled", _view.Notice);
        Assert.True(_view.Commands!.CanExport);
        Assert.Equal("trip.mp4 * - Video editor", _view.Title);
    }

    [Fact]
    public async Task Close_WithChangesNotSaved_AsksFirst()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();
        _view.ConfirmAnswer = false;

        // Act
        bool cancelled = _view.Close();

        // Assert
        Assert.True(cancelled);
        Assert.Equal("Close without saving the changes to trip.mp4?", _view.Questions.Single());
    }

    [Fact]
    public async Task Close_WithNothingChanged_DoesntAsk()
    {
        await OpenTenSeconds();

        Assert.False(_view.Close());
        Assert.Empty(_view.Questions);
    }

    [Fact]
    public async Task Open_AnotherOverChanges_AsksFirst_AndANoKeepsThem()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();
        _view.ConfirmAnswer = false;

        // Act
        await _presenter.OpenAsync(@"C:\Videos\other.mp4");

        // Assert
        Assert.Equal(VideoPath, _view.Video!.Path);
        Assert.Equal(2, _view.Segments.Count);
    }

    [Fact]
    public async Task Folders_AreKept_SoAnotherWindowStartsInTheFolderOfTheVideoOpenedLast()
    {
        // Arrange: a video and a sound opened in one window
        var store = new MemorySettingsStore();
        var first = new VideoEditorPresenter(_view, _source, store);
        first.Start();
        await first.OpenAsync(@"C:\Clips\b.mp4");
        _view.RaiseAddSoundRequested();
        await Task.Yield();

        // Act: another window, as after a restart
        var otherView = new FakeView { OpenPath = null, SoundPath = null };
        var other = new VideoEditorPresenter(otherView, new FakeSource(), store);
        other.Start();
        otherView.RaiseOpenRequested();

        // Assert
        Assert.Equal(new VideoEditorSettingsModel(@"C:\Clips", @"C:\Music"), store.Saved);
        Assert.Equal(@"C:\Clips", otherView.OpenAsked);
    }

    [Fact]
    public async Task Folders_SavingOneKeepsTheOtherAsSavedByAnotherWindow()
    {
        // Arrange: a sound folder saved by another window
        var store = new MemorySettingsStore { Saved = new VideoEditorSettingsModel(@"C:\Old", @"C:\Sounds") };
        var presenter = new VideoEditorPresenter(_view, _source, store);
        presenter.Start();

        // Act
        await presenter.OpenAsync(@"C:\Clips\b.mp4");

        // Assert
        Assert.Equal(new VideoEditorSettingsModel(@"C:\Clips", @"C:\Sounds"), store.Saved);
    }

    [Fact]
    public async Task Export_AsksHowToSave_AndSavesWithWhatIsChosen()
    {
        // Arrange
        await OpenTenSeconds();
        _view.ExportPath = @"C:\Videos\small.mp4";
        _view.SaveAnswer = choices => choices with { Height = 240, Quality = VideoSaveQuality.Small };

        // Act
        _view.RaiseExportRequested();

        // Assert: the video's 640 by 360 made 240 high
        Assert.False(_view.SaveAsked!.Choices.IsGif);
        Assert.Equal([0, 240], _view.SaveAsked.Sizes.Select(size => size.Value));
        Assert.Equal(426, _source.ExportOptions!.Width);
        Assert.Equal(240, _source.ExportOptions.Height);
        Assert.Equal(96_000, _source.ExportOptions.AudioBitrate);
        Assert.Equal("Saved small.mp4", _view.Notice);
    }

    [Fact]
    public async Task Export_AsksHowBeforeWhere_OfferingTheNameOfTheFormatChosen()
    {
        // Arrange: a GIF chosen, then a name typed without its extension
        await OpenTenSeconds();
        _view.SaveAnswer = choices => choices with { IsGif = true };
        _view.ExportPath = @"C:\Videos\short";

        // Act
        _view.RaiseExportRequested();

        // Assert
        Assert.Equal(["how", "where"], _view.Asked);
        Assert.Equal(("trip (edited).gif", @"C:\Videos"), _view.ExportAsked);
        Assert.Equal(@"C:\Videos\short.gif", _source.Exported!.Value.Path);
    }

    [Fact]
    public async Task Export_HowCancelled_NeverAsksWhere()
    {
        // Arrange
        await OpenTenSeconds();
        _view.ExportPath = @"C:\Videos\out.mp4";
        _view.SaveAnswer = _ => null;

        // Act
        _view.RaiseExportRequested();

        // Assert
        Assert.Equal(["how"], _view.Asked);
        Assert.Null(_source.Exported);
    }

    [Fact]
    public async Task Export_SaysTheMostItCanTakeAtOnce_ThenAboutWhatASampleMeasured_MeasuringEachChoiceOnce()
    {
        // Arrange: 10 s of 640 by 360, Windows' 3 Mbps for its height, its sound at 128 kbps; a sample at 100 KB a second
        await OpenTenSeconds();
        _view.ExportPath = @"C:\Videos\out.mp4";

        // Act
        _view.RaiseExportRequested();

        // Assert
        Assert.Equal(
            ["At most 3.7 MB. Measuring a sample...", "About 1.1 MB (at most 3.7 MB).", "About 1.1 MB (at most 3.7 MB)."],
            _view.SaveLines);
        Assert.Single(_source.Sampled);
    }

    [Fact]
    public async Task Export_AGif_IsMeasuredAsAGif_WithItsWidthAndRate()
    {
        // Arrange
        await OpenTenSeconds();
        _view.ExportPath = @"C:\Videos\out.gif";
        _view.SaveAnswer = choices => choices with { IsGif = true, GifWidth = 480, GifFramesPerSecond = 8 };

        // Act
        _view.RaiseExportRequested();

        // Assert
        Assert.Equal((new VideoSaveOptionsModel(480, 270, 8, 0, 0), true), _source.Sampled.Single());
        Assert.Equal("About 977 KB.", _view.SaveLines[1]);
        Assert.Equal(new VideoSaveOptionsModel(480, 270, 8, 0, 0), _source.ExportOptions);
    }

    [Fact]
    public async Task Export_ASampleThatFails_StillSaysTheMost()
    {
        // Arrange
        await OpenTenSeconds();
        _view.ExportPath = @"C:\Videos\out.mp4";
        _source.SampleProblem = "no encoder.";

        // Act
        _view.RaiseExportRequested();

        // Assert: and it's saved all the same
        Assert.Equal("At most 3.7 MB; a sample couldn't be measured: no encoder.", _view.SaveLines[1]);
        Assert.NotNull(_source.Exported);
    }

    [Fact]
    public async Task Export_FittedInASizeTooSmall_SaysTheLeast_AndIsNotSaved()
    {
        // Arrange: 100 KB for 10 s
        await OpenTenSeconds();
        _view.ExportPath = @"C:\Videos\out.mp4";
        _view.SaveAnswer = choices => choices with { Quality = VideoSaveQuality.FitSize, TargetMegabytes = 0.1 };

        // Act
        _view.RaiseExportRequested();

        // Assert
        Assert.Equal("Too small for 10.00 s: it needs at least 0.3 MB.", _view.SaveLines[0]);
        Assert.Empty(_source.Sampled);
        Assert.Equal("Not saved: it needs at least 0.3 MB for 10.00 s.", _view.Problems.Single());
        Assert.Null(_source.Exported);
    }

    [Fact]
    public async Task Export_TheChoicesAreKept_SoTheNextSaveInAnyWindowStartsFromThem()
    {
        // Arrange: a save in one window, with folders already kept
        var store = new MemorySettingsStore { Saved = new VideoEditorSettingsModel(@"C:\Clips", @"C:\Music") };
        var first = new VideoEditorPresenter(_view, _source, store);
        first.Start();
        await first.OpenAsync(VideoPath);
        _view.ExportPath = @"C:\Videos\out.mp4";
        _view.SaveAnswer = choices => choices with { FramesPerSecond = 15, Quality = VideoSaveQuality.Medium };
        _view.RaiseExportRequested();

        // Act: a save in another window
        var otherView = new FakeView { ExportPath = @"C:\Videos\again.mp4" };
        var other = new VideoEditorPresenter(otherView, new FakeSource(), store);
        other.Start();
        await other.OpenAsync(VideoPath);
        otherView.RaiseExportRequested();

        // Assert: the folders stay too
        Assert.Equal(15, otherView.SaveAsked!.Choices.FramesPerSecond);
        Assert.Equal(VideoSaveQuality.Medium, otherView.SaveAsked.Choices.Quality);
        Assert.Equal(@"C:\Music", store.Saved!.SoundFolder);
    }

    private sealed class MemorySettingsStore : IVideoEditorSettingsStore
    {
        public VideoEditorSettingsModel? Saved { get; set; }

        public VideoEditorSettingsModel? Load() => Saved;

        public void Save(VideoEditorSettingsModel settings) => Saved = settings;
    }

    [Fact]
    public async Task OpenRequested_StartsInTheFolderOfTheVideoOpenedLast()
    {
        // Arrange
        await OpenTenSeconds();
        _view.OpenPath = @"C:\Clips\b.mp4";

        // Act
        _view.RaiseOpenRequested();

        // Assert
        Assert.Equal(@"C:\Videos", _view.OpenAsked);
        Assert.Equal(@"C:\Clips\b.mp4", _view.Video!.Path);
    }

    [Fact]
    public void Drop_OpensTheFileDropped()
    {
        // Act
        _view.Drop(@"C:\Videos\dropped.mp4");

        // Assert
        Assert.Equal(@"C:\Videos\dropped.mp4", _view.Video!.Path);
    }

    [Fact]
    public async Task Speed_ChangesThePartAtThePlayhead_KeepsItsFrame_AndUndoes()
    {
        // Arrange: 0-4 and 4-10, the playhead 2 s into the second
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();
        _view.MovePlayhead(S(6));

        // Act
        _view.ChooseSpeed(2);

        // Assert: 6 s of the second part in 3 s, the same frame a second sooner
        Assert.Equal([Part(0, 4), new VideoSegmentModel(S(4), S(10), 2)], _view.Segments);
        Assert.Equal(S(5), _view.Playhead);
        Assert.Equal(S(6), _source.Frames[^1]);
        Assert.Equal(2, _view.Commands!.Speed);
        Assert.Equal("0:05.0 / 0:07.0   2 parts kept of 0:10.0   This part plays at 2\u00D7", _view.Status);
        Assert.Equal("trip.mp4 * - Video editor", _view.Title);

        _view.RaiseUndoRequested();
        Assert.Equal([Part(0, 4), Part(4, 10)], _view.Segments);
        Assert.Equal(1, _view.Commands!.Speed);
    }

    [Fact]
    public async Task Speed_ChangesThePartSelected_RatherThanThePartAtThePlayhead()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();
        _view.MovePlayhead(S(8));
        _view.SelectSegment(0);

        // Act
        _view.ChooseSpeed(0.5);

        // Assert: the first part plays 8 s, the playhead after it
        Assert.Equal([new VideoSegmentModel(S(0), S(4), 0.5), Part(4, 10)], _view.Segments);
        Assert.Equal(S(12), _view.Playhead);
        Assert.Equal(0.5, _view.Commands!.Speed);
    }

    [Fact]
    public async Task Play_GivesThePlayerThePartsSpeeds()
    {
        // Arrange: the whole video at 4x, so 2.5 s
        await OpenTenSeconds();
        _view.ChooseSpeed(4);

        // Act
        _view.RaisePlayToggled();
        _source.Playbacks[0].Position = S(2);
        _view.RaisePlaybackTicked();

        // Assert: the player has the speed, and its times are the result's
        Assert.Equal(4, _source.Playbacks[0].Edit.Segments[0].Speed);
        Assert.Equal(S(2), _view.Playhead);
    }

    [Fact]
    public async Task Speed_NotOffered_OrWhileNothingIsOpen_ChangesNothing()
    {
        _view.ChooseSpeed(2);
        Assert.Null(_view.Commands!.Speed);

        await OpenTenSeconds();
        _view.ChooseSpeed(3);
        Assert.Equal([Part(0, 10)], _view.Segments);
        Assert.False(_view.Commands!.CanUndo);
    }

    [Fact]
    public async Task Export_SavesThePartsSpeeds()
    {
        // Arrange
        await OpenTenSeconds();
        _view.ChooseSpeed(8);
        _view.ExportPath = @"C:\Videos\fast.mp4";

        // Act
        _view.RaiseExportRequested();

        // Assert
        Assert.Equal([new VideoSegmentModel(S(0), S(10), 8)], _source.Exported!.Value.Edit.Segments);
    }

    [Fact]
    public async Task AddSound_PutsTheFileAtThePlayhead_ForWhatsLeftOfTheVideo_Selected_AndUndoes()
    {
        // Arrange: a 30 s sound at 4 s of a 10 s video
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));

        // Act
        _view.RaiseAddSoundRequested();

        // Assert
        VideoSoundModel sound = new(@"C:\Music\beach.mp3", S(4), S(10), S(0), S(30));
        Assert.Equal([sound], _view.Sounds);
        Assert.Equal(0, _view.SelectedSound);
        Assert.Equal(@"C:\Videos", _view.SoundAsked);
        Assert.True(_view.Commands!.IsSoundVolume);
        Assert.Equal(1, _view.Commands.Volume);
        Assert.Contains("beach.mp3 from 0:04.0 to 0:10.0, volume 100%", _view.Status);
        Assert.Equal("trip.mp4 * - Video editor", _view.Title);

        _view.RaiseUndoRequested();
        Assert.Empty(_view.Sounds);
        Assert.Null(_view.SelectedSound);
    }

    // A window with a microphone and a clock of its own, its 10 s video open
    private static async Task<(FakeView View, FakeSource Source, FakeRecorder Recorder, ManualClock Clock, VideoEditorPresenter Presenter)>
        RecordingWindowAsync()
    {
        var view = new FakeView();
        var source = new FakeSource();
        var recorder = new FakeRecorder();
        var clock = new ManualClock();
        var presenter = new VideoEditorPresenter(view, source, recorder: recorder, time: clock);
        presenter.Start();
        await presenter.OpenAsync(VideoPath);

        return (view, source, recorder, clock, presenter);
    }

    [Fact]
    public async Task RecordVoice_PlaysWithoutSound_AndAddsTheVoiceWhereItWasHeard_AsOneStepToUndo()
    {
        // Arrange
        (FakeView view, FakeSource source, FakeRecorder recorder, ManualClock clock, _) = await RecordingWindowAsync();
        view.MovePlayhead(S(2));

        // Act: recording from 2 s, the video starting 0.15 s after the microphone
        view.RaiseRecordVoiceToggled();

        // Assert: beside the video, the video playing silent from the playhead, nothing else to change meanwhile
        Assert.Equal([@"C:\Videos\trip voice 1.wav"], recorder.Started);
        FakePlayback playback = source.Playbacks[^1];
        Assert.Equal(S(2), playback.From);
        Assert.Equal(0, playback.Edit.VideoVolume);
        Assert.Empty(playback.Edit.Sounds);
        Assert.True(view.IsPlaying);
        Assert.Equal(S(2), view.Recording);
        Assert.True(view.Commands!.IsRecording && view.Commands.CanRecord);
        Assert.False(view.Commands.CanSplit || view.Commands.CanAddSound || view.Commands.CanExport);
        view.RaiseAddSoundRequested();
        Assert.Null(view.SoundAsked);

        clock.Now = S(0.1);
        view.RaisePlaybackTicked();
        clock.Now = S(0.4);
        playback.Position = S(2.25);
        view.RaisePlaybackTicked();

        // Act: stopped, the file 3.15 s long
        source.SoundLength = S(3.15);
        view.RaiseRecordVoiceToggled();

        // Assert: what the microphone heard as 2 s played is at 2 s
        Assert.Equal(1, recorder.Stops);
        Assert.True(playback.IsDisposed);
        Assert.False(view.IsPlaying);
        Assert.Null(view.Recording);
        Assert.Equal([new VideoSoundModel(@"C:\Videos\trip voice 1.wav", S(2), S(5), S(0.15), S(3.15))], view.Sounds);
        Assert.Equal(0, view.SelectedSound);
        Assert.False(view.Commands.IsRecording);
        Assert.Equal("Recorded trip voice 1.wav", view.Notice);
        Assert.Contains(@"C:\Videos\trip voice 1.wav", source.Waveforms);

        view.RaiseUndoRequested();
        Assert.Empty(view.Sounds);
    }

    [Fact]
    public async Task RecordVoice_StopsWithPlaying_AtTheEnd_KeepingOnlyWhatTheVideoHas()
    {
        // Arrange: recording from 8 s
        (FakeView view, FakeSource source, FakeRecorder recorder, ManualClock _, _) = await RecordingWindowAsync();
        view.MovePlayhead(S(8));
        view.RaiseRecordVoiceToggled();
        FakePlayback playback = source.Playbacks[^1];
        source.SoundLength = S(2.5);

        // Act: playing reaches the end
        playback.Position = S(10);
        view.RaisePlaybackTicked();

        // Assert
        Assert.Equal(1, recorder.Stops);
        Assert.Equal([new VideoSoundModel(@"C:\Videos\trip voice 1.wav", S(8), S(10), S(0), S(2.5))], view.Sounds);
    }

    [Fact]
    public async Task RecordVoice_WithoutAMicrophone_SaysWhy_AndChangesNothing_AndIsOffWithoutARecorder()
    {
        // Arrange
        (FakeView view, FakeSource source, FakeRecorder recorder, ManualClock _, _) = await RecordingWindowAsync();
        recorder.Problem = "No microphone was found.";

        // Act
        view.RaiseRecordVoiceToggled();

        // Assert
        Assert.Equal("Your voice can't be recorded: No microphone was found.", view.Problems.Single());
        Assert.Empty(source.Playbacks);
        Assert.False(view.Commands!.IsRecording);
        Assert.True(view.Commands.CanRecord && view.Commands.CanAddSound);

        await OpenTenSeconds();
        Assert.False(_view.Commands!.CanRecord);
    }

    [Fact]
    public async Task RecordVoice_Closing_AsksFirst_AndDropsTheRecording()
    {
        // Arrange
        (FakeView view, _, FakeRecorder recorder, ManualClock _, VideoEditorPresenter presenter) = await RecordingWindowAsync();
        view.RaiseRecordVoiceToggled();

        // Act & Assert: no keeps recording, yes closes without it
        view.ConfirmAnswer = false;
        Assert.True(view.Close());
        Assert.True(view.Commands!.IsRecording);

        view.ConfirmAnswer = true;
        Assert.False(view.Close());
        presenter.Dispose();
        Assert.True(recorder.IsDisposed);
        Assert.Equal(0, recorder.Stops);
        Assert.Empty(view.Sounds);
    }

    [Fact]
    public async Task Waveforms_AreReadOncePerFile_TheVideosSoundsAndVideosAdded()
    {
        // Act: the video, a sound twice and a video added
        await OpenTenSeconds();
        _view.RaiseAddSoundRequested();
        _view.RaiseAddSoundRequested();
        _view.OpenPath = @"C:\Clips\intro.mp4";
        _view.RaiseAddVideoRequested();

        // Assert: the video opened is shown as null
        Assert.Equal([VideoPath, @"C:\Music\beach.mp3", @"C:\Clips\intro.mp4"], _source.Waveforms);
        Assert.Equal([null, @"C:\Music\beach.mp3", @"C:\Clips\intro.mp4"], _view.WaveformsShown);
    }

    [Fact]
    public async Task Waveforms_OfAVideoNoLongerOpen_AreNotShown_AndTheNewOnesAreRead()
    {
        // Arrange: the first video's waveform held back while another opens
        _source.WaveformGate = new TaskCompletionSource();
        await OpenTenSeconds();
        TaskCompletionSource first = _source.WaveformGate;
        _source.WaveformGate = null;
        await _presenter.OpenAsync(@"C:\Videos\other.mp4");

        // Act
        first.SetResult();

        // Assert: only the second's
        Assert.Equal([VideoPath, @"C:\Videos\other.mp4"], _source.Waveforms);
        Assert.Equal([null], _view.WaveformsShown);
    }

    [Fact]
    public async Task AddSound_Cancelled_OrAFileWindowsCantPlay_AddsNothing()
    {
        // Arrange
        await OpenTenSeconds();
        _view.SoundPath = null;

        // Act
        _view.RaiseAddSoundRequested();
        _view.SoundPath = @"C:\Music\notes.txt";
        _source.SoundProblem = "it isn't a sound Windows plays.";
        _view.RaiseAddSoundRequested();

        // Assert
        Assert.Empty(_view.Sounds);
        Assert.Equal("notes.txt can't be added: it isn't a sound Windows plays.", _view.Problems.Single());
        Assert.False(_view.Commands!.CanUndo);
    }

    [Fact]
    public async Task DragSound_KeepsItInTheVideo_AsOneStepToUndo()
    {
        // Arrange
        await OpenTenSeconds();
        _view.RaiseAddSoundRequested();
        VideoSoundModel sound = _view.Sounds[0];

        // Act: its start dragged 2 s later, a step of the way first
        _view.DragSound(new VideoSoundDragModel(0, sound with { Start = S(1), FileStart = S(1) }, VideoTextEdge.Start, false));
        _view.DragSound(new VideoSoundDragModel(0, sound with { Start = S(2), FileStart = S(2) }, VideoTextEdge.Start, true));

        // Assert: from 2 s, 2 s into the file
        Assert.Equal(sound with { Start = S(2), FileStart = S(2) }, _view.Sounds[0]);
        _view.RaiseUndoRequested();
        Assert.Equal(sound, _view.Sounds[0]);
        _view.RaiseUndoRequested();
        Assert.Empty(_view.Sounds);
    }

    [Fact]
    public async Task Volume_ChangesTheSoundSelected_OrElseTheVideosOwnSound()
    {
        // Arrange
        await OpenTenSeconds();
        _view.RaiseAddSoundRequested();

        // Act
        _view.ChooseVolume(0.5);
        _view.SelectSound(null);
        _view.ChooseVolume(0);

        // Assert
        Assert.Equal(0.5, _view.Sounds[0].Volume);
        Assert.False(_view.Commands!.IsSoundVolume);
        Assert.Equal(0, _view.Commands.Volume);
        Assert.Contains("Video's sound Off", _view.Status);

        _view.RaiseUndoRequested();
        Assert.Equal(1, _view.Commands!.Volume);
    }

    [Fact]
    public async Task Delete_WithASoundSelected_DeletesTheSound()
    {
        // Arrange
        await OpenTenSeconds();
        _view.RaiseAddSoundRequested();
        Assert.True(_view.Commands!.CanDelete);

        // Act
        _view.RaiseDeleteRequested();

        // Assert: the sound, not the part
        Assert.Empty(_view.Sounds);
        Assert.Equal([Part(0, 10)], _view.Segments);
        Assert.False(_view.Commands!.CanDelete);
    }

    [Fact]
    public async Task SelectingASound_UnselectsADrawingAndAPart_AndTheOtherWayRound()
    {
        // Arrange
        await OpenTenSeconds();
        _view.RaiseAddDrawingRequested();
        _view.RaiseAddSoundRequested();

        // Act & Assert
        Assert.Equal(0, _view.SelectedSound);
        Assert.Null(_view.SelectedDrawing);
        _view.SelectDrawing(0);
        Assert.Null(_view.SelectedSound);
        _view.SelectSound(0);
        Assert.Null(_view.SelectedDrawing);
        _view.SelectSegment(0);
        Assert.Null(_view.SelectedSound);
    }

    [Fact]
    public async Task Export_SavesTheSoundsAndTheVideosVolume()
    {
        // Arrange
        await OpenTenSeconds();
        _view.RaiseAddSoundRequested();
        _view.SelectSound(null);
        _view.ChooseVolume(0.25);
        _view.ExportPath = @"C:\Videos\music.mp4";

        // Act
        _view.RaiseExportRequested();

        // Assert
        VideoEditModel edit = _source.Exported!.Value.Edit;
        Assert.Equal([new VideoSoundModel(@"C:\Music\beach.mp3", S(0), S(10), S(0), S(30))], edit.Sounds);
        Assert.Equal(0.25, edit.VideoVolume);
        Assert.Equal("trip.mp4 - Video editor", _view.Title);
    }

    [Fact]
    public async Task Draw_AsksOverTheFrameAtThePlayhead_AndPutsTheDrawingThereForThreeSeconds_Selected()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));

        // Act
        _view.RaiseAddDrawingRequested();

        // Assert
        Assert.Equal(S(4), _source.Frames[^1]);
        Assert.Empty(_view.DrawingsAsked.Single().Annotations);
        VideoDrawingModel drawing = _view.Drawings.Single();
        Assert.Equal((S(4), S(7)), (drawing.Start, drawing.End));
        Assert.Equal([_box], drawing.Annotations);
        Assert.Equal(0, _view.SelectedDrawing);
        Assert.Contains("Drawing from 0:04.0 to 0:07.0", _view.Status);
        Assert.True(_view.Commands!.CanDelete);

        _view.RaiseUndoRequested();
        Assert.Empty(_view.Drawings);
    }

    [Fact]
    public async Task Draw_LeftEmpty_AddsNothing()
    {
        // Arrange
        await OpenTenSeconds();
        _view.DrawingAnswer = _ => [];

        // Act
        _view.RaiseAddDrawingRequested();

        // Assert
        Assert.Empty(_view.Drawings);
        Assert.False(_view.Commands!.CanUndo);
    }

    [Fact]
    public async Task EditDrawing_AsksOverItsFirstFrame_WithWhatIsDrawn_AndEmptiedDeletesIt()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(2));
        _view.RaiseAddDrawingRequested();
        _view.MovePlayhead(S(9));
        int framesBefore = _source.Frames.Count;

        // Act: one more box
        _view.EditDrawing(0);

        // Assert: over the frame at 2 s, starting from the box
        Assert.Equal(S(2), _source.Frames[framesBefore]);
        Assert.Equal([_box], _view.DrawingsAsked[^1].Annotations);
        Assert.Equal(2, _view.Drawings[0].Annotations.Count);

        // Emptied, it goes
        _view.DrawingAnswer = _ => [];
        _view.EditDrawing(0);
        Assert.Empty(_view.Drawings);
        Assert.Null(_view.SelectedDrawing);
    }

    [Fact]
    public async Task DragDrawing_MovesWhatIsDrawnOrItsTimes_AsOneStepToUndo()
    {
        // Arrange
        await OpenTenSeconds();
        _view.RaiseAddDrawingRequested();
        VideoDrawingModel drawing = _view.Drawings[0];
        VideoDrawingModel moved = VideoDrawings.Moved(drawing, new Size(30, 0));

        // Act: moved on the picture, a step of the way first
        _view.DragDrawing(new VideoDrawingDragModel(0, VideoDrawings.Moved(drawing, new Size(10, 0)), VideoTextEdge.None, false));
        _view.DragDrawing(new VideoDrawingDragModel(0, moved, VideoTextEdge.None, true));

        // Assert
        Assert.Equal(new Rectangle(40, 10, 100, 50), ((RectangleAnnotationModel)_view.Drawings[0].Annotations[0]).Bounds);
        _view.RaiseUndoRequested();
        Assert.Same(drawing, _view.Drawings[0]);

        // Its end dragged past the video's: at the end
        _view.DragDrawing(new VideoDrawingDragModel(0, drawing with { End = S(20) }, VideoTextEdge.End, true));
        Assert.Equal(S(10), _view.Drawings[0].End);
    }

    [Fact]
    public async Task Delete_WithADrawingSelected_DeletesTheDrawing_AndSelectingIt_UnselectsTheRest()
    {
        // Arrange
        await OpenTenSeconds();
        _view.RaiseAddSoundRequested();
        _view.RaiseAddDrawingRequested();
        Assert.Null(_view.SelectedSound);

        // Act & Assert
        _view.SelectSound(0);
        Assert.Null(_view.SelectedDrawing);
        _view.SelectDrawing(0);
        Assert.Null(_view.SelectedSound);
        _view.RaiseDeleteRequested();
        Assert.Empty(_view.Drawings);
        Assert.Single(_view.Sounds);
        Assert.Equal([Part(0, 10)], _view.Segments);
    }

    [Fact]
    public async Task Export_SavesTheDrawings()
    {
        // Arrange
        await OpenTenSeconds();
        _view.RaiseAddDrawingRequested();
        _view.ExportPath = @"C:\Videos\drawn.mp4";

        // Act
        _view.RaiseExportRequested();

        // Assert
        Assert.Equal(_view.Drawings, _source.Exported!.Value.Edit.Drawings);
        Assert.Equal("trip.mp4 - Video editor", _view.Title);
    }

    [Fact]
    public async Task MovePart_ToTheSecondTrack_LeavesABlank_SelectsIt_AndIsOneStepToUndo()
    {
        // Arrange: 0-4 and 4-10
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();

        // Act: the first part up, let go at 5 s
        _view.MovePart(fromSecondTrack: false, 0, toSecondTrack: true, S(5));

        // Assert: the same length, a blank where it was, and it on the second track, selected
        Assert.Equal([VideoSegmentModel.Blank(S(4)), Part(4, 10)], _view.Segments);
        Assert.Equal([new VideoOverlayModel(Part(0, 4), S(5))], _view.Overlays);
        Assert.Equal(0, _view.SelectedOverlay);
        Assert.Null(_view.Selected);
        Assert.Contains("On the second track from 0:05.0 to 0:09.0", _view.Status);
        Assert.Equal("trip.mp4 * - Video editor", _view.Title);

        _view.RaiseUndoRequested();
        Assert.Equal([Part(0, 4), Part(4, 10)], _view.Segments);
        Assert.Empty(_view.Overlays);
    }

    [Fact]
    public async Task Frame_IsTheSecondTracksWhereItPlays_AndNothingOverABlank()
    {
        // Arrange: 0-4 up to the second track at 6 s
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();
        _view.MovePart(fromSecondTrack: false, 0, toSecondTrack: true, S(6));

        // Act & Assert: at 7 s, 1 s into it
        _view.MovePlayhead(S(7));
        Assert.Equal(S(1), _source.Frames[^1]);

        // Over the blank: no frame asked, nothing shown
        int asked = _source.Frames.Count;
        _view.MovePlayhead(S(2));
        Assert.Equal(asked, _source.Frames.Count);
        Assert.Null(_view.Frame);
    }

    [Fact]
    public async Task MovePart_BackToTheFirstTrack_FillsTheBlank()
    {
        // Arrange: 0-4 up to the second track at 6 s
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();
        _view.MovePart(fromSecondTrack: false, 0, toSecondTrack: true, S(6));

        // Act: back down at the start
        _view.MovePart(fromSecondTrack: true, 0, toSecondTrack: false, S(0));

        // Assert
        Assert.Equal([Part(0, 4), Part(4, 10)], _view.Segments);
        Assert.Empty(_view.Overlays);
        Assert.Equal(0, _view.Selected);
    }

    [Fact]
    public async Task FindWaits_ShowsThemWhileAsking_ThenSpeedsThemUp_AsOneStepToUndo()
    {
        // Arrange: the picture still from 2 s to 6 s
        await OpenTenSeconds();
        _source.GreyAt = time => time >= S(2) && time <= S(6) ? (byte)200 : (byte)((int)(time.TotalMilliseconds / 500) * 50 % 256);
        _view.WaitAnswer = VideoWaitOptionsModel.Default;

        // Act
        _view.RaiseFindWaitsRequested();

        // Assert: shown on the timeline while asked, gone after; half a second of each end kept, the rest 8 times as fast
        (IReadOnlyList<(TimeSpan Start, TimeSpan End)> shown, string description) = Assert.Single(_view.WaitsAsked);
        Assert.Equal([(S(2), S(6))], shown);
        Assert.Equal("1 wait, 4.00 s in all: the video gets 2.62 s shorter.", description);
        Assert.Empty(_view.Waits);
        Assert.Equal([new(S(0), S(2.5)), new(S(2.5), S(5.5), 8), new(S(5.5), S(10))], _view.Segments);
        Assert.Equal("Sped up 1 wait to 8×", _view.Notice);
        Assert.True(_view.Commands!.CanFindWaits);

        _view.RaiseUndoRequested();
        Assert.Equal([new(S(0), S(10))], _view.Segments);
    }

    [Fact]
    public async Task FindWaits_WithNone_SaysSo_AndCancelledChangesNothing()
    {
        // Arrange
        await OpenTenSeconds();

        // Act & Assert: the picture changes all the time
        _view.RaiseFindWaitsRequested();
        Assert.Empty(_view.WaitsAsked);
        Assert.Equal("No waits: the picture changes all the time", _view.Notice);

        // A wait, but the question cancelled
        _source.GreyAt = _ => 100;
        _view.WaitAnswer = null;
        _view.RaiseFindWaitsRequested();
        Assert.Single(_view.WaitsAsked);
        Assert.Equal([new(S(0), S(10))], _view.Segments);
        Assert.Equal("trip.mp4 - Video editor", _view.Title);
    }

    [Fact]
    public async Task AddVideo_PutsItOnTheSecondTrackAtThePlayhead_WithItsFile_AndFramesComeFromIt()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(2));
        _view.OpenPath = @"C:\Clips\intro.mp4";

        // Act
        _view.RaiseAddVideoRequested();

        // Assert: all of its 6 s, from 2 s, so the result is 8 s long
        VideoOverlayModel added = Assert.Single(_view.Overlays);
        Assert.Equal(new VideoOverlayModel(new VideoSegmentModel(S(0), S(6)) { File = @"C:\Clips\intro.mp4" }, S(2)), added);
        Assert.Equal(0, _view.SelectedOverlay);
        Assert.Equal("trip.mp4 * - Video editor", _view.Title);
        Assert.True(_view.Commands!.CanAddVideo);

        // The timeline's pictures of it, after the video's (one a second, 8 at least)
        Assert.Equal(10, _view.Thumbnails.Count(thumbnail => thumbnail.File is null));
        Assert.Equal(8, _view.Thumbnails.Count(thumbnail => thumbnail.File == @"C:\Clips\intro.mp4"));

        _view.MovePlayhead(S(3));
        Assert.Equal((@"C:\Clips\intro.mp4", S(1)), (_source.FrameFiles[^1], _source.Frames[^1]));

        // Its end can't be trimmed past its file's 6 s
        _view.Trim(new VideoTrimModel(0, false, S(9), true) { OnSecondTrack = true });
        Assert.Equal(S(6), _view.Overlays[0].Part.End);
    }

    [Fact]
    public async Task OverlayLook_ShowsAPartSmallInItsCorner_OverTheFirstTrack_AsOneStepToUndo()
    {
        // Arrange: a 1280 by 720 video added at 2 s over the 640 by 360 one opened
        await OpenTenSeconds();
        _view.MovePlayhead(S(2));
        _view.OpenPath = @"C:\Clips\intro.mp4";
        _view.RaiseAddVideoRequested();

        // Act: small at the bottom right, with both sounds
        _view.ChangeLook(0, VideoOverlaySound.Both, VideoInsetModel.Default);
        _view.MovePlayhead(S(3));

        // Assert: the first track's frame, with the part's over it in a box a third as wide, 10.8 pixels from the edges
        VideoOverlayModel small = Assert.Single(_view.Overlays);
        Assert.Equal((VideoOverlaySound.Both, VideoInsetModel.Default), (small.Sound, small.Inset));
        Assert.Equal(0, _view.SelectedOverlay);
        Assert.Contains("small at the bottom right, with the first track's sound", _view.Status);
        Assert.Equal((null, S(3)), (_source.FrameFiles[^2], _source.Frames[^2]));
        Assert.Equal((@"C:\Clips\intro.mp4", S(1)), (_source.FrameFiles[^1], _source.Frames[^1]));
        Assert.Equal((214, 120), _source.FrameSizes[^1]);
        VideoInsetFrameModel inset = Assert.IsType<VideoInsetFrameModel>(_view.Inset);
        Assert.Equal((640 - 10.8 - 640 / 3.0) / 640, inset.X, 6);
        Assert.Equal((360 - 10.8 - 120) / 360, inset.Y, 6);
        Assert.Equal(1 / 3.0, inset.Width, 6);

        // One step back: over the whole picture again, and nothing small
        _view.RaiseUndoRequested();
        Assert.Equal((VideoOverlaySound.Own, null), (_view.Overlays[0].Sound, _view.Overlays[0].Inset));
        Assert.Null(_view.Inset);
    }

    [Fact]
    public async Task Fade_TwoPartsThatMeet_DipToBlackInTheStill_EachFadeOneStepToUndo()
    {
        // Arrange: 0-4 and 4-10
        await OpenTenSeconds();
        _view.MovePlayhead(S(4));
        _view.RaiseSplitRequested();

        // Act: the first fades out for a second, the second in, and out for longer than it has room for
        _view.Fade(false, 0, false, S(1));
        _view.Fade(false, 1, true, S(1));
        _view.Fade(false, 1, false, S(30));

        // Assert: what they keep, the status, and how dark the still is
        Assert.Equal(S(1), _view.Segments[0].FadeOut);
        Assert.Equal((S(1), S(5)), (_view.Segments[1].FadeIn, _view.Segments[1].FadeOut));
        Assert.Equal(1, _view.Selected);
        Assert.Contains($"fades in {VideoCuts.FormatLength(S(1))} and fades out {VideoCuts.FormatLength(S(5))}", _view.Status);
        _view.MovePlayhead(S(3.5));
        Assert.Equal(0.5, _view.Darkness, 6);
        _view.MovePlayhead(S(4));
        Assert.Equal(1, _view.Darkness, 6);
        _view.MovePlayhead(S(2));
        Assert.Equal(0, _view.Darkness);

        // The same again changes nothing; three steps back, none
        _view.Fade(false, 0, false, S(1));
        _view.RaiseUndoRequested();
        Assert.Equal((S(1), TimeSpan.Zero), (_view.Segments[1].FadeIn, _view.Segments[1].FadeOut));
        _view.RaiseUndoRequested();
        _view.RaiseUndoRequested();
        Assert.All(_view.Segments, part => Assert.Equal((TimeSpan.Zero, TimeSpan.Zero), (part.FadeIn, part.FadeOut)));
    }

    [Fact]
    public async Task PartMoved_AlongTheFirstTrack_PutsItAmongTheOthers_Selected_AsOneStepToUndo()
    {
        // Arrange: 0-3, 3-6 and 6-10
        await OpenTenSeconds();
        _view.MovePlayhead(S(3));
        _view.RaiseSplitRequested();
        _view.MovePlayhead(S(6));
        _view.RaiseSplitRequested();

        // Act: the first part let go with its start at 7 s
        _view.MovePart(false, 0, false, S(7));

        // Assert
        Assert.Equal([new(S(3), S(6)), new(S(6), S(10)), new(S(0), S(3))], _view.Segments);
        Assert.Equal(2, _view.Selected);
        _view.RaiseUndoRequested();
        Assert.Equal([new(S(0), S(3)), new(S(3), S(6)), new(S(6), S(10))], _view.Segments);
    }

    [Fact]
    public async Task SecondTrack_SplitDeleteAndSpeed_ActOnThePartSelected()
    {
        // Arrange: a video added at 0 s, 6 s long, selected
        await OpenTenSeconds();
        _view.OpenPath = @"C:\Clips\intro.mp4";
        _view.RaiseAddVideoRequested();

        // Act & Assert: split at 2 s, the first half twice as fast, then the second half deleted
        _view.MovePlayhead(S(2));
        _view.SelectOverlay(0);
        _view.RaiseSplitRequested();
        Assert.Equal([S(0), S(2)], _view.Overlays.Select(overlay => overlay.At));
        Assert.Equal([Part(0, 10)], _view.Segments);

        _view.SelectOverlay(0);
        _view.ChooseSpeed(2);
        Assert.Equal(S(1), _view.Overlays[0].Part.Duration);
        Assert.Equal(2, _view.Commands!.Speed);

        _view.SelectOverlay(1);
        _view.RaiseDeleteRequested();
        Assert.Single(_view.Overlays);
        Assert.Equal([Part(0, 10)], _view.Segments);
    }

    [Fact]
    public async Task CutShaded_KeepsTheSecondTracksPartsBetweenTheMarkers()
    {
        // Arrange: a video added at 2 s (2-8), the markers at 4 s and 6 s
        await OpenTenSeconds();
        _view.MovePlayhead(S(2));
        _view.OpenPath = @"C:\Clips\intro.mp4";
        _view.RaiseAddVideoRequested();
        _view.MoveMarker(isStart: true, S(4));
        _view.MoveMarker(isStart: false, S(6));

        // Act
        _view.RaiseCutShadedRequested();

        // Assert: 2-4 of it, from the start
        Assert.Equal(new VideoOverlayModel(new VideoSegmentModel(S(2), S(4)) { File = @"C:\Clips\intro.mp4" }, S(0)), Assert.Single(_view.Overlays));
        Assert.Equal([Part(4, 6)], _view.Segments);
    }

    private sealed class FakeRecorder : IVoiceRecorder
    {
        public List<string> Started { get; } = [];

        public int Stops { get; private set; }

        public string? Problem { get; set; }

        public bool IsDisposed { get; private set; }

        public Task StartAsync(string path)
        {
            if (Problem is string problem)
            {
                return Task.FromException(new VideoException(problem));
            }

            Started.Add(path);

            return Task.CompletedTask;
        }

        public Task StopAsync()
        {
            Stops++;

            return Task.CompletedTask;
        }

        public void Dispose() => IsDisposed = true;
    }

    // A clock that moves only when told, a tick a tick
    private sealed class ManualClock : TimeProvider
    {
        public TimeSpan Now { get; set; }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => Now.Ticks;
    }

    private sealed class FakePlayback(VideoEditModel edit, TimeSpan from) : IVideoPlayback
    {
        public VideoEditModel Edit { get; } = edit;

        public TimeSpan From { get; } = from;

        public TimeSpan Position { get; set; } = from;

        public bool IsEnded { get; set; }

        public string? Problem { get; set; }

        public VideoFrameModel? Frame { get; set; }

        public List<TimeSpan> Seeks { get; } = [];

        public bool IsDisposed { get; private set; }

        public void Seek(TimeSpan output)
        {
            Seeks.Add(output);
            Position = output;
        }

        public VideoFrameModel? TakeFrame()
        {
            VideoFrameModel? frame = Frame;
            Frame = null;

            return frame;
        }

        public void Dispose() => IsDisposed = true;
    }

    private sealed class FakeSource : IVideoSource
    {
        public List<FakePlayback> Playbacks { get; } = [];

        public string? PlayProblem { get; set; }

        public IVideoPlayback Play(VideoEditModel edit, TimeSpan from, int maxWidth, int maxHeight)
        {
            if (PlayProblem is string problem)
            {
                throw new VideoException(problem);
            }

            var playback = new FakePlayback(edit, from);
            Playbacks.Add(playback);

            return playback;
        }

        public string? OpenProblem { get; set; }

        public bool WaitForCancel { get; set; }

        public List<TimeSpan> Frames { get; } = [];

        public (VideoEditModel Edit, string Path)? Exported { get; private set; }

        public Task<VideoInfoModel> OpenAsync(string path) =>
            OpenProblem is string problem
                ? Task.FromException<VideoInfoModel>(new VideoException(problem))
                : Task.FromResult(new VideoInfoModel(path, TimeSpan.FromSeconds(10), 640, 360, 25));

        /// <summary>The paths whose waveform was asked, in order.</summary>
        public List<string> Waveforms { get; } = [];

        /// <summary>Holds waveforms back until set: <see cref="WaveformAsync"/> then waits for it.</summary>
        public TaskCompletionSource? WaveformGate { get; set; }

        public async Task<VideoWaveformModel?> WaveformAsync(string path, CancellationToken cancellationToken)
        {
            Waveforms.Add(path);

            if (WaveformGate is TaskCompletionSource gate)
            {
                await gate.Task;
            }

            return new VideoWaveformModel(VideoWaveformModel.DefaultPeaksPerSecond, [10, 20, 30]);
        }

        public string? SoundProblem { get; set; }

        public Task<TimeSpan> SoundLengthAsync(string path) =>
            SoundProblem is string problem
                ? Task.FromException<TimeSpan>(new VideoException(problem))
                : Task.FromResult(SoundLength);

        public TimeSpan SoundLength { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>The file each frame in <see cref="Frames"/> was asked of: null for the video opened.</summary>
        public List<string?> FrameFiles { get; } = [];

        public List<(int Width, int Height)> FrameSizes { get; } = [];

        /// <summary>How long a video added is.</summary>
        public TimeSpan AddedLength { get; set; } = TimeSpan.FromSeconds(6);

        public Task<VideoInfoModel> AddAsync(string path) =>
            OpenProblem is string problem
                ? Task.FromException<VideoInfoModel>(new VideoException(problem))
                : Task.FromResult(new VideoInfoModel(path, AddedLength, 1280, 720, 30));

        public Task<byte[]> FrameAtAsync(string? file, TimeSpan time, int maxWidth, int maxHeight)
        {
            Frames.Add(time);
            FrameFiles.Add(file);
            FrameSizes.Add((maxWidth, maxHeight));

            return Task.FromResult(new byte[] { 1 });
        }

        public Task<IReadOnlyList<byte[]>> FramesAtAsync(string? file, IReadOnlyList<TimeSpan> times, int height) =>
            Task.FromResult<IReadOnlyList<byte[]>>([.. times.Select(_ => new byte[] { 2 })]);

        /// <summary>The grey of the video at a time of its file, for GreysAtAsync: all different at first, so no waits.</summary>
        public Func<TimeSpan, byte> GreyAt { get; set; } = time => (byte)((int)(time.TotalMilliseconds / 500) * 50 % 256);

        public Task<IReadOnlyList<byte[]>> GreysAtAsync(
            IReadOnlyList<TimeSpan> times,
            int width,
            int height,
            IProgress<double> progress,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress.Report(50);

            return Task.FromResult<IReadOnlyList<byte[]>>([.. times.Select(time => Enumerable.Repeat(GreyAt(time), 4).ToArray())]);
        }

        /// <summary>The options of the last save.</summary>
        public VideoSaveOptionsModel? ExportOptions { get; private set; }

        /// <summary>What a sample measures a second; each measure is in <see cref="Sampled"/>.</summary>
        public double SampleBytesPerSecond { get; set; } = 100_000;

        public List<(VideoSaveOptionsModel Options, bool IsGif)> Sampled { get; } = [];

        public string? SampleProblem { get; set; }

        public Task<double> SampleBytesPerSecondAsync(
            VideoEditModel edit,
            VideoSaveOptionsModel options,
            bool isGif,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (SampleProblem is string problem)
            {
                return Task.FromException<double>(new VideoException(problem));
            }

            Sampled.Add((options, isGif));

            return Task.FromResult(SampleBytesPerSecond);
        }

        public Task ExportAsync(
            VideoEditModel edit,
            string path,
            IProgress<double> progress,
            CancellationToken cancellationToken,
            VideoSaveOptionsModel? options = null)
        {
            ExportOptions = options;

            if (WaitForCancel)
            {
                // Cancelled at once, with the presenter going on inline, as there's no UI thread to go back to
                var running = new TaskCompletionSource();
                cancellationToken.Register(() => running.SetCanceled(cancellationToken));
                progress.Report(10);

                return running.Task;
            }

            progress.Report(0);
            progress.Report(50);
            progress.Report(100);
            Exported = (edit, path);

            return Task.CompletedTask;
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeView : IVideoEditorView
    {
        public event EventHandler? OpenRequested;

        public event EventHandler<string>? FileDropped;

        public event EventHandler<TimeSpan>? PlayheadMoved;

        public event EventHandler<VideoStep>? StepRequested;

        public event EventHandler<int?>? SegmentSelected;

        public event EventHandler<VideoTrimModel>? TrimRequested;

        public event EventHandler<int?>? OverlaySelected;

        public event EventHandler<VideoPartMoveModel>? PartMoved;

        public event EventHandler<VideoOverlayLookModel>? OverlayLookChanged;

        public event EventHandler<VideoFadeRequestModel>? FadeRequested;

        public event EventHandler? AddVideoRequested;

        public event EventHandler? FindWaitsRequested;

        public event EventHandler<VideoMarkerDragModel>? MarkerMoved;

        public event EventHandler<bool>? SplitAtMarkerRequested;

        public event EventHandler? CutShadedRequested;

        public event EventHandler? MarkersReset;

        public event EventHandler<VideoSectionDragModel>? SectionDragged;

        public event EventHandler? SplitSectionRequested;

        public event EventHandler<VideoTimeEntryModel>? TimeEntered;

        public VideoItemTimesModel? SelectedTimes { get; private set; }

        public void ShowSelectedTimes(VideoItemTimesModel? times) => SelectedTimes = times;

        public void EnterTime(VideoTimeField field, TimeSpan time) =>
            TimeEntered?.Invoke(this, new VideoTimeEntryModel(field, time));

        public void DragSection(TimeSpan from, TimeSpan to, bool isDone = true) =>
            SectionDragged?.Invoke(this, new VideoSectionDragModel(from, to, isDone));

        public void RaiseSplitSectionRequested() => SplitSectionRequested?.Invoke(this, EventArgs.Empty);

        public event EventHandler? AddDrawingRequested;

        public event EventHandler<int?>? DrawingSelected;

        public event EventHandler<int>? DrawingEditRequested;

        public event EventHandler<VideoDrawingDragModel>? DrawingDragged;

        public event EventHandler? AddSoundRequested;

        public event EventHandler? RecordVoiceToggled;

        public event EventHandler<int?>? SoundSelected;

        public event EventHandler<VideoSoundDragModel>? SoundDragged;

        public event EventHandler<double>? VolumeRequested;

        public event EventHandler<double>? SpeedRequested;

        public event EventHandler? SplitRequested;

        public event EventHandler? DeleteRequested;

        public event EventHandler? UndoRequested;

        public event EventHandler? RedoRequested;

        public event EventHandler? PlayToggled;

        public event EventHandler? PlaybackTicked;

        public event EventHandler? ExportRequested;

        public event EventHandler? ExportCancelled;

        public event EventHandler<CancelEventArgs>? CloseRequested;

        public string Title { get; private set; } = string.Empty;

        public VideoInfoModel? Video { get; private set; }

        public IReadOnlyList<VideoSegmentModel> Segments { get; private set; } = [];

        public IReadOnlyList<VideoGapModel> Gaps { get; private set; } = [];

        public IReadOnlyList<VideoOverlayModel> Overlays { get; private set; } = [];

        public int? SelectedOverlay { get; private set; }

        public int? Selected { get; private set; }

        public IReadOnlyList<VideoSoundModel> Sounds { get; private set; } = [];

        public int? SelectedSound { get; private set; }

        public IReadOnlyList<VideoDrawingModel> Drawings { get; private set; } = [];

        public int? SelectedDrawing { get; private set; }

        /// <summary>What AskDrawing answers: given what is drawn already, what the user leaves.</summary>
        public Func<IReadOnlyList<AnnotationModel>, IReadOnlyList<AnnotationModel>> DrawingAnswer { get; set; } =
            annotations => [.. annotations, new RectangleAnnotationModel(new Rectangle(10, 10, 100, 50), Color.Red, 4)];

        public List<(byte[]? Frame, IReadOnlyList<AnnotationModel> Annotations)> DrawingsAsked { get; } = [];

        public List<VideoInsetFrameModel?> DrawingInsets { get; } = [];

        public string? SoundPath { get; set; } = @"C:\Music\beach.mp3";

        public string? SoundAsked { get; private set; }

        public TimeSpan Playhead { get; private set; }

        public byte[]? Frame { get; private set; }

        public VideoInsetFrameModel? Inset { get; private set; }

        public double Darkness { get; private set; }

        public IReadOnlyList<VideoThumbnailModel> Thumbnails { get; private set; } = [];

        public VideoCommandsModel? Commands { get; private set; }

        public bool IsPlaying { get; private set; }

        public string Status { get; private set; } = string.Empty;

        public List<double?> Progress { get; } = [];

        public string? Notice { get; private set; }

        public List<string> Problems { get; } = [];

        public List<string> Questions { get; } = [];

        public bool ConfirmAnswer { get; set; } = true;

        public string? OpenPath { get; set; }

        public string? OpenAsked { get; private set; }

        public string? ExportPath { get; set; }

        public (string Name, string Folder)? ExportAsked { get; private set; }

        /// <summary>The save dialog asked last, and what its lines said: at once, then measured.</summary>
        public VideoSaveDialogModel? SaveAsked { get; private set; }

        public List<string> SaveLines { get; } = [];

        /// <summary>What was asked, in order: "how" for the save dialog, "where" for the path.</summary>
        public List<string> Asked { get; } = [];

        /// <summary>What the save dialog changes before it's done: the choices it was given by default; null cancels.</summary>
        public Func<VideoSaveChoicesModel, VideoSaveChoicesModel?> SaveAnswer { get; set; } = choices => choices;

        public void RaiseOpenRequested() => OpenRequested?.Invoke(this, EventArgs.Empty);

        public void RaiseSplitRequested() => SplitRequested?.Invoke(this, EventArgs.Empty);

        public void ChooseSpeed(double speed) => SpeedRequested?.Invoke(this, speed);

        public void RaiseDeleteRequested() => DeleteRequested?.Invoke(this, EventArgs.Empty);

        public void RaiseUndoRequested() => UndoRequested?.Invoke(this, EventArgs.Empty);

        public void RaiseRedoRequested() => RedoRequested?.Invoke(this, EventArgs.Empty);

        public void RaisePlayToggled() => PlayToggled?.Invoke(this, EventArgs.Empty);

        public void RaisePlaybackTicked() => PlaybackTicked?.Invoke(this, EventArgs.Empty);

        public void RaiseExportRequested() => ExportRequested?.Invoke(this, EventArgs.Empty);

        public void RaiseExportCancelled() => ExportCancelled?.Invoke(this, EventArgs.Empty);

        public void MovePlayhead(TimeSpan time) => PlayheadMoved?.Invoke(this, time);

        public void SelectSegment(int? index) => SegmentSelected?.Invoke(this, index);

        public void Trim(VideoTrimModel trim) => TrimRequested?.Invoke(this, trim);

        public void SelectOverlay(int? index) => OverlaySelected?.Invoke(this, index);

        public void MovePart(bool fromSecondTrack, int index, bool toSecondTrack, TimeSpan at) =>
            PartMoved?.Invoke(this, new VideoPartMoveModel(fromSecondTrack, index, toSecondTrack, at));

        public void ChangeLook(int index, VideoOverlaySound sound, VideoInsetModel? inset) =>
            OverlayLookChanged?.Invoke(this, new VideoOverlayLookModel(index, sound, inset));

        public void Fade(bool onSecondTrack, int index, bool isIn, TimeSpan length) =>
            FadeRequested?.Invoke(this, new VideoFadeRequestModel(onSecondTrack, index, isIn, length));

        public void RaiseAddVideoRequested() => AddVideoRequested?.Invoke(this, EventArgs.Empty);

        public IReadOnlyList<(TimeSpan Start, TimeSpan End)> Waits { get; private set; } = [];

        /// <summary>The waits shown each time AskWaits asked, and the line it gave for the choices it was given.</summary>
        public List<(IReadOnlyList<(TimeSpan Start, TimeSpan End)> Shown, string Description)> WaitsAsked { get; } = [];

        /// <summary>What AskWaits answers.</summary>
        public VideoWaitOptionsModel? WaitAnswer { get; set; }

        public void ShowWaits(IReadOnlyList<(TimeSpan Start, TimeSpan End)> waits) => Waits = waits;

        public VideoWaitOptionsModel? AskWaits(VideoWaitOptionsModel options, Func<VideoWaitOptionsModel, string> describe)
        {
            WaitsAsked.Add((Waits, describe(WaitAnswer ?? options)));

            return WaitAnswer;
        }

        public void RaiseFindWaitsRequested() => FindWaitsRequested?.Invoke(this, EventArgs.Empty);

        public void Step(VideoStep step) => StepRequested?.Invoke(this, step);

        public void Drop(string path) => FileDropped?.Invoke(this, path);

        public void RaiseAddSoundRequested() => AddSoundRequested?.Invoke(this, EventArgs.Empty);

        public void RaiseRecordVoiceToggled() => RecordVoiceToggled?.Invoke(this, EventArgs.Empty);

        public void SelectSound(int? index) => SoundSelected?.Invoke(this, index);

        public void DragSound(VideoSoundDragModel drag) => SoundDragged?.Invoke(this, drag);

        public void ChooseVolume(double volume) => VolumeRequested?.Invoke(this, volume);

        public void RaiseAddDrawingRequested() => AddDrawingRequested?.Invoke(this, EventArgs.Empty);

        public void SelectDrawing(int? index) => DrawingSelected?.Invoke(this, index);

        public void EditDrawing(int index) => DrawingEditRequested?.Invoke(this, index);

        public void DragDrawing(VideoDrawingDragModel drag) => DrawingDragged?.Invoke(this, drag);

        public VideoMarkersModel? Markers { get; private set; }

        public void ShowMarkers(VideoMarkersModel markers) => Markers = markers;

        public void MoveMarker(bool isStart, TimeSpan time, bool isDone = true) =>
            MarkerMoved?.Invoke(this, new VideoMarkerDragModel(isStart, time, isDone));

        public void SplitAtMarker(bool isStart) => SplitAtMarkerRequested?.Invoke(this, isStart);

        public void RaiseCutShadedRequested() => CutShadedRequested?.Invoke(this, EventArgs.Empty);

        public void RaiseMarkersReset() => MarkersReset?.Invoke(this, EventArgs.Empty);

        /// <returns>True when the close was cancelled.</returns>
        public bool Close()
        {
            var args = new CancelEventArgs();
            CloseRequested?.Invoke(this, args);

            return args.Cancel;
        }

        public void ShowTitle(string title) => Title = title;

        public void ShowVideo(VideoInfoModel? video) => Video = video;

        public void ShowOverlays(IReadOnlyList<VideoOverlayModel> overlays, int? selected)
        {
            Overlays = overlays;
            SelectedOverlay = selected;
        }

        public void ShowSegments(IReadOnlyList<VideoSegmentModel> segments, int? selected)
        {
            Segments = segments;
            Selected = selected;
        }

        public void ShowGaps(IReadOnlyList<VideoGapModel> gaps) => Gaps = gaps;

        public void ShowDrawings(IReadOnlyList<VideoDrawingModel> drawings, int? selected)
        {
            Drawings = drawings;
            SelectedDrawing = selected;
        }

        public IReadOnlyList<AnnotationModel> AskDrawing(
            byte[]? frame,
            VideoInsetFrameModel? inset,
            IReadOnlyList<AnnotationModel> annotations)
        {
            DrawingsAsked.Add((frame, annotations));
            DrawingInsets.Add(inset);

            return DrawingAnswer(annotations);
        }

        public void ShowSounds(IReadOnlyList<VideoSoundModel> sounds, int? selected)
        {
            Sounds = sounds;
            SelectedSound = selected;
        }

        public void ShowPlayhead(TimeSpan time) => Playhead = time;

        public void ShowFrame(byte[]? image, VideoInsetFrameModel? inset, double darkness)
        {
            Frame = image;
            Inset = inset;
            Darkness = darkness;
        }

        public List<VideoFrameModel> PlaybackFrames { get; } = [];

        public void ShowPlaybackFrame(VideoFrameModel frame) => PlaybackFrames.Add(frame);

        public void ShowThumbnails(IReadOnlyList<VideoThumbnailModel> thumbnails) => Thumbnails = thumbnails;

        public List<string?> WaveformsShown { get; } = [];

        public void ShowWaveform(string? file, VideoWaveformModel waveform) => WaveformsShown.Add(file);

        public void ShowCommands(VideoCommandsModel commands) => Commands = commands;

        public void ShowPlaying(bool isPlaying) => IsPlaying = isPlaying;

        public TimeSpan? Recording { get; private set; }

        public void ShowRecording(TimeSpan? start) => Recording = start;

        public void ShowStatus(string status) => Status = status;

        public void ShowExporting(double? percent) => Progress.Add(percent);

        public void ShowNotice(string message) => Notice = message;

        public void ShowProblem(string message) => Problems.Add(message);

        public bool Confirm(string question)
        {
            Questions.Add(question);

            return ConfirmAnswer;
        }

        public string? AskSoundPath(string folder)
        {
            SoundAsked = folder;

            return SoundPath;
        }

        public string? AskOpenPath(string folder)
        {
            OpenAsked = folder;

            return OpenPath;
        }

        public string? AskExportPath(string suggestedFileName, string folder)
        {
            Asked.Add("where");
            ExportAsked = (suggestedFileName, folder);

            return ExportPath;
        }

        public VideoSaveChoicesModel? AskSaveOptions(
            VideoSaveDialogModel dialog,
            Func<VideoSaveChoicesModel, string> describe,
            Func<VideoSaveChoicesModel, CancellationToken, Task<string>> measure)
        {
            Asked.Add("how");
            SaveAsked = dialog;
            VideoSaveChoicesModel? answer = SaveAnswer(dialog.Choices);
            VideoSaveChoicesModel shown = answer ?? dialog.Choices;
            SaveLines.Add(describe(shown));
            SaveLines.Add(measure(shown, CancellationToken.None).GetAwaiter().GetResult());
            SaveLines.Add(describe(shown));

            return answer;
        }
    }
}
