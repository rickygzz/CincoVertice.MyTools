using CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;
using CincoVertice.MyTools.Ui.HotkeyEditor.Models;
using CincoVertice.MyTools.Ui.HotkeyEditor.Presenters;
using CincoVertice.MyTools.Ui.HotkeyEditor.Services;
using CincoVertice.MyTools.Ui.HotkeyEditor.Views;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.HotkeyEditor;

public class HotkeyEditorPresenterTests
{
    private readonly FakeView _view = new();
    private readonly FakeStore _store = new("SnipAndEdit = Ctrl+Alt+S\n# EditZones = Ctrl+Alt+\n");
    private readonly FakePause _pause = new();
    private int _editedAsText;

    private readonly List<HotkeyActionModel> _actions =
    [
        new("SnipAndEdit", "Takes a snip", "Ctrl+Alt+S"),
        new("EditZones", "Opens the zones editor"),
        new("ShowCalculator", "Shows the calculator", "Ctrl+Alt+C"),
    ];

    private void Start() =>
        new HotkeyEditorPresenter(_view, _store, new FakeChecker(), _pause, () => _actions, () => _editedAsText++)
            .Start();

    private HotkeyRowModel Row(string action) => _view.Rows.Single(row => row.ActionName == action);

    [Fact]
    public void Rows_AreActionsThenConfigurationThenScripts_EachByName()
    {
        // Arrange
        HotkeyActionModel[] actions =
        [
            new("Zeta", "A script", Category: HotkeyCategory.Scripts),
            new("EditZones", "Opens the zones editor", Category: HotkeyCategory.Configuration),
            new("SnipAndEdit", "Takes a snip"),
            new("Alpha", "A script", Category: HotkeyCategory.Scripts),
            new("BackUpSettings", "Backs up", Category: HotkeyCategory.Configuration),
            new("CompareFiles", "Compares"),
        ];

        // Act
        IReadOnlyList<HotkeyRowModel> rows = HotkeyEditorPresenter.RowsOf(string.Empty, actions, new FakeChecker());

        // Assert
        Assert.Equal(
            ["Actions CompareFiles", "Actions SnipAndEdit", "Configuration BackUpSettings",
                "Configuration EditZones", "Scripts Alpha", "Scripts Zeta"],
            rows.Select(row => $"{row.Category} {row.ActionName}"));
    }

    [Theory]
    [InlineData("EditZones", false, HotkeyCategory.Configuration)]
    [InlineData("showhelp", false, HotkeyCategory.Configuration)]
    [InlineData("SnipAndEdit", false, HotkeyCategory.Actions)]
    [InlineData("EditZones", true, HotkeyCategory.Scripts)]
    public void Category_IsScripts_ForAScript_ElseConfiguration_ForTheSettingsActions(
        string name,
        bool isScript,
        HotkeyCategory expected)
    {
        Assert.Equal(expected, HotkeyCategories.Of(name, isScript));
    }

    [Fact]
    public void EveryAction_IsShown_WithItsShortcut_OrNone()
    {
        // Act
        Start();

        // Assert: in the names' order
        Assert.Equal(
            [
                new HotkeyRowModel("EditZones", null, null, "Opens the zones editor", null),
                new HotkeyRowModel("ShowCalculator", null, null, "Shows the calculator", "Ctrl+Alt+C"),
                new HotkeyRowModel("SnipAndEdit", null, "Ctrl+Alt+S", "Takes a snip", "Ctrl+Alt+S"),
            ],
            _view.Rows);
    }

    [Fact]
    public void Assign_WaitsForTheShortcut_WithTheHotkeysOff_ThenSavesIt()
    {
        // Arrange
        Start();

        // Act
        _view.Assign(Row("EditZones"));
        bool pausedWhileWaiting = _pause.IsPaused;
        HotkeyRowModel? waitingFor = _view.Capturing;
        _view.Press("Ctrl+Alt+Z");

        // Assert: its line, which was off, is on
        Assert.True(pausedWhileWaiting);
        Assert.Equal("EditZones", waitingFor!.ActionName);
        Assert.False(_pause.IsPaused);
        Assert.Null(_view.Capturing);
        Assert.Equal("SnipAndEdit = Ctrl+Alt+S\nEditZones = Ctrl+Alt+Z\n", _store.Text);
        Assert.Equal("Ctrl+Alt+Z", Row("EditZones").Shortcut);
        Assert.Equal("EditZones", _view.Selected!.ActionName);
        Assert.Equal("EditZones is now Ctrl+Alt+Z.", _view.Status);
    }

    [Fact]
    public void AShortcutAHotkeyCantHave_KeepsWaiting_AndEscChangesNothing()
    {
        // Arrange
        Start();
        _view.Assign(Row("ShowCalculator"));

        // Act
        _view.Press("C");

        // Assert
        Assert.Equal(("C needs a modifier. Press another, or Esc to cancel.", true), (_view.Status, _view.IsProblem));
        Assert.True(_pause.IsPaused);

        // Act
        _view.Cancel();

        // Assert
        Assert.False(_pause.IsPaused);
        Assert.Equal("Nothing changed.", _view.Status);
        Assert.Equal("SnipAndEdit = Ctrl+Alt+S\n# EditZones = Ctrl+Alt+\n", _store.Text);
    }

    [Fact]
    public void AShortcutAnotherActionHas_IsTakenFromIt_WhenTheUserSaysSo()
    {
        // Arrange
        Start();
        _view.Assign(Row("ShowCalculator"));

        // Act: written otherwise, the same keys
        _view.Press("Alt+Ctrl+s");

        // Assert
        Assert.Equal(("Alt+Ctrl+s", "SnipAndEdit"), _view.Asked);
        Assert.Equal("# SnipAndEdit = Ctrl+Alt+S\n# EditZones = Ctrl+Alt+\nShowCalculator = Alt+Ctrl+s\n", _store.Text);
        Assert.Equal("ShowCalculator is now Alt+Ctrl+s. SnipAndEdit has none now.", _view.Status);
    }

    [Fact]
    public void AShortcutAnotherActionHas_StaysWithIt_WhenTheUserSaysNo()
    {
        // Arrange
        _view.ReplaceAnswer = false;
        Start();
        _view.Assign(Row("ShowCalculator"));

        // Act
        _view.Press("Ctrl+Alt+S");

        // Assert
        Assert.Equal("SnipAndEdit = Ctrl+Alt+S\n# EditZones = Ctrl+Alt+\n", _store.Text);
        Assert.Equal("Ctrl+Alt+S stays with SnipAndEdit.", _view.Status);
        Assert.False(_pause.IsPaused);
    }

    [Fact]
    public void Remove_CommentsTheLineOut()
    {
        // Arrange
        Start();

        // Act
        _view.Remove(Row("SnipAndEdit"));

        // Assert
        Assert.Equal("# SnipAndEdit = Ctrl+Alt+S\n# EditZones = Ctrl+Alt+\n", _store.Text);
        Assert.Null(Row("SnipAndEdit").Shortcut);
        Assert.Equal("SnipAndEdit has no shortcut now: its line in hotkeys.cfg starts with #.", _view.Status);
    }

    [Fact]
    public void AChangeMadeInTheFile_ShowsWhenTheWindowComesBack_AndASaveThatFails_SaysWhy()
    {
        // Arrange
        Start();
        _store.Text = "ShowCalculator = Ctrl+Alt+K\n";

        // Act
        _view.Refresh();
        _store.Problem = "it's read-only";
        _view.Remove(Row("ShowCalculator"));

        // Assert
        Assert.Equal("Ctrl+Alt+K", Row("ShowCalculator").Shortcut);
        Assert.Null(Row("SnipAndEdit").Shortcut);
        Assert.Equal(("hotkeys.cfg can't be saved: it's read-only", true), (_view.Status, _view.IsProblem));
    }

    [Fact]
    public void EditAsText_OpensTheFile()
    {
        // Arrange
        Start();

        // Act
        _view.EditAsText();

        // Assert
        Assert.Equal(1, _editedAsText);
    }

    [Fact]
    public void Theme_FollowsWindowsUntilChosen_ThenTheChoiceIsKeptForTheNextTime()
    {
        // Arrange: Windows light, nothing chosen yet
        var settings = new FakeSettings();
        new HotkeyEditorPresenter(_view, _store, new FakeChecker(), _pause, () => _actions, () => { }, settings)
            .Start();
        bool before = _view.IsDark;

        // Act
        _view.ToggleTheme();
        var next = new FakeView();
        new HotkeyEditorPresenter(next, _store, new FakeChecker(), _pause, () => _actions, () => { }, settings)
            .Start();

        // Assert
        Assert.False(before);
        Assert.True(_view.IsDark);
        Assert.Equal(new HotkeyEditorSettingsModel(true), settings.Saved);
        Assert.True(next.IsDark);
    }

    [Fact]
    public void Theme_IsKeptInAFile_AndABrokenFileIsNoChoice()
    {
        // Arrange
        string folder = Path.Combine(Path.GetTempPath(), "HotkeyEditorSettings_" + Guid.NewGuid());
        var store = new JsonFileHotkeyEditorSettingsStore(Path.Combine(folder, "config", "hotkeyeditor.json"));

        try
        {
            // Act
            HotkeyEditorSettingsModel? none = store.Load();
            store.Save(new HotkeyEditorSettingsModel(true));
            HotkeyEditorSettingsModel? saved = store.Load();
            File.WriteAllText(store.FilePath, "{ broken");

            // Assert
            Assert.Null(none);
            Assert.Equal(new HotkeyEditorSettingsModel(true), saved);
            Assert.Null(store.Load());
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private sealed class FakeSettings : IHotkeyEditorSettingsStore
    {
        public HotkeyEditorSettingsModel? Saved { get; private set; }

        public HotkeyEditorSettingsModel? Load() => Saved;

        public void Save(HotkeyEditorSettingsModel settings) => Saved = settings;
    }

    private sealed class FakeStore(string text) : IHotkeyFileStore
    {
        public string Text { get; set; } = text;

        public string? Problem { get; set; }

        public string? Read() => Text;

        public string? Write(string text)
        {
            if (Problem is null)
            {
                Text = text;
            }

            return Problem;
        }
    }

    // Shortcuts as "Ctrl+Alt+S": a modifier and a key, in any order and case
    private sealed class FakeChecker : IShortcutChecker
    {
        public string? ProblemOf(string shortcut) =>
            shortcut.Contains('+', StringComparison.Ordinal) && !shortcut.EndsWith('+')
                ? null
                : $"{shortcut} needs a modifier.";

        public string? KeysOf(string shortcut) => ProblemOf(shortcut) is null
            ? string.Join("+", shortcut.ToUpperInvariant().Split('+').Order(StringComparer.Ordinal))
            : null;
    }

    private sealed class FakePause : IHotkeyPause
    {
        public bool IsPaused { get; private set; }

        public void Pause() => IsPaused = true;

        public void Resume() => IsPaused = false;
    }

    private sealed class FakeView : IHotkeyEditorView
    {
        public event EventHandler<HotkeyRowModel>? AssignRequested;

        public event EventHandler<HotkeyRowModel>? RemoveRequested;

        public event EventHandler<string>? ShortcutPressed;

        public event EventHandler? CaptureCancelled;

        public event EventHandler? EditAsTextRequested;

        public event EventHandler? RefreshNeeded;

        public event EventHandler? ThemeToggled;

        public bool IsDark { get; private set; }

        public void ShowTheme(bool isDark) => IsDark = isDark;

        public void ToggleTheme() => ThemeToggled?.Invoke(this, EventArgs.Empty);

        public IReadOnlyList<HotkeyRowModel> Rows { get; private set; } = [];

        public HotkeyRowModel? Selected { get; private set; }

        public HotkeyRowModel? Capturing { get; private set; }

        public string Status { get; private set; } = string.Empty;

        public bool IsProblem { get; private set; }

        public bool ReplaceAnswer { get; set; } = true;

        public (string Shortcut, string Other)? Asked { get; private set; }

        public void ShowRows(IReadOnlyList<HotkeyRowModel> rows, HotkeyRowModel? selected = null)
        {
            Rows = rows;
            Selected = selected ?? Selected;
        }

        public void ShowCapturing(HotkeyRowModel? row) => Capturing = row;

        public void ShowStatus(string text, bool isProblem = false) => (Status, IsProblem) = (text, isProblem);

        public bool AskReplace(string shortcut, string otherAction)
        {
            Asked = (shortcut, otherAction);

            return ReplaceAnswer;
        }

        public void Assign(HotkeyRowModel row) => AssignRequested?.Invoke(this, row);

        public void Remove(HotkeyRowModel row) => RemoveRequested?.Invoke(this, row);

        public void Press(string shortcut) => ShortcutPressed?.Invoke(this, shortcut);

        public void Cancel() => CaptureCancelled?.Invoke(this, EventArgs.Empty);

        public void EditAsText() => EditAsTextRequested?.Invoke(this, EventArgs.Empty);

        public void Refresh() => RefreshNeeded?.Invoke(this, EventArgs.Empty);
    }
}
