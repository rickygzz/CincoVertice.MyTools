using System.Drawing;
using System.Text;
using System.Windows.Forms;
using CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;
using CincoVertice.MyTools.Ui.HotkeyEditor.Models;
using CincoVertice.MyTools.Ui.HotkeyEditor.Presenters;
using CincoVertice.MyTools.Ui.Win.HotkeyEditor;
using CincoVertice.MyTools.Ui.Win.HotkeyEditor.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;
using CincoVertice.MyTools.Ui.Win.Shell.Services.Config;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.HotkeyEditor;

public sealed class HotkeyEditorFormTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "HotkeyEditorFormTests_" + Guid.NewGuid());

    public HotkeyEditorFormTests()
    {
        Directory.CreateDirectory(_folder);
    }

    private string FilePath => Path.Combine(_folder, "hotkeys.cfg");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Theory]
    [InlineData(Keys.Control | Keys.Alt | Keys.S, false, "Ctrl+Alt+S")]
    [InlineData(Keys.Control | Keys.Shift | Keys.D1, false, "Ctrl+Shift+1")]
    [InlineData(Keys.Control | Keys.E, true, "Ctrl+Win+E")]
    [InlineData(Keys.F5, false, "F5")]
    [InlineData(Keys.Alt | Keys.Space, false, "Alt+SPACE")]
    [InlineData(Keys.Control | Keys.ControlKey, false, null)]
    [InlineData(Keys.Alt | Keys.Menu, false, null)]
    public void AKeyPressed_IsTheShortcutAsTheFileWritesIt_AndAModifierAloneIsNoneYet(
        Keys keys,
        bool isWinDown,
        string? expected)
    {
        // Act / Assert
        Assert.Equal(expected, ShortcutCapture.TextOf(keys, isWinDown));
    }

    [Fact]
    public void TheChecker_ReadsShortcutsAsTheHotkeysDo()
    {
        // Arrange
        var checker = new HotkeyShortcutChecker();

        // Act / Assert
        Assert.Null(checker.ProblemOf("Ctrl+Alt+S"));
        Assert.NotNull(checker.ProblemOf("S"));
        Assert.NotNull(checker.ProblemOf("Ctrl+Alt+"));
        Assert.Equal(checker.KeysOf("Ctrl+Alt+S"), checker.KeysOf("alt+ctrl+s"));
        Assert.NotEqual(checker.KeysOf("Ctrl+Alt+S"), checker.KeysOf("Ctrl+Shift+S"));
        Assert.Null(checker.KeysOf("S"));
    }

    [Fact]
    public void TheFile_IsMadeWithTheDefaultsWhenThereIsNone_AndSavedWithItsByteOrderMark()
    {
        // Arrange
        var store = new HotkeyFileStore(
            new HotkeyConfigService(FilePath),
            () => [new FixedAction("SnipAndEdit", "Ctrl+Alt+S")]);

        // Act
        string made = store.Read()!;
        File.WriteAllText(FilePath, "SnipAndEdit = Ctrl+Alt+S\n", new UTF8Encoding(true));
        string? problem = store.Write("# SnipAndEdit = Ctrl+Alt+S\n");

        // Assert
        Assert.Contains("SnipAndEdit = Ctrl+Alt+S", made);
        Assert.Null(problem);
        Assert.Equal([0xEF, 0xBB, 0xBF], File.ReadAllBytes(FilePath)[..3]);
        Assert.Equal("# SnipAndEdit = Ctrl+Alt+S\n", store.Read());
    }

    [Fact]
    public void PressingAShortcut_InTheWindow_SavesIt_WithTheHotkeysOffMeanwhile()
    {
        // Arrange: the real file and checker
        File.WriteAllText(FilePath, "# Comment of mine\nSnipAndEdit = Ctrl+Alt+S\n# EditZones = Ctrl+Alt+\n");
        var pause = new CountingPause();
        using var form = new HotkeyEditorForm
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-3000, 100),
        };
        new HotkeyEditorPresenter(
            form,
            new HotkeyFileStore(new HotkeyConfigService(FilePath), () => []),
            new HotkeyShortcutChecker(),
            pause,
            () => [new HotkeyActionModel("EditZones", "Opens the zones editor"), new("SnipAndEdit", "Takes a snip")],
            () => { }).Start();
        form.Show();

        // Assert: EditZones has none, shown as none
        Assert.Equal(["EditZones none", "SnipAndEdit Ctrl+Alt+S"], Rows(form));

        // Act: Enter on EditZones waits; a modifier alone isn't a shortcut yet
        form.List.Items[0].Selected = true;
        form.PressInList(Keys.Enter);
        string? waiting = form.CaptureText;
        bool tookControl = form.Press(Keys.Control | Keys.ControlKey);
        form.Press(Keys.Control | Keys.Alt | Keys.Z);

        // Assert
        Assert.StartsWith("Press the shortcut for EditZones", waiting);
        Assert.True(tookControl);
        Assert.Equal((1, 1), (pause.Paused, pause.Resumed));
        Assert.Null(form.CaptureText);
        Assert.Equal(
            "# Comment of mine\nSnipAndEdit = Ctrl+Alt+S\nEditZones = Ctrl+Alt+Z\n",
            File.ReadAllText(FilePath));
        Assert.Equal(["EditZones Ctrl+Alt+Z", "SnipAndEdit Ctrl+Alt+S"], Rows(form));
        Assert.Equal("EditZones is now Ctrl+Alt+Z.", form.StatusText);

        // Act: Delete removes SnipAndEdit's
        form.List.Items[1].Selected = true;
        form.PressInList(Keys.Delete);

        // Assert
        Assert.Equal(
            "# Comment of mine\n# SnipAndEdit = Ctrl+Alt+S\nEditZones = Ctrl+Alt+Z\n",
            File.ReadAllText(FilePath));
        Assert.Equal("SnipAndEdit none", Rows(form)[1]);
    }

    [Fact]
    public void TheWindow_ShowsThreeLists_ActionsConfigurationAndScripts_EachWithItsCount()
    {
        // Arrange
        File.WriteAllText(FilePath, "SnipAndEdit = Ctrl+Alt+S\n");
        using var form = new HotkeyEditorForm
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-3000, 100),
        };
        new HotkeyEditorPresenter(
            form,
            new HotkeyFileStore(new HotkeyConfigService(FilePath), () => []),
            new HotkeyShortcutChecker(),
            new CountingPause(),
            () =>
            [
                new HotkeyActionModel("MyScript", "Runs it", Category: HotkeyCategory.Scripts),
                new("EditZones", "Opens the zones editor", Category: HotkeyCategory.Configuration),
                new("SnipAndEdit", "Takes a snip"),
                new("CompareFiles", "Compares files"),
            ],
            () => { }).Start();

        // Act
        form.Show();

        // Assert
        Assert.Equal(
            ["Actions (2, 1 with a shortcut)", "Configuration (1, 0 with a shortcut)",
                "Scripts (1, 0 with a shortcut)"],
            form.List.Groups.Cast<ListViewGroup>().Select(group => group.Header));
        Assert.Equal(
            ["Actions: CompareFiles SnipAndEdit", "Configuration: EditZones", "Scripts: MyScript"],
            form.List.Groups.Cast<ListViewGroup>().Select(group =>
                $"{group.Header![..group.Header!.IndexOf(' ')]}: "
                + string.Join(' ', group.Items.Cast<ListViewItem>().Select(item => item.Text))));
    }

    private static List<string> Rows(HotkeyEditorForm form) =>
        [.. form.List.Items.Cast<ListViewItem>().Select(item => $"{item.Text} {item.SubItems[1].Text}")];

    private sealed class CountingPause : IHotkeyPause
    {
        public int Paused { get; private set; }

        public int Resumed { get; private set; }

        public void Pause() => Paused++;

        public void Resume() => Resumed++;
    }

    private sealed class FixedAction(string name, string? shortcut) : IAppAction
    {
        public string Name => name;

        public string? DefaultShortcut => shortcut;

        public Task ExecuteAsync() => Task.CompletedTask;
    }
}
