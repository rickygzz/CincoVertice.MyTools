using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Presenters;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Notes.Models;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

public sealed class FileExplorerPresenterTests : IDisposable
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "Trips"));

    private readonly FakeFileExplorerView _view = new();
    private readonly FakeFileSystem _files = new(Root);
    private readonly FakeFileOperations _operations = new();
    private readonly FakeFileClipboard _clipboard = new();
    private readonly FakeFileLauncher _launcher = new();
    private readonly FakeFolderWatcher _watcher = new();
    private readonly FakeFileExplorerSettingsStore _store = new();
    private readonly FakeFileIconThemeStore _iconThemes = new();
    private readonly string _lake;
    private readonly string _mountains;
    private readonly string _packing;
    private readonly string _plan;
    private readonly string _notes;
    private readonly string _booking;
    private readonly string _hidden;
    private FileExplorerPresenter? _presenter;

    public FileExplorerPresenterTests()
    {
        _lake = _files.AddFolder(At("Lake"));
        _mountains = _files.AddFolder(At("Mountains"));
        _files.AddFile(At("Lake", "photo 10.jpg"), [0xFF, 0xD8, 0xFF]);
        _files.AddFile(At("Lake", "photo 2.jpg"), [0xFF, 0xD8, 0xFF]);
        _packing = _files.AddFile(At("packing.txt"), "Rain jacket");
        _plan = _files.AddFile(At("plan.json"), "{ \"nights\": 2 }");
        _notes = _files.AddFile(At("notes.md"), "# Weekend\n\nBy the lake");
        _booking = _files.AddFile(At("booking.pdf"), [0x25, 0x50, 0x00, 0x46, 0x00, 0x00]);
        _hidden = _files.AddFile(At("desktop.ini"), "[.ShellClassInfo]", isHidden: true);
    }

    public void Dispose() => _presenter?.Dispose();

    [Fact]
    public async Task Start_ShowsTheStartFolder_FoldersFirst_InNaturalOrder()
    {
        await StartAsync();

        Assert.Equal(["Lake", "Mountains", "booking.pdf", "notes.md", "packing.txt", "plan.json"], _view.NamesOf(0));
        Assert.Equal(["Trips"], _view.TabTitles[0]);
        Assert.Equal("6 items", _view.Status);
        Assert.Equal([Root], _view.Roots);
        Assert.Equal([Root], _watcher.Folders);
    }

    [Fact]
    public async Task Start_BringsBackTabsAndFavorites_LeavingOutFoldersGone()
    {
        string gone = At("Gone");
        _store.Settings = new FileExplorerSettingsModel(
            [new FilePaneSettingsModel([_lake, gone, _mountains], Shown: 1)],
            Favorites: [_mountains]);

        await StartAsync();

        Assert.Equal(["Lake", "Mountains"], _view.TabTitles[0]);
        Assert.Equal(1, _view.ShownTabs[0]);
        Assert.Equal(_mountains, _view.Folders[0]?.Folder);
        Assert.Equal([_mountains], _view.Favorites);
    }

    [Fact]
    public async Task Start_WithoutSettings_OffersTheDefaultFavorites()
    {
        await StartAsync();

        Assert.Equal([Root, _lake], _view.Favorites);
    }

    [Fact]
    public async Task Open_AFolder_GoesIntoIt_AndBack_SelectsIt()
    {
        await StartAsync();

        _view.Open(0, _lake);
        await IdleAsync();

        Assert.Equal(["photo 2.jpg", "photo 10.jpg"], _view.NamesOf(0));
        Assert.Equal(new FileNavigationModel(CanGoBack: true, CanGoForward: false, CanGoUp: true), _view.Navigation);
        Assert.Equal(["Lake"], _view.TabTitles[0]);

        _view.Back();
        await IdleAsync();

        Assert.Equal(Root, _view.Folders[0]?.Folder);
        Assert.Equal([_lake], _view.Folders[0]?.Selected);
        Assert.True(_view.Navigation?.CanGoForward);

        _view.Forward();
        await IdleAsync();

        Assert.Equal(_lake, _view.Folders[0]?.Folder);
    }

    [Fact]
    public async Task Up_ShowsTheFolderAbove_WithTheOneLeftSelected()
    {
        await StartAsync();
        _view.Navigate(_mountains);
        await IdleAsync();

        _view.Up();
        await IdleAsync();

        Assert.Equal(Root, _view.Folders[0]?.Folder);
        Assert.Equal([_mountains], _view.Folders[0]?.Selected);
        Assert.Equal(_mountains, _view.Folders[0]?.Focused);
    }

    [Fact]
    public async Task Open_Files_OpensEach_AndSaysWhyOneCant()
    {
        await StartAsync();
        _launcher.Failing.Add(_booking);

        _view.Open(0, _packing, _booking, _plan);

        Assert.Equal([_packing], _launcher.Opened);
        Assert.Equal(["booking.pdf can't be opened."], _view.Errors);
    }

    [Fact]
    public async Task Open_SeveralFolders_OpensEachInATab()
    {
        await StartAsync();

        _view.Open(0, _lake, _mountains);
        await IdleAsync();

        Assert.Equal(["Trips", "Lake", "Mountains"], _view.TabTitles[0]);
        Assert.Equal(2, _view.ShownTabs[0]);
    }

    [Fact]
    public async Task Navigate_AFilesPath_ShowsItsFolder_WithItSelected()
    {
        await StartAsync();
        _view.Navigate(_lake);
        await IdleAsync();

        _view.Navigate(_plan);
        await IdleAsync();

        Assert.Equal(Root, _view.Folders[0]?.Folder);
        Assert.Equal([_plan], _view.Folders[0]?.Selected);
    }

    [Fact]
    public async Task Navigate_RelativeToTheFolderShown()
    {
        await StartAsync();

        _view.Navigate("Lake");
        await IdleAsync();
        Assert.Equal(_lake, _view.Folders[0]?.Folder);

        _view.Navigate("..\\Mountains");
        await IdleAsync();
        Assert.Equal(_mountains, _view.Folders[0]?.Folder);
    }

    [Fact]
    public async Task Navigate_ToAFolderNotThere_SaysSo_AndStays()
    {
        await StartAsync();

        _view.Navigate(At("Beach"));
        await IdleAsync();

        Assert.Equal(Root, _view.Folders[0]?.Folder);
        Assert.Equal([$"{At("Beach")} isn't there."], _view.Errors);
    }

    [Fact]
    public async Task Navigate_InNewTab_AddsATabAfterTheOneShown()
    {
        await StartAsync();

        _view.Navigate(_lake, inNewTab: true);
        await IdleAsync();

        Assert.Equal(["Trips", "Lake"], _view.TabTitles[0]);
        Assert.Equal(1, _view.ShownTabs[0]);
        Assert.Equal([_lake], _watcher.Folders);
    }

    [Fact]
    public async Task AFolderNotReadable_ShowsWhy_WithNothingInIt()
    {
        _files.Denied[_mountains] = "Access to the path is denied.";
        await StartAsync();

        _view.Navigate(_mountains);
        await IdleAsync();

        Assert.Empty(_view.NamesOf(0));
        Assert.Equal("Access to the path is denied.", _view.Folders[0]?.Error);
        Assert.Equal("Access to the path is denied.", _view.Status);
    }

    [Fact]
    public async Task TheFolderShownDeleted_ShowsTheNearestStillThere()
    {
        await StartAsync();
        _view.Navigate(_lake);
        await IdleAsync();

        _files.DeleteFolder(_lake);
        _view.Refresh();
        await IdleAsync();

        Assert.Equal(Root, _view.Folders[0]?.Folder);
        Assert.Equal(["Trips"], _view.TabTitles[0]);
        Assert.False(_view.Navigation?.CanGoForward);
    }

    [Fact]
    public async Task AChangeInTheFolder_ReadsItAgain_KeepingTheSelection()
    {
        await StartAsync();
        _view.Select(0, _plan);

        _files.AddFile(At("tickets.txt"), "Train at 08:15");
        _watcher.Change(Root);
        await UntilAsync(() => _view.NamesOf(0).Contains("tickets.txt"));

        Assert.Equal([_plan], _view.Folders[0]?.Selected);
    }

    [Fact]
    public async Task HiddenFiles_ShowOnlyWhenAsked()
    {
        await StartAsync();
        Assert.DoesNotContain("desktop.ini", _view.NamesOf(0));

        _view.ToggleHidden();
        await IdleAsync();

        Assert.Contains("desktop.ini", _view.NamesOf(0));
        Assert.True(_view.Layout?.ShowsHidden);
        Assert.True(_store.Settings?.ShowsHidden);
        Assert.Contains(_hidden, _view.Folders[0]!.Entries.Select(entry => entry.Path));
    }

    [Fact]
    public async Task FolderTree_ShownAtFirst_HiddenWhenAsked_AndKept()
    {
        await StartAsync();
        Assert.True(_view.Layout?.IsTreeShown);

        _view.ToggleTree();

        Assert.False(_view.Layout?.IsTreeShown);
        Assert.False(_store.Settings?.IsTreeShown);

        _presenter!.Dispose();
        await StartAsync();
        Assert.False(_view.Layout?.IsTreeShown);
    }

    [Fact]
    public async Task Sort_IsSavedAtOnce_ForItsTabOnly()
    {
        _store.Settings = new FileExplorerSettingsModel([new FilePaneSettingsModel([_lake, _mountains], Shown: 1)]);
        await StartAsync();

        _view.Sort(0, FileSortColumn.Size);
        _view.Sort(0, FileSortColumn.Size);

        Assert.Equal(
            [FileSortModel.Default, new FileSortModel(FileSortColumn.Size, IsDescending: true)],
            _store.Settings?.Panes[0].Sorts);
    }

    [Fact]
    public async Task Start_BringsBackEachTabsSort_AlsoAfterAFolderGone()
    {
        var byName = new FileSortModel(FileSortColumn.Name, IsDescending: true);
        _store.Settings = new FileExplorerSettingsModel(
            [
                new FilePaneSettingsModel(
                    [At("Gone"), _lake, _mountains],
                    Shown: 0,
                    [new FileSortModel(FileSortColumn.Type), byName, new FileSortModel(FileSortColumn.Size)]),
            ]);

        await StartAsync();

        Assert.Equal(byName, _view.Folders[0]?.Sort);
        Assert.Equal(["photo 10.jpg", "photo 2.jpg"], _view.NamesOf(0));

        _view.ChooseTab(0, 1);

        Assert.Equal(new FileSortModel(FileSortColumn.Size), _view.Folders[0]?.Sort);
    }

    [Fact]
    public async Task Sort_ByAColumn_ThenTheOtherWay_FoldersStayFirst()
    {
        await StartAsync();

        _view.Sort(0, FileSortColumn.Size);
        Assert.Equal(["Lake", "Mountains", "booking.pdf", "packing.txt", "plan.json", "notes.md"], _view.NamesOf(0));

        _view.Sort(0, FileSortColumn.Size);
        Assert.Equal(new FileSortModel(FileSortColumn.Size, IsDescending: true), _view.Folders[0]?.Sort);
        Assert.Equal(["Mountains", "Lake", "notes.md", "plan.json", "packing.txt", "booking.pdf"], _view.NamesOf(0));
    }

    [Fact]
    public async Task Select_ShowsHowManyAndTheirSize()
    {
        await StartAsync();

        _view.Select(0, _packing, _plan, _lake);

        Assert.Equal("6 items  |  3 selected, 26 bytes", _view.Status);
    }

    [Theory]
    [InlineData("", "A name can't be empty.")]
    [InlineData("a:b.txt", @"A name can't have any of these: \ / : * ? "" < > |")]
    [InlineData("CON.txt", "CON is a name Windows keeps for itself.")]
    [InlineData("plan.json", "There's already something named plan.json here.")]
    public async Task Rename_ToANameThatCantBe_SaysWhy(string name, string expected)
    {
        await StartAsync();

        _view.Rename(0, _packing, name);

        Assert.Equal([expected], _view.Errors);
    }

    [Fact]
    public async Task Rename_ShowsTheNewName_Selected()
    {
        await StartAsync();

        _view.Rename(0, _packing, " packing list.txt ");
        await IdleAsync();

        string renamed = At("packing list.txt");
        Assert.Contains("packing list.txt", _view.NamesOf(0));
        Assert.Equal([renamed], _view.Folders[0]?.Selected);
        Assert.Empty(_view.Errors);
    }

    [Fact]
    public async Task NewFolder_TakesTheNextFreeName_AndStartsItsRename()
    {
        _files.AddFolder(At("New folder"));
        await StartAsync();

        _view.NewFolder(0);
        await IdleAsync();

        string created = At("New folder (2)");
        Assert.Contains("New folder (2)", _view.NamesOf(0));
        Assert.Equal([created], _view.Folders[0]?.Selected);
        Assert.Equal([created], _view.Renaming);
    }

    [Fact]
    public async Task Delete_GoesToTheRecycleBin_OrForGood()
    {
        await StartAsync();

        _view.Delete(0, isPermanent: false, _packing);
        _view.Delete(0, isPermanent: true, _plan, _notes);
        _view.Delete(0, isPermanent: false);

        Assert.Equal(["Recycle packing.txt", "Delete for good plan.json, notes.md"], _operations.Done);
    }

    [Fact]
    public async Task CutAndPaste_MovesIntoTheFolderShown_AndEmptiesTheClipboard()
    {
        await StartAsync();
        _view.Cut(0, _packing);
        _view.Navigate(_lake);
        await IdleAsync();

        _view.Paste(0);
        await IdleAsync();

        Assert.Equal(["Move packing.txt -> Lake"], _operations.Done);
        Assert.Null(_clipboard.Files);
    }

    [Fact]
    public async Task CopyAndPaste_CopiesAndKeepsTheClipboard_EvenIntoItsOwnFolder()
    {
        await StartAsync();
        _view.Copy(0, _packing);

        _view.Paste(0);

        Assert.Equal(["Copy packing.txt -> Trips"], _operations.Done);
        Assert.NotNull(_clipboard.Files);
    }

    [Fact]
    public async Task CutAndPaste_IntoTheFolderItsIn_DoesNothing()
    {
        await StartAsync();
        _view.Cut(0, _packing);

        _view.Paste(0);

        Assert.Empty(_operations.Done);
    }

    [Fact]
    public async Task Paste_Cancelled_KeepsWhatWasCut()
    {
        await StartAsync();
        _view.Cut(0, _packing);
        _view.Navigate(_lake);
        await IdleAsync();
        _operations.Result = false;

        _view.Paste(0);

        Assert.True(_clipboard.Files?.IsCut);
    }

    [Fact]
    public async Task CopyPath_QuotesEachPath_OrTheFolderWhenNoneIsSelected()
    {
        await StartAsync();

        _view.CopyPath(0, _packing, _plan);
        Assert.Equal($"\"{_packing}\"{Environment.NewLine}\"{_plan}\"", _clipboard.Text);

        _view.CopyPath(0);
        Assert.Equal($"\"{Root}\"", _clipboard.Text);
    }

    [Fact]
    public async Task Drop_OnTheSameDriveMoves_WithCtrlCopies_IntoAFolderDroppedOn()
    {
        await StartAsync();

        _view.Drop(new FileDropModel(0, [_packing], _lake));
        _view.Drop(new FileDropModel(0, [_plan], _lake, IsControlDown: true));
        _view.Drop(new FileDropModel(0, [_lake], _lake));

        Assert.Equal(["Move packing.txt -> Lake", "Copy plan.json -> Lake"], _operations.Done);
    }

    [Fact]
    public async Task TwoPanes_CopyToTheOtherPane_ReadsBoth()
    {
        await StartAsync();
        _view.CopyToOtherPane(0, _packing);
        Assert.Empty(_operations.Done);

        _view.ToggleTwoPanes();
        await IdleAsync();
        _view.Navigate(_lake, pane: 1);
        await IdleAsync();
        Assert.Equal(1, _view.ActivePane);

        _view.CopyToOtherPane(0, _packing);
        _view.MoveToOtherPane(1, Path.Combine(_lake, "photo 2.jpg"));
        await IdleAsync();

        Assert.Equal(["Copy packing.txt -> Lake", "Move photo 2.jpg -> Trips"], _operations.Done);
        Assert.Equal([Root, _lake], _watcher.Folders);
        Assert.True(_store.Settings?.IsTwoPanes);
    }

    [Fact]
    public async Task TwoPanes_Off_UsesTheFirst_AndStopsWatchingTheSecond()
    {
        await StartAsync();
        _view.ToggleTwoPanes();
        _view.Activate(1);
        await IdleAsync();

        _view.ToggleTwoPanes();

        Assert.Equal(0, _view.ActivePane);
        Assert.Equal([Root], _watcher.Folders);
    }

    [Fact]
    public async Task Tabs_NewChooseAndClose_TheLastStays()
    {
        await StartAsync();
        _view.NewTab(0);
        await IdleAsync();
        _view.Navigate(_lake);
        await IdleAsync();
        Assert.Equal(["Trips", "Lake"], _view.TabTitles[0]);

        _view.ChooseTab(0, 0);
        await IdleAsync();
        Assert.Equal(Root, _view.Folders[0]?.Folder);
        Assert.Equal(0, _store.Settings?.Panes[0].Shown);

        _view.CloseTab(0, 0);
        await IdleAsync();
        Assert.Equal(["Lake"], _view.TabTitles[0]);
        Assert.Equal(_lake, _view.Folders[0]?.Folder);

        _view.CloseTab(0, 0);
        Assert.Equal(["Lake"], _view.TabTitles[0]);
        Assert.Equal([_lake], _store.Settings?.Panes[0].Tabs);
    }

    [Fact]
    public async Task NewTab_OpensAtTheRoot_NotTheFolderShown()
    {
        await StartAsync();
        _view.Navigate(_lake);
        await IdleAsync();

        _view.NewTab(0);
        await IdleAsync();

        Assert.Equal(["Lake", "Trips"], _view.TabTitles[0]);
        Assert.Equal(1, _view.ShownTabs[0]);
        Assert.Equal(Root, _view.Folders[0]?.Folder);
    }

    [Fact]
    public async Task DuplicateTab_AddsItBesideIt_SortedAsIt_AndShowsIt_AlsoWhenAnotherIsShown()
    {
        var bySize = new FileSortModel(FileSortColumn.Size, IsDescending: true);
        _store.Settings = new FileExplorerSettingsModel(
            [new FilePaneSettingsModel([_lake, _mountains], Shown: 1, [bySize, FileSortModel.Default])]);
        await StartAsync();

        _view.DuplicateTab(0, 0);
        await IdleAsync();

        Assert.Equal(["Lake", "Lake", "Mountains"], _view.TabTitles[0]);
        Assert.Equal(1, _view.ShownTabs[0]);
        Assert.Equal(_lake, _view.Folders[0]?.Folder);
        Assert.Equal(["photo 2.jpg", "photo 10.jpg"], _view.NamesOf(0).Order(StringComparer.Ordinal).Reverse());
        Assert.Equal([_lake, _lake, _mountains], _store.Settings?.Panes[0].Tabs);
        Assert.Equal([bySize, bySize, FileSortModel.Default], _store.Settings?.Panes[0].Sorts);
    }

    [Fact]
    public async Task Preview_ShowsText_InItsLanguage()
    {
        await StartAsync();
        _view.TogglePreview();

        _view.Select(0, _plan);
        await IdleAsync();

        Assert.Equal(FilePreviewKind.Text, _view.Preview?.Kind);
        Assert.Equal("{ \"nights\": 2 }", _view.Preview?.Text);
        Assert.Equal("json", _view.Preview?.Language);
        Assert.StartsWith("plan.json · 15 bytes · ", _view.Preview?.Summary);
    }

    [Fact]
    public async Task Preview_ShowsMarkdownAsAPage_PicturesAsBytes_OtherFilesAsSummary()
    {
        await StartAsync();
        _view.TogglePreview();

        _view.Select(0, _notes);
        await IdleAsync();
        Assert.Equal(FilePreviewKind.Markdown, _view.Preview?.Kind);
        Assert.NotNull(_view.Preview?.Document);

        _view.Select(0, _booking);
        await IdleAsync();
        Assert.Equal(FilePreviewKind.Summary, _view.Preview?.Kind);

        _view.Navigate(_lake);
        await IdleAsync();
        _view.Select(0, Path.Combine(_lake, "photo 2.jpg"));
        await IdleAsync();
        Assert.Equal(FilePreviewKind.Image, _view.Preview?.Kind);
        Assert.Equal([0xFF, 0xD8, 0xFF], _view.Preview?.Image);
    }

    [Fact]
    public async Task Preview_OfAFolderOrSeveral_IsASummary_AndNothingWhileHidden()
    {
        await StartAsync();
        _view.Select(0, _plan);
        await IdleAsync();
        Assert.Null(_view.Preview);

        _view.TogglePreview();
        await IdleAsync();
        Assert.StartsWith("plan.json", _view.Preview?.Summary);

        _view.Select(0, _lake);
        Assert.StartsWith("Lake · Folder · ", _view.Preview?.Summary);

        _view.Select(0, _packing, _plan);
        Assert.Equal("2 items selected · 26 bytes", _view.Preview?.Summary);

        _view.Select(0);
        Assert.Null(_view.Preview);
    }

    [Fact]
    public async Task Favorites_AddedOnce_Removed_AndKept()
    {
        await StartAsync();

        _view.AddFavorite(_mountains);
        _view.AddFavorite(_mountains.ToUpperInvariant());
        Assert.Equal([Root, _lake, _mountains], _view.Favorites);

        _view.RemoveFavorite(_lake);
        Assert.Equal([Root, _mountains], _view.Favorites);
        Assert.Equal([Root, _mountains], _store.Settings?.Favorites);
    }

    [Fact]
    public async Task ExpandFolder_GivesItsFolders_InOrder()
    {
        _files.AddFolder(At("Lake", "Day 10"));
        _files.AddFolder(At("Lake", "Day 2"));
        await StartAsync();

        _view.ExpandFolder(_lake);
        await IdleAsync();

        Assert.Equal([At("Lake", "Day 2"), At("Lake", "Day 10")], _view.Subfolders[_lake]);
    }

    [Fact]
    public async Task Theme_FollowsWindows_UntilChosen_AndClosingKeepsTheSize()
    {
        _view.IsDark = true;
        await StartAsync();
        Assert.True(_view.ShownDark);

        _view.ToggleTheme();
        Assert.False(_view.ShownDark);

        _view.Close(new FileExplorerWindowModel(1200, 700));

        Assert.False(_store.Settings?.IsDark ?? true);
        Assert.Equal(new FileExplorerWindowModel(1200, 700), _store.Settings?.Window);
        Assert.Empty(_watcher.Folders);
    }

    [Fact]
    public async Task ShowInExplorer_TheSelectedFile_OrTheFolder()
    {
        await StartAsync();

        _view.ShowInExplorer(0, _plan);
        _view.ShowInExplorer(0);

        Assert.Equal([_plan, Root], _launcher.ShownInExplorer);
    }

    [Fact]
    public async Task OpenInCode_TheSelection_OrTheFolder_AndSaysWhyItCant()
    {
        await StartAsync();

        _view.OpenInCode(0, _plan, At("Lake"));
        _view.OpenInCode(0);
        _launcher.CodeFails = true;
        _view.OpenInCode(0, _plan);

        Assert.True(_view.IsCodeAvailable);
        Assert.Equal([[_plan, At("Lake")], [Root]], _launcher.OpenedInCode);
        Assert.Equal(["Visual Studio Code can't be opened."], _view.Errors);
    }

    [Fact]
    public async Task OpenInCode_IsOfferedOnlyWhenInstalled()
    {
        _launcher.HasCode = false;

        await StartAsync();

        Assert.False(_view.IsCodeAvailable);
    }

    [Fact]
    public async Task WinMerge_ComparesTwoOrThree_OrOneToTheLeftSideChosen_WhichIsThenForgotten()
    {
        await StartAsync();
        bool isAvailable = _view.IsWinMergeAvailable;

        _view.CompareInWinMerge(_plan, _packing);
        _view.CompareInWinMerge(_plan, _packing, _notes);
        _view.CompareInWinMerge(_plan, _packing, _notes, _booking);
        _view.CompareInWinMerge(_plan);
        _view.ChooseWinMergeLeft(_plan);
        string? left = _view.WinMergeLeft;
        _view.CompareInWinMerge(_plan);
        _view.CompareInWinMerge(_notes);

        Assert.True(isAvailable);
        Assert.Equal(_plan, left);
        Assert.Equal(
            [[_plan, _packing], [_plan, _packing, _notes], [_plan], [_plan], [_plan, _notes]],
            _launcher.ComparedInWinMerge);
        Assert.Null(_view.WinMergeLeft);
    }

    [Fact]
    public async Task WinMerge_SaysWhyItCant_KeepingTheLeftSide_AndIsOfferedOnlyWhenInstalled()
    {
        _launcher.HasWinMerge = false;
        await StartAsync();
        bool isAvailable = _view.IsWinMergeAvailable;

        _view.ChooseWinMergeLeft(_plan);
        _launcher.WinMergeFails = true;
        _view.CompareInWinMerge(_notes);

        Assert.False(isAvailable);
        Assert.Equal(["WinMerge can't be opened."], _view.Errors);
        Assert.Equal(_plan, _view.WinMergeLeft);
    }

    [Fact]
    public async Task Terminal_OpensTheOneFolderChosen_ElseThePanesFolder_AndSaysWhyItCant()
    {
        await StartAsync();
        bool isAvailable = _view.IsGitBashAvailable;

        _view.OpenTerminal(FileTerminal.PowerShell, _lake);
        _view.OpenTerminal(FileTerminal.GitBash, _plan);
        _view.OpenTerminal(FileTerminal.PowerShell, _lake, _mountains);
        _view.OpenTerminal(FileTerminal.GitBash);
        _launcher.HasGitBash = false;
        _view.OpenTerminal(FileTerminal.GitBash, _lake);

        Assert.True(isAvailable);
        Assert.Equal(
            [
                (FileTerminal.PowerShell, _lake), (FileTerminal.GitBash, Root), (FileTerminal.PowerShell, Root),
                (FileTerminal.GitBash, Root),
            ],
            _launcher.OpenedTerminals);
        Assert.Equal(["Git Bash isn't installed."], _view.Errors);
    }

    [Fact]
    public async Task GitBash_IsOfferedOnlyWhenInstalled()
    {
        _launcher.HasGitBash = false;

        await StartAsync();

        Assert.False(_view.IsGitBashAvailable);
    }

    [Fact]
    public async Task Recent_ListsTheFoldersShown_LastFirst_EachOnce_KeptAndCleared()
    {
        _store.Settings = new FileExplorerSettingsModel([], RecentFolders: [_mountains]);
        await StartAsync();

        _view.Navigate(_lake);
        await IdleAsync();
        _view.Up();
        await IdleAsync();
        _view.Back();
        await IdleAsync();
        IReadOnlyList<string> shown = _view.Recent;
        IReadOnlyList<string>? kept = _store.Settings?.RecentFolders;
        _view.ClearRecent();

        Assert.Equal([_lake, Root, _mountains], shown);
        Assert.Equal(shown, kept);
        Assert.Empty(_view.Recent);
        Assert.Empty(_store.Settings?.RecentFolders ?? ["not saved"]);
    }

    [Fact]
    public async Task Recent_KeepsTheLastFifteen()
    {
        await StartAsync();

        for (int index = 0; index < FileExplorerPresenter.MaxRecent + 3; index++)
        {
            _view.Navigate(_files.AddFolder(At($"Day {index}")));
            await IdleAsync();
        }

        Assert.Equal(FileExplorerPresenter.MaxRecent, _view.Recent.Count);
        Assert.Equal(At($"Day {FileExplorerPresenter.MaxRecent + 2}"), _view.Recent[0]);
    }

    [Fact]
    public async Task TabMoved_KeepsItsPlace_AndTheTabShown()
    {
        _store.Settings = new FileExplorerSettingsModel(
            [new FilePaneSettingsModel([Root, _lake, _mountains], Shown: 1)]);
        await StartAsync();

        _view.MoveTab(0, from: 0, to: 2);

        Assert.Equal([_lake, _mountains, Root], _store.Settings?.Panes[0].Tabs);
        Assert.Equal(0, _store.Settings?.Panes[0].Shown);
    }

    [Fact]
    public async Task Zoom_StepsAsTheNotes_IsKept_AndAFileValueIsTakenToTheNearestStep()
    {
        _store.Settings = new FileExplorerSettingsModel([], Zoom: 140);
        await StartAsync();
        int? started = _view.Zoom;

        _view.ZoomBy(NoteZoomStep.In);
        int? zoomedIn = _view.Zoom;
        int? kept = _store.Settings?.Zoom;
        _view.ZoomBy(NoteZoomStep.Reset);

        Assert.Equal(150, started);
        Assert.Equal(175, zoomedIn);
        Assert.Equal(175, kept);
        Assert.Equal(100, _view.Zoom);
        Assert.Equal(100, _store.Settings?.Zoom);
    }

    [Fact]
    public async Task Icons_AreWindows_UntilMaterialIsChosen_WhichIsKept_AndReadAgainOnRefresh()
    {
        await StartAsync();
        FileIconTheme? first = _view.Icons;

        _view.ChooseIcons(FileIconStyle.Material);
        FileIconTheme? chosen = _view.Icons;
        FileIconStyle? kept = _store.Settings?.Icons;
        _view.Refresh();
        int loads = _iconThemes.Loads;
        _view.ChooseIcons(FileIconStyle.Windows);

        Assert.Null(first);
        Assert.Same(_iconThemes.Theme, chosen);
        Assert.Equal(FileIconStyle.Material, kept);
        Assert.Equal(2, loads);
        Assert.Null(_view.Icons);
        Assert.Equal(FileIconStyle.Windows, _store.Settings?.Icons);
        Assert.Empty(_view.Errors);
    }

    [Fact]
    public async Task Icons_Material_FromTheSettings_OrWindowsWithAnError_WhenTheThemeCantBeRead()
    {
        _store.Settings = new FileExplorerSettingsModel([], Icons: FileIconStyle.Material);
        await StartAsync();
        FileIconTheme? started = _view.Icons;

        _iconThemes.Theme = null;
        _view.Refresh();

        Assert.NotNull(started);
        Assert.Null(_view.Icons);
        Assert.Single(_view.Errors);
        Assert.Equal(FileIconStyle.Material, _store.Settings?.Icons);
    }

    private static string At(params string[] parts) => Path.Combine([Root, .. parts]);

    private async Task StartAsync()
    {
        _presenter = new FileExplorerPresenter(
            _view, _files, _operations, _clipboard, _launcher, _watcher, _store, [Root, _lake], Root, _iconThemes);
        _presenter.Start();
        await IdleAsync();
    }

    private Task IdleAsync() => _presenter!.WhenIdle();

    private async Task UntilAsync(Func<bool> condition)
    {
        for (int attempt = 0; attempt < 200 && !condition(); attempt++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
            await IdleAsync();
        }

        Assert.True(condition());
    }
}
