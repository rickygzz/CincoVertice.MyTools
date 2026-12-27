using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Presenters;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.FileExplorer.Views;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class FolderSizePresenterTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "Trips");
    private static readonly string Photos = Path.Combine(Root, "Photos");

    private readonly FakeView _view = new();
    private readonly FakeReader _reader = new();

    private async Task<FolderSizePresenter> StartAsync()
    {
        var presenter = new FolderSizePresenter(_view, _reader, Root);
        presenter.Start();
        await presenter.Measuring;

        return presenter;
    }

    [Fact]
    public async Task Start_ListsFoldersAndFilesTogether_TheLargestFirst()
    {
        await StartAsync();

        Assert.Equal(
            [
                new("Photos", Photos, true, 750, 0.75, 2),
                new("tickets.zip", Path.Combine(Root, "tickets.zip"), false, 200, 0.2, null),
                new("Maps", Path.Combine(Root, "Maps"), true, 50, 0.05, 1),
            ],
            _view.Rows);
        Assert.Equal("1,000 bytes in 4 files and 3 folders", _view.Status.Replace(".000", ",000"));
        Assert.Equal((Root, false), _view.Folder);
        Assert.False(_view.IsMeasuring);
    }

    [Fact]
    public async Task AFolderOpened_ShowsWhatIsInIt_ReadingNothing_AndUpSelectsIt()
    {
        // Arrange
        await StartAsync();

        // Act
        _view.Open("Photos");
        IReadOnlyList<string> inside = [.. _view.Rows.Select(row => row.Name)];
        (string, bool) folder = _view.Folder;
        _view.Up();
        _view.Up();

        // Assert
        Assert.Equal(["Old", "lake.png"], inside);
        Assert.Equal((Photos, true), folder);
        Assert.Equal((Root, false), _view.Folder);
        Assert.Equal(Photos, _view.Selected);
        Assert.Equal(1, _reader.Reads);
    }

    [Fact]
    public async Task LargestFiles_AreThoseOfAllTheFoldersInside_NamedFromTheOneShown()
    {
        await StartAsync();

        _view.ToggleLargest(true);

        Assert.Equal(
            [Path.Combine("Photos", "Old", "pier.png"), "tickets.zip", Path.Combine("Photos", "lake.png"), Path.Combine("Maps", "trail.pdf")],
            _view.Rows.Select(row => row.Name));
        Assert.Equal(0.6, _view.Rows[0].Part);
    }

    [Fact]
    public async Task Refresh_StaysInTheFolderShown_OrGoesToTheFirstWhenItIsGone()
    {
        // Arrange
        FolderSizePresenter presenter = await StartAsync();
        _view.Open("Photos");

        // Act
        _view.Refresh();
        await presenter.Measuring;
        (string, bool) kept = _view.Folder;
        _reader.HasPhotos = false;
        _view.Refresh();
        await presenter.Measuring;

        // Assert
        Assert.Equal((Photos, true), kept);
        Assert.Equal((Root, false), _view.Folder);
        Assert.Equal(3, _reader.Reads);
    }

    [Fact]
    public async Task AFileOpened_IsShownInTheExplorer_ButNotTheRowOfTheRest()
    {
        // Arrange
        FolderSizePresenter presenter = await StartAsync();
        List<string> shown = [];
        presenter.ShowRequested += (_, path) => shown.Add(path);

        // Act
        _view.Open("tickets.zip");
        _view.Open(new FolderSizeRowModel("5 smaller ones", "", false, 1, 0, null));

        // Assert
        Assert.Equal([Path.Combine(Root, "tickets.zip")], shown);
    }

    [Fact]
    public async Task Stop_ShowsWhatWasMeasured_AndSaysThereMayBeMore()
    {
        // Arrange
        _reader.WaitsForStop = true;
        var presenter = new FolderSizePresenter(_view, _reader, Root);
        presenter.Start();
        bool isMeasuring = _view.IsMeasuring;

        // Act
        _view.Stop();
        await presenter.Measuring;

        // Assert
        Assert.True(isMeasuring);
        Assert.Contains("Stopped before the end", _view.Status);
        Assert.NotEmpty(_view.Rows);
    }

    [Fact]
    public async Task AFolderThatCannotBeRead_SaysWhy()
    {
        _reader.Error = new UnauthorizedAccessException("No access.");

        await StartAsync();

        Assert.Equal("No access.", _view.Status);
        Assert.Empty(_view.Rows);
        Assert.False(_view.IsMeasuring);
    }

    [Fact]
    public async Task Dispose_StopsMeasuring_AndShowsNothingMore()
    {
        // Arrange
        _reader.WaitsForStop = true;
        var presenter = new FolderSizePresenter(_view, _reader, Root);
        presenter.Start();

        // Act
        presenter.Dispose();
        await presenter.Measuring;

        // Assert
        Assert.Empty(_view.Rows);
    }

    [Fact]
    public void Rows_PastTheMost_AreAddedUpInOne()
    {
        // Arrange
        var folder = new FolderSizeNodeModel(Root, null)
        {
            Files = [.. Enumerable.Range(0, FolderSizeRows.MaxRows + 5).Select(i => new FolderSizeFileModel($"{i}", i < 5 ? 1 : 10))],
        };
        folder.AddUp();

        // Act
        IReadOnlyList<FolderSizeRowModel> rows = FolderSizeRows.Of(folder);

        // Assert
        Assert.Equal(FolderSizeRows.MaxRows + 1, rows.Count);
        Assert.Equal(("5 smaller ones", "", 5L), (rows[^1].Name, rows[^1].Path, rows[^1].Size));
        Assert.Equal(FolderSizeRows.MaxLargestFiles, FolderSizeRows.LargestFilesOf(folder).Count);
    }

    [Fact]
    public void Status_SaysWhatIsNotCounted()
    {
        var folder = new FolderSizeNodeModel(Root, null) { IsUnread = true, OnlineOnly = 2 };
        folder.AddUp();

        Assert.Equal(
            "0 bytes in 0 files and 0 folders. Windows didn't let 1 folder be read. 2 files only online, counted as taking nothing",
            FolderSizePresenter.StatusOf(folder, isStopped: false));
    }

    private sealed class FakeReader : IFolderSizeReader
    {
        public int Reads { get; private set; }

        public bool HasPhotos { get; set; } = true;

        public bool WaitsForStop { get; set; }

        public Exception? Error { get; set; }

        public FolderSizeNodeModel Read(
            string folder, IProgress<FolderSizeProgressModel>? progress, CancellationToken cancellation)
        {
            Reads++;

            if (Error is not null)
            {
                throw Error;
            }

            if (WaitsForStop)
            {
                cancellation.WaitHandle.WaitOne(TimeSpan.FromSeconds(10));
            }

            var root = new FolderSizeNodeModel(folder, null) { Files = [new("tickets.zip", 200)] };
            var photos = new FolderSizeNodeModel("Photos", root) { Files = [new("lake.png", 150)] };
            photos.Folders = [new FolderSizeNodeModel("Old", photos) { Files = [new("pier.png", 600)] }];
            var maps = new FolderSizeNodeModel("Maps", root) { Files = [new("trail.pdf", 50)] };
            root.Folders = HasPhotos ? [maps, photos] : [maps];
            root.AddUp();

            return root;
        }
    }

    private sealed class FakeView : IFolderSizeView
    {
        public event EventHandler<FolderSizeRowModel>? RowOpened;

        public event EventHandler<FolderSizeRowModel>? RowShown;

        public event EventHandler? UpRequested;

        public event EventHandler? RefreshRequested;

        public event EventHandler? StopRequested;

        public event EventHandler<bool>? LargestFilesToggled;

        public (string Path, bool CanGoUp) Folder { get; private set; }

        public IReadOnlyList<FolderSizeRowModel> Rows { get; private set; } = [];

        public string? Selected { get; private set; }

        public bool IsMeasuring { get; private set; }

        public string Status { get; private set; } = string.Empty;

        public void ShowFolder(string path, bool canGoUp) => Folder = (path, canGoUp);

        public void ShowRows(IReadOnlyList<FolderSizeRowModel> rows, string? selected) => (Rows, Selected) = (rows, selected);

        public void ShowLargestFiles(bool isOn)
        {
        }

        public void ShowMeasuring(bool isMeasuring) => IsMeasuring = isMeasuring;

        public void ShowStatus(string text) => Status = text;

        public void Open(string name) => Open(Rows.Single(row => row.Name == name));

        public void Open(FolderSizeRowModel row) => RowOpened?.Invoke(this, row);

        public void Show(FolderSizeRowModel row) => RowShown?.Invoke(this, row);

        public void Up() => UpRequested?.Invoke(this, EventArgs.Empty);

        public void Refresh() => RefreshRequested?.Invoke(this, EventArgs.Empty);

        public void Stop() => StopRequested?.Invoke(this, EventArgs.Empty);

        public void ToggleLargest(bool isOn) => LargestFilesToggled?.Invoke(this, isOn);
    }
}
