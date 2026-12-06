using System.ComponentModel;
using CincoVertice.MyTools.Ui.VideoEditor.Interfaces;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Presenters;
using CincoVertice.MyTools.Ui.VideoEditor.Views;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.VideoEditor;

public sealed class VideoEditorPresenterTests
{
    private const string VideoPath = @"C:\Videos\trip.mp4";

    private readonly FakeView _view = new();
    private readonly FakeSource _source = new();
    private readonly ManualTime _time = new();
    private readonly VideoEditorPresenter _presenter;

    public VideoEditorPresenterTests()
    {
        _presenter = new VideoEditorPresenter(_view, _source, _time);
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
    public async Task Play_MovesThePlayheadWithTheClock_AndStopsAtTheEnd()
    {
        // Arrange
        await OpenTenSeconds();
        _view.MovePlayhead(S(8));

        // Act
        _view.RaisePlayToggled();
        _time.Advance(S(1.5));
        _view.RaisePlaybackTicked();

        // Assert
        Assert.True(_view.IsPlaying);
        Assert.Equal(S(9.5), _view.Playhead);

        _time.Advance(S(1));
        _view.RaisePlaybackTicked();
        Assert.False(_view.IsPlaying);
        Assert.Equal(S(10), _view.Playhead);

        // From the start again once at the end
        _view.RaisePlayToggled();
        Assert.Equal(S(0), _view.Playhead);
    }

    [Fact]
    public async Task Play_PlaysOnlyThePartsKept()
    {
        // Arrange: 0-3 and 7-10 kept
        await OpenTenSeconds();
        _view.MovePlayhead(S(3));
        _view.RaiseSplitRequested();
        _view.MovePlayhead(S(7));
        _view.RaiseSplitRequested();
        _view.SelectSegment(1);
        _view.RaiseDeleteRequested();
        _view.MovePlayhead(S(2));

        // Act: two seconds from 2 s
        _view.RaisePlayToggled();
        _time.Advance(S(2));
        _view.RaisePlaybackTicked();

        // Assert: 4 s plays 8 s of the file, past the part cut
        Assert.Equal(S(4), _view.Playhead);
        Assert.Equal(S(8), _source.Frames[^1]);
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
        Assert.Equal([Part(0, 4)], _source.Exported!.Value.Segments);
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

    private sealed class ManualTime : TimeProvider
    {
        private long _ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _ticks;

        public void Advance(TimeSpan time) => _ticks += time.Ticks;
    }

    private sealed class FakeSource : IVideoSource
    {
        public string? OpenProblem { get; set; }

        public bool WaitForCancel { get; set; }

        public List<TimeSpan> Frames { get; } = [];

        public (IReadOnlyList<VideoSegmentModel> Segments, string Path)? Exported { get; private set; }

        public Task<VideoInfoModel> OpenAsync(string path) =>
            OpenProblem is string problem
                ? Task.FromException<VideoInfoModel>(new VideoException(problem))
                : Task.FromResult(new VideoInfoModel(path, TimeSpan.FromSeconds(10), 640, 360, 25));

        public Task<byte[]> FrameAtAsync(TimeSpan time, int maxWidth, int maxHeight)
        {
            Frames.Add(time);

            return Task.FromResult(new byte[] { 1 });
        }

        public Task<IReadOnlyList<byte[]>> FramesAtAsync(IReadOnlyList<TimeSpan> times, int height) =>
            Task.FromResult<IReadOnlyList<byte[]>>([.. times.Select(_ => new byte[] { 2 })]);

        public Task ExportAsync(
            IReadOnlyList<VideoSegmentModel> segments,
            string path,
            IProgress<double> progress,
            CancellationToken cancellationToken)
        {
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
            Exported = (segments, path);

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

        public int? Selected { get; private set; }

        public TimeSpan Playhead { get; private set; }

        public byte[]? Frame { get; private set; }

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

        public void RaiseOpenRequested() => OpenRequested?.Invoke(this, EventArgs.Empty);

        public void RaiseSplitRequested() => SplitRequested?.Invoke(this, EventArgs.Empty);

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

        public void Step(VideoStep step) => StepRequested?.Invoke(this, step);

        public void Drop(string path) => FileDropped?.Invoke(this, path);

        /// <returns>True when the close was cancelled.</returns>
        public bool Close()
        {
            var args = new CancelEventArgs();
            CloseRequested?.Invoke(this, args);

            return args.Cancel;
        }

        public void ShowTitle(string title) => Title = title;

        public void ShowVideo(VideoInfoModel? video) => Video = video;

        public void ShowSegments(IReadOnlyList<VideoSegmentModel> segments, int? selected)
        {
            Segments = segments;
            Selected = selected;
        }

        public void ShowPlayhead(TimeSpan time) => Playhead = time;

        public void ShowFrame(byte[]? image) => Frame = image;

        public void ShowThumbnails(IReadOnlyList<VideoThumbnailModel> thumbnails) => Thumbnails = thumbnails;

        public void ShowCommands(VideoCommandsModel commands) => Commands = commands;

        public void ShowPlaying(bool isPlaying) => IsPlaying = isPlaying;

        public void ShowStatus(string status) => Status = status;

        public void ShowExporting(double? percent) => Progress.Add(percent);

        public void ShowNotice(string message) => Notice = message;

        public void ShowProblem(string message) => Problems.Add(message);

        public bool Confirm(string question)
        {
            Questions.Add(question);

            return ConfirmAnswer;
        }

        public string? AskOpenPath(string folder)
        {
            OpenAsked = folder;

            return OpenPath;
        }

        public string? AskExportPath(string suggestedFileName, string folder)
        {
            ExportAsked = (suggestedFileName, folder);

            return ExportPath;
        }
    }
}
