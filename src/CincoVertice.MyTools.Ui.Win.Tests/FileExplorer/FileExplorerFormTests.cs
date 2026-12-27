using System.Drawing;
using System.Windows.Forms;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Enums;
using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Presenters;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.FileExplorer;
using CincoVertice.MyTools.Ui.Win.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.Tests.JsonEditor;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.FileExplorer;

/// <summary>The file explorer window on a folder of its own, shown out of sight, with the disk read for real.</summary>
public sealed class FileExplorerFormTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"explorer-{Guid.NewGuid():N}");
    private readonly MemorySettings _settings = new();

    public FileExplorerFormTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "Lake"));
        Directory.CreateDirectory(Path.Combine(_folder, "Mountains"));
        File.WriteAllText(Path.Combine(_folder, "packing.txt"), "Rain jacket");
        File.WriteAllText(Path.Combine(_folder, "plan.json"), "{ \"nights\": 2 }");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Shows_TheFolder_ItsTabAndAddress_AndTheFavorites()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);

            // Assert
            Assert.Equal(["Lake", "Mountains", "packing.txt", "plan.json"], form.LeftFiles.Names);
            Assert.Equal([Path.GetFileName(_folder)], form.LeftFiles.TabTitles);
            Assert.Equal(_folder, form.LeftFiles.AddressText);
            Assert.Equal("4 items", form.Status);
            Assert.Equal(["Lake"], form.FavoriteTitles);
            presenter.Dispose();
        });
    }

    [Fact]
    public void Navigate_ToAFile_ShowsItsFolder_AndItsPreview()
    {
        StaThread.Run(() =>
        {
            // Arrange
            _settings.Settings = new FileExplorerSettingsModel([], IsPreviewShown: true);
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);

            // Act
            presenter.Navigate(Path.Combine(_folder, "Lake"));
            Until(() => form.LeftFiles.AddressText.EndsWith("Lake", StringComparison.Ordinal));
            presenter.Navigate(Path.Combine(_folder, "plan.json"));
            Until(() => form.PreviewText.StartsWith("plan.json", StringComparison.Ordinal));

            // Assert
            Assert.Equal([Path.Combine(_folder, "plan.json")], form.LeftFiles.SelectedPaths);
            Assert.Contains("1 selected", form.Status, StringComparison.Ordinal);
            presenter.Dispose();
        });
    }

    [Fact]
    public void AFileAddedByAnotherProgram_Shows()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);

            // Act
            File.WriteAllText(Path.Combine(_folder, "tickets.txt"), "Train at 08:15");

            // Assert
            Until(() => form.LeftFiles.Names.Contains("tickets.txt"));
            presenter.Dispose();
        });
    }

    [Fact]
    public void TheTree_FollowsTheFolderShown()
    {
        StaThread.Run(() =>
        {
            // Arrange: hidden files shown, since the temporary folder is inside AppData, which is hidden
            _settings.Settings = new FileExplorerSettingsModel([], ShowsHidden: true);
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);
            Until(() => form.TreeSelection == _folder);

            // Act
            presenter.Navigate(Path.Combine(_folder, "Mountains"));

            // Assert
            Until(() => form.TreeSelection == Path.Combine(_folder, "Mountains"));
            presenter.Dispose();
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePathBar_GoesToAFolderDoubleClicked_WithoutItsList(bool isListShown)
    {
        StaThread.Run(() =>
        {
            // Arrange
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);
            PathBarControl bar = form.LeftFiles.PathButtons;
            string folder = Path.GetFileName(_folder);
            presenter.Navigate(Path.Combine(_folder, "Lake"));
            Until(() => bar.ShownTitles.LastOrDefault() == "Lake");
            Point middle = bar.MiddleOf(folder);
            nint place = (middle.Y << 16) | middle.X;

            // Act: as Windows sends a double click, the second before or after the first one's list is shown
            User32.PostMessage(bar.Handle, WM.WM_LBUTTONDOWN, 1, place);
            User32.PostMessage(bar.Handle, WM.WM_LBUTTONUP, 0, place);

            // Another test's window can take the focus, which closes the list before it is seen: so no longer than a second
            DateTime end = DateTime.UtcNow.AddSeconds(isListShown ? 1 : 0);
            Until(() => bar.ListShown.Count > 0 || DateTime.UtcNow >= end);

            User32.PostMessage(bar.Handle, WM.WM_LBUTTONDBLCLK, 1, place);
            User32.PostMessage(bar.Handle, WM.WM_LBUTTONUP, 0, place);
            Until(() => form.LeftFiles.AddressText == _folder);
            Task.Delay(200).Wait();
            Application.DoEvents();

            // Assert
            Assert.Equal(folder, bar.ShownTitles[^1]);
            Assert.Empty(bar.ListShown);
            presenter.Dispose();
        });
    }

    [Fact]
    public void ThePathBar_ListsTheFoldersBesideOneClicked_TheDrivesBesideTheFirst_AndFoldsWhenNarrow()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);
            PathBarControl bar = form.LeftFiles.PathButtons;
            string drive = FileCrumbs.Of(_folder)[0].Title;
            presenter.Navigate(Path.Combine(_folder, "Lake"));
            Until(() => bar.ShownTitles.LastOrDefault() == "Lake");

            // Act
            bar.ClickFolder("Lake");
            Until(() => bar.ListShown.Count > 0);
            IReadOnlyList<(string Title, bool IsTicked)> beside = bar.ListShown;
            bar.ChooseListed("Mountains");
            Until(() => form.LeftFiles.AddressText == Path.Combine(_folder, "Mountains"));
            bar.ClickFolder(drive);
            IReadOnlyList<(string Title, bool IsTicked)> drives = bar.ListShown;
            bar.CloseList();
            form.Size = form.MinimumSize;
            Application.DoEvents();

            // Assert: the path inside the temporary folder is longer than a narrow pane
            Assert.Equal([("Lake", true), ("Mountains", false)], beside);
            Assert.Contains((drive, true), drives);
            Assert.Equal("Mountains", bar.ShownTitles[^1]);
            Assert.True(bar.HasOverflow);
            Assert.True(bar.ShownTitles.Count < FileCrumbs.Of(_folder).Count);
            presenter.Dispose();
        });
    }

    [Fact]
    public void Tabs_AreNumbered_CtrlAndANumberShowsOne_ADragMovesOne_AndRecentListsTheFolders()
    {
        StaThread.Run(() =>
        {
            // Arrange
            string lake = Path.Combine(_folder, "Lake");
            string mountains = Path.Combine(_folder, "Mountains");
            _settings.Settings = new FileExplorerSettingsModel(
                [new FilePaneSettingsModel([_folder, lake, mountains], 0)]);
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);
            FilePaneControl pane = form.LeftFiles;
            IReadOnlyList<string?> numbers = pane.TabNumbers;

            // Act
            bool isTaken = form.PressWindowKeys(Keys.Control | Keys.D3);
            Until(() => pane.AddressText == mountains);
            int marked = pane.MarkedTab;
            pane.MoveTab(2, 0);
            IReadOnlyList<string> moved = pane.TabTitles;
            form.PressWindowKeys(Keys.Control | Keys.Tab);
            Until(() => pane.AddressText == _folder);
            IReadOnlyList<string>? saved = _settings.Settings?.Panes[0].Tabs;
            int shownAfterMove = pane.MarkedTab;
            presenter.Navigate(lake);
            Until(() => form.RecentTitles.Count > 0);

            // Assert
            Assert.Equal(["1", "2", "3"], numbers);
            Assert.True(isTaken);
            Assert.Equal(2, marked);
            Assert.Equal(["Mountains", Path.GetFileName(_folder), "Lake"], moved);
            Assert.Equal([mountains, _folder, lake], saved);
            Assert.Equal(1, shownAfterMove);
            Assert.Equal([lake], form.RecentTitles);
            presenter.Dispose();
        });
    }

    [Fact]
    public void TheTabMenu_DuplicatesAndClosesTheTabRightClicked_ButNotTheLast()
    {
        StaThread.Run(() =>
        {
            // Arrange
            string lake = Path.Combine(_folder, "Lake");
            string mountains = Path.Combine(_folder, "Mountains");
            File.WriteAllText(Path.Combine(mountains, "map.txt"), "North");
            _settings.Settings = new FileExplorerSettingsModel([new FilePaneSettingsModel([lake, mountains], 1)]);
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);
            FilePaneControl pane = form.LeftFiles;

            // Act
            pane.PrepareTabMenu(0).Items["DuplicateTabItem"]!.PerformClick();
            IReadOnlyList<string> duplicated = pane.TabTitles;
            int shown = pane.MarkedTab;
            pane.PrepareTabMenu(2).Items["CloseTabItem"]!.PerformClick();
            IReadOnlyList<string> closed = pane.TabTitles;
            pane.PrepareTabMenu(0).Items["CloseTabItem"]!.PerformClick();
            ToolStripItem closeLast = pane.PrepareTabMenu(0).Items["CloseTabItem"]!;

            // Assert
            Assert.Equal(["Lake", "Lake", "Mountains"], duplicated);
            Assert.Equal(1, shown);
            Assert.Equal(["Lake", "Lake"], closed);
            Assert.Equal(["Lake"], pane.TabTitles);
            Assert.False(closeLast.Enabled);
            presenter.Dispose();
        });
    }

    [Fact]
    public void TheTabMenu_CopiesThePathOfTheTabRightClicked_NotOfTheOneShown()
    {
        StaThread.Run(() =>
        {
            // Arrange
            string lake = Path.Combine(_folder, "Lake");
            _settings.Settings = new FileExplorerSettingsModel([new FilePaneSettingsModel([_folder, lake], 0)]);
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);
            List<string> copied = [];
            form.CopyPathRequested += (_, e) => copied.AddRange(e.Paths);

            // Act
            form.LeftFiles.PrepareTabMenu(1).Items["CopyTabPathItem"]!.PerformClick();

            // Assert
            Assert.Equal([lake], copied);
            Assert.Equal(_folder, form.LeftFiles.AddressText);
            presenter.Dispose();
        });
    }

    [Fact]
    public void TheTabMenu_AddsTheFolderOfTheTabRightClickedToTheFavorites_OrRemovesIt_AlsoOnceMoved()
    {
        StaThread.Run(() =>
        {
            // Arrange: Lake is a favorite already, and the first tab is shown
            string lake = Path.Combine(_folder, "Lake");
            string mountains = Path.Combine(_folder, "Mountains");
            _settings.Settings = new FileExplorerSettingsModel(
                [new FilePaneSettingsModel([_folder, lake, mountains], 0)], Favorites: [lake]);
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);
            FilePaneControl pane = form.LeftFiles;

            // Act
            IReadOnlyList<string> forLake = Offered(pane.PrepareTabMenu(1));
            IReadOnlyList<string> forMountains = Offered(pane.PrepareTabMenu(2));
            pane.TabsMenu.Items["AddTabFavoriteItem"]!.PerformClick();
            IReadOnlyList<string> added = form.FavoriteTitles;
            // A copy: the memory settings hold the presenter's own list
            IReadOnlyList<string> kept = [.. _settings.Settings?.Favorites ?? []];
            pane.MoveTab(1, 0);
            pane.PrepareTabMenu(0).Items["RemoveTabFavoriteItem"]!.PerformClick();

            // Assert
            Assert.Equal(["RemoveTabFavoriteItem"], forLake);
            Assert.Equal(["AddTabFavoriteItem"], forMountains);
            Assert.Equal(["Lake", "Mountains"], added);
            Assert.Equal([lake, mountains], kept);
            Assert.Equal(["Mountains"], form.FavoriteTitles);
            Assert.Equal(_folder, pane.AddressText);
            presenter.Dispose();
        });

        static IReadOnlyList<string> Offered(ContextMenuStrip menu) =>
        [
            .. menu.Items.Cast<ToolStripItem>()
                .Where(item => item.Available && item.Name!.EndsWith("FavoriteItem", StringComparison.Ordinal))
                .Select(item => item.Name!),
        ];
    }

    [Fact]
    public void ShiftAndTheWheel_ScrollTheListSideways_NotPastItsColumns_AndBack()
    {
        StaThread.Run(() =>
        {
            // Arrange: a pane narrower than its columns
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);
            FilePaneControl pane = form.LeftFiles;
            form.Size = form.MinimumSize;
            pane.ShowZoom(300);
            Application.DoEvents();
            int start = pane.ListLeft;

            // Act
            pane.ScrollSideways(-120);
            int once = pane.ListLeft;
            pane.ScrollSideways(-120 * 100);
            int end = pane.ListLeft;
            pane.ScrollSideways(120 * 100);

            // Assert
            Assert.True(once < start);
            Assert.True(end < once);
            Assert.InRange(end + pane.ListColumnsWidth, 1, pane.Width + 5);
            Assert.Equal(start, pane.ListLeft);
            presenter.Dispose();
        });
    }

    [Fact]
    public void ARightClickOnATab_ShowsItsMenu_WithoutShowingTheTab()
    {
        StaThread.Run(() =>
        {
            // Arrange
            string lake = Path.Combine(_folder, "Lake");
            _settings.Settings = new FileExplorerSettingsModel([new FilePaneSettingsModel([_folder, lake], 0)]);
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);
            FilePaneControl pane = form.LeftFiles;
            Rectangle tab = pane.Tabs.Items[1].Bounds;
            nint at = (tab.Left + (tab.Width / 2)) | ((tab.Top + (tab.Height / 2)) << 16);
            const int rightButton = 2;
            const uint WM_MOUSEMOVE = 0x0200;
            const uint WM_RBUTTONDOWN = 0x0204;
            const uint WM_RBUTTONUP = 0x0205;

            // Act
            _ = User32.SendMessage(pane.Tabs.Handle, WM_MOUSEMOVE, 0, at);
            _ = User32.SendMessage(pane.Tabs.Handle, WM_RBUTTONDOWN, rightButton, at);
            _ = User32.SendMessage(pane.Tabs.Handle, WM_RBUTTONUP, 0, at);
            bool isShown = pane.TabsMenu.Visible;
            pane.TabsMenu.Close();

            // Assert
            Assert.True(isShown);
            Assert.Equal(0, pane.MarkedTab);
            presenter.Dispose();
        });
    }

    [Fact]
    public void Zoom_ScalesTheListsTheTreeAndTheIcons_FromTheSavedOne_AndIsKept()
    {
        StaThread.Run(() =>
        {
            // Arrange: the window remembered 150%
            _settings.Settings = new FileExplorerSettingsModel([], Zoom: 150);
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter);
            float list = form.LeftFiles.ListFontSize;
            float tree = form.TreeFontSize;
            int icons = form.IconSize;

            // Act
            bool isTaken = form.PressWindowKeys(Keys.Control | Keys.OemMinus);
            float smaller = form.LeftFiles.ListFontSize;
            int? kept = _settings.Settings?.Zoom;
            form.ClickResetZoom();

            // Assert: from 150% to 125%, then 100%, at this monitor's scaling
            float normal = form.LeftFiles.ListFontSize;
            Assert.True(isTaken);
            Assert.Equal(normal * 1.5f, list, 0.01f);
            Assert.Equal(normal * 1.25f, smaller, 0.01f);
            Assert.Equal(form.TreeFontSize * 1.5f, tree, 0.01f);
            Assert.Equal((int)Math.Round(16f * form.DeviceDpi / 96 * 1.5f), icons);
            Assert.Equal((int)Math.Round(16f * form.DeviceDpi / 96), form.IconSize);
            Assert.Equal(125, kept);
            Assert.Equal(100, _settings.Settings?.Zoom);
            presenter.Dispose();
        });
    }

    [Fact]
    public void MaterialIcons_NameFoldersAndFiles_FromTheUsersAssociationsToo_AndAreKept()
    {
        StaThread.Run(() =>
        {
            // Arrange: the theme shipped, and the user's associations beside the folder
            string associations = Path.Combine(_folder, "fileexplorericons.json");
            var iconThemes = new JsonFileIconThemeStore(
                Path.Combine(FileExplorerWindowService.MaterialIconsFolder, "material-icons.json"),
                Path.Combine(FileExplorerWindowService.MaterialIconsFolder, "icons"),
                associations);
            Directory.CreateDirectory(Path.Combine(_folder, "src"));
            using FileExplorerForm form = Open(out FileExplorerPresenter presenter, iconThemes);
            bool windowsAlike = form.LeftFiles.IconOf("src") == form.LeftFiles.IconOf("Lake");
            int lakeFavorite = Assert.Single(form.FavoriteIcons);

            // Act
            form.ClickIcons(isMaterial: true);
            int src = form.LeftFiles.IconOf("src");
            int lake = form.LeftFiles.IconOf("Lake");
            int json = form.LeftFiles.IconOf("plan.json");
            int text = form.LeftFiles.IconOf("packing.txt");
            int favorite = Assert.Single(form.FavoriteIcons);
            FileIconStyle? kept = _settings.Settings?.Icons;
            File.WriteAllText(associations, """{ "folders": { "Lake": "src" } }""");
            bool isRefreshed = form.PressWindowKeys(Keys.F5);
            bool isAssociated = form.LeftFiles.IconOf("Lake") == form.LeftFiles.IconOf("src");
            form.ClickIcons(isMaterial: false);

            // Assert: Windows' folders are alike, the theme's by name; the tree's folders too
            Assert.True(windowsAlike);
            Assert.True(src >= 0 && lake >= 0 && json >= 0 && text >= 0);
            Assert.NotEqual(src, lake);
            Assert.NotEqual(json, text);
            Assert.Equal(lake, favorite);
            Assert.NotEqual(-1, lakeFavorite);
            Assert.Equal(FileIconStyle.Material, kept);
            Assert.True(isRefreshed);
            Assert.True(isAssociated);
            Assert.False(form.ShowsMaterialIcons);
            Assert.Equal(form.LeftFiles.IconOf("src"), form.LeftFiles.IconOf("Lake"));
            Assert.Equal(FileIconStyle.Windows, _settings.Settings?.Icons);
            presenter.Dispose();
        });
    }

    [Fact]
    public void ItemMenu_ShowsTheCommandsThatApply()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new FileExplorerForm(isWindowsDark: false);
            string lake = Path.Combine(_folder, "Lake");
            string packing = Path.Combine(_folder, "packing.txt");
            form.ShowFavorites([lake]);
            form.ShowCodeAvailable(true);
            form.ShowGitBashAvailable(true);

            // Act
            form.PrepareItemMenu([packing], areFolders: false, isFromTree: false);
            IReadOnlyList<string> file = form.ItemMenuTexts;
            form.PrepareItemMenu([packing, Path.Combine(_folder, "plan.json")], areFolders: false, isFromTree: false);
            IReadOnlyList<string> files = form.ItemMenuTexts;
            form.PrepareItemMenu([lake], areFolders: true, isFromTree: true);
            IReadOnlyList<string> favorite = form.ItemMenuTexts;
            form.PrepareItemMenu([Path.Combine(_folder, "Mountains")], areFolders: true, isFromTree: false);
            IReadOnlyList<string> folder = form.ItemMenuTexts;

            // Assert: 7-Zip's submenu where it's installed
            string[] sevenZip = ShellMenuExtension.Find("7-Zip") is null ? [] : ["&7-Zip"];
            string[] always =
                ["Cu&t", "&Copy", "Copy as &path", "Show in &Windows Explorer", .. sevenZip, "P&roperties"];
            Assert.Equal(
                ["&Open", "Open in Cod&e", .. always[..2], "Re&name", "&Delete", .. always[2..], "Show &more options"],
                file);
            Assert.DoesNotContain("Re&name", files);
            Assert.Equal(
                [
                    "&Open", "Open in new t&ab", "Open in Cod&e", "Open in Power&Shell", "Open in &Git Bash",
                    .. always[..2], "Folder si&zes...", always[2], "Remo&ve from favorites", .. always[3..], "Show &more options",
                ],
                favorite);
            Assert.Contains("Add to &favorites", folder);
            Assert.DoesNotContain("Remo&ve from favorites", folder);
        });
    }

    [Fact]
    public void WinMergeMenu_ComparesTwoOrThree_OrOneToTheLeftSide_WhenInstalled()
    {
        StaThread.Run(() =>
        {
            // Arrange
            using var form = new FileExplorerForm(isWindowsDark: false);
            string packing = Path.Combine(_folder, "packing.txt");
            string plan = Path.Combine(_folder, "plan.json");
            string lake = Path.Combine(_folder, "Lake");
            form.PrepareItemMenu([packing], areFolders: false, isFromTree: false);
            bool isHidden = !form.ItemMenuTexts.Contains("W&inMerge");
            form.ShowWinMerge(true, null);

            // Act
            form.PrepareItemMenu([packing], areFolders: false, isFromTree: false);
            IReadOnlyList<string> one = form.WinMergeTexts;
            bool isShown = form.ItemMenuTexts.Contains("W&inMerge");
            form.PrepareItemMenu([packing, plan], areFolders: false, isFromTree: false);
            IReadOnlyList<string> two = form.WinMergeTexts;
            string mountains = Path.Combine(_folder, "Mountains");
            form.PrepareItemMenu([packing, plan, lake, mountains], areFolders: false, isFromTree: false);
            bool isHiddenForFour = !form.ItemMenuTexts.Contains("W&inMerge");
            form.ShowWinMerge(true, Path.Combine(_folder, "Trips & notes"));
            form.PrepareItemMenu([plan], areFolders: false, isFromTree: false);
            IReadOnlyList<string> toLeft = form.WinMergeTexts;

            // Assert
            Assert.True(isHidden);
            Assert.True(isShown);
            Assert.Equal(["&Compare...", "Select &left side"], one);
            Assert.Equal(["&Compare"], two);
            Assert.True(isHiddenForFour);
            Assert.Equal(["&Compare to Trips && notes", "Re-select &left side"], toLeft);
        });
    }

    [Fact]
    public void SevenZipMenu_IsSevenZipsOwn_ForTheFilesOfTheMenu()
    {
        Assert.SkipUnless(ShellMenuExtension.Find("7-Zip") is not null, "7-Zip isn't installed.");

        StaThread.Run(() =>
        {
            // Arrange
            using var form = new FileExplorerForm(isWindowsDark: false);
            form.ShowTheme(true);
            form.PrepareItemMenu([Path.Combine(_folder, "Lake")], areFolders: true, isFromTree: false);

            // Act
            IReadOnlyList<string> folder = form.OpenSevenZipMenu();
            Color dark = form.SevenZipTextColor;
            form.PrepareItemMenu([Path.Combine(_folder, "packing.txt")], areFolders: false, isFromTree: false);
            IReadOnlyList<string> file = form.OpenSevenZipMenu();

            // Assert: in the language 7-Zip is set to, but its archives are named after the files
            Assert.Contains(folder, text => text.Contains("\"Lake.7z\"", StringComparison.Ordinal));
            Assert.Contains(file, text => text.Contains("\"packing.7z\"", StringComparison.Ordinal));
            Assert.DoesNotContain(file, text => text.Contains("Lake", StringComparison.Ordinal));
            Assert.Equal(DarkColorTable.Text, dark);
        });
    }

    private FileExplorerForm Open(out FileExplorerPresenter presenter, IFileIconThemeStore? iconThemes = null)
    {
        // The UI thread's, as in the app: the presenter's readings come back to the window's thread
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        var form = new FileExplorerForm(isWindowsDark: false)
        {
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-5000, 100),
        };
        form.Show();
        presenter = new FileExplorerPresenter(
            form,
            new DiskFileSystem(),
            new NoOperations(),
            new NoClipboard(),
            new NoLauncher(),
            new DiskFolderWatcher(),
            _settings,
            [Path.Combine(_folder, "Lake")],
            _folder,
            iconThemes);
        presenter.Start();
        Until(() => form.LeftFiles.Names.Count > 0);

        return form;
    }

    // Lets the window's messages and the presenter's readings come, for up to five seconds. DoEvents takes the
    // thread's context away when it returns, and the presenter's next reading would then end on another thread.
    private static void Until(Func<bool> condition)
    {
        SynchronizationContext? context = SynchronizationContext.Current;
        DateTime end = DateTime.UtcNow.AddSeconds(5);

        while (!condition() && DateTime.UtcNow < end)
        {
            Application.DoEvents();
            SynchronizationContext.SetSynchronizationContext(context);
            Thread.Sleep(10);
        }

        Assert.True(condition());
    }

    private sealed class MemorySettings : IFileExplorerSettingsStore
    {
        public FileExplorerSettingsModel? Settings { get; set; }

        public FileExplorerSettingsModel? Load() => Settings;

        public void Save(FileExplorerSettingsModel settings) => Settings = settings;
    }

    private sealed class NoOperations : IFileOperations
    {
        public bool Copy(IReadOnlyList<string> paths, string folder) => false;

        public bool Move(IReadOnlyList<string> paths, string folder) => false;

        public bool Delete(IReadOnlyList<string> paths, bool permanently) => false;
    }

    private sealed class NoClipboard : IFileClipboard
    {
        public void PutFiles(IReadOnlyList<string> paths, bool isCut)
        {
        }

        public FileClipboardModel? ReadFiles() => null;

        public void PutText(string text)
        {
        }

        public void Clear()
        {
        }
    }

    private sealed class NoLauncher : IFileLauncher
    {
        public bool HasCode => true;

        public bool HasWinMerge => true;

        public bool HasGitBash => true;

        public void OpenTerminal(FileTerminal terminal, string folder)
        {
        }

        public void CompareInWinMerge(IReadOnlyList<string> paths)
        {
        }

        public void OpenInCode(IReadOnlyList<string> paths)
        {
        }

        public void Open(string path)
        {
        }

        public void ShowInExplorer(string folder, string? selected = null)
        {
        }
    }
}
