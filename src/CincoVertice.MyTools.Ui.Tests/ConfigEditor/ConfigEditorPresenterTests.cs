using System.ComponentModel;
using CincoVertice.Common.Utils.Highlighting;
using CincoVertice.MyTools.Ui.ConfigEditor.Interfaces;
using CincoVertice.MyTools.Ui.ConfigEditor.Models;
using CincoVertice.MyTools.Ui.ConfigEditor.Presenters;
using CincoVertice.MyTools.Ui.ConfigEditor.Views;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.ConfigEditor;

public class ConfigEditorPresenterTests
{
    private static readonly EditableFileModel _hotkeys = new("hotkeys.cfg", "hotkeys.cfg", EditableFileKind.Hotkeys);
    private static readonly EditableFileModel _script = new("a.mts", "a.mts", EditableFileKind.Script);

    private readonly FakeView _view = new();
    private readonly FakeCatalog _catalog = new();
    private readonly FakeStore _store = new();
    private readonly FakeLanguage _language = new();
    private readonly ConfigEditorPresenter _presenter;

    public ConfigEditorPresenterTests()
    {
        _store.Files[_hotkeys.Path] = "A = 1";
        _store.Files[_script.Path] = "x = 1";
        _presenter = new ConfigEditorPresenter(_view, _catalog, _store, _language);
    }

    [Fact]
    public void Open_ShowsTheFile_WithItsColorsAndProblems()
    {
        // Arrange
        _language.Problems = [new EditableFileProblemModel(1, "bad")];

        // Act
        _presenter.Open(_script.Path);

        // Assert
        Assert.Equal("x = 1", _view.CodeText);
        Assert.Equal(_script, _view.SelectedFile);
        Assert.Equal(EditableFileKind.Script, _language.LastKind);
        Assert.Single(_view.Spans);
        Assert.Equal("bad", Assert.Single(_view.Problems).Message);
        Assert.Equal("a.mts - " + ConfigEditorPresenter.WindowTitle, _view.Title);
        Assert.True(_view.CanSave);
    }

    [Fact]
    public void Open_WithoutAPath_ShowsTheFirst()
    {
        _presenter.Open(null);

        Assert.Equal(_hotkeys, _view.SelectedFile);
    }

    [Fact]
    public void Open_TheSameFile_KeepsItsChanges()
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "changed";

        // Act
        _presenter.Open(_script.Path);

        // Assert
        Assert.Equal("changed", _view.CodeText);
        Assert.Equal(0, _view.SaveQuestions);
    }

    [Fact]
    public void Open_AFileThatCantBeRead_ReportsIt_AndCantBeSaved()
    {
        // Arrange
        _store.ReadError = new IOException("no way");

        // Act
        _presenter.Open(_script.Path);

        // Assert
        Assert.Contains("no way", _view.Error);
        Assert.False(_view.CanSave);
        Assert.Empty(_view.Spans);

        // Act: nothing to overwrite the file with
        _store.ReadError = null;
        _view.RaiseSave();

        // Assert
        Assert.Equal("x = 1", _store.Files[_script.Path]);
    }

    [Fact]
    public void TextEdited_MarksTheTitle_UntilSaved()
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "x = 2";

        // Act
        _view.RaiseEdited();

        // Assert
        Assert.StartsWith("a.mts*", _view.Title);

        // Act
        _view.RaiseSave();

        // Assert
        Assert.Equal("x = 2", _store.Files[_script.Path]);
        Assert.StartsWith("a.mts -", _view.Title);
    }

    [Fact]
    public void TextEdited_BackToTheSavedText_IsNotModified()
    {
        // Arrange: as with undo
        _presenter.Open(_script.Path);
        _view.CodeText = "x = 2";
        _view.RaiseEdited();
        _view.CodeText = "x = 1";

        // Act
        _view.RaiseEdited();

        // Assert
        Assert.StartsWith("a.mts -", _view.Title);
    }

    [Fact]
    public void Save_KeepsHowTheFileWasWritten()
    {
        // Arrange
        _store.Formats[_script.Path] = ("\r\n", true);
        _presenter.Open(_script.Path);
        _view.CodeText = "x = 2";

        // Act
        _view.RaiseSave();

        // Assert
        Assert.Equal(("\r\n", true), _store.Formats[_script.Path]);
    }

    [Fact]
    public void Save_WhenItFails_ReportsIt_AndStaysModified()
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "x = 2";
        _store.WriteError = new UnauthorizedAccessException("denied");

        // Act
        _view.RaiseSave();
        _view.RaiseEdited();

        // Assert
        Assert.Contains("denied", _view.Error);
        Assert.StartsWith("a.mts*", _view.Title);
    }

    [Theory]
    [InlineData(true, "mine")]
    [InlineData(false, "theirs")]
    public void Save_AFileChangedElsewhere_AsksFirst(bool overwrite, string expected)
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "mine";
        _store.Files[_script.Path] = "theirs";
        _view.OverwriteAnswer = overwrite;

        // Act
        _view.RaiseSave();

        // Assert
        Assert.Equal(1, _view.OverwriteQuestions);
        Assert.Equal(expected, _store.Files[_script.Path]);
    }

    [Fact]
    public void Save_AFileWhoseNewLinesChangedElsewhere_AsksFirst()
    {
        // Arrange: the text looks the same with \n for every new line
        _presenter.Open(_script.Path);
        _view.CodeText = "mine";
        _store.Formats[_script.Path] = ("\r\n", false);

        // Act
        _view.RaiseSave();

        // Assert
        Assert.Equal(1, _view.OverwriteQuestions);
    }

    [Fact]
    public void Save_AFileRemovedElsewhere_AsksFirst_AndBringsItBack()
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "mine";
        _store.Files.Remove(_script.Path);

        // Act
        _view.RaiseSave();

        // Assert
        Assert.Equal(1, _view.OverwriteQuestions);
        Assert.Equal("mine", _store.Files[_script.Path]);
    }

    [Theory]
    [InlineData(ConfigEditorSaveChoice.Save, "changed", "A = 1")]
    [InlineData(ConfigEditorSaveChoice.Discard, "x = 1", "A = 1")]
    [InlineData(ConfigEditorSaveChoice.Cancel, "x = 1", "changed")]
    public void FileSelected_WithChanges_AsksFirst(ConfigEditorSaveChoice choice, string savedScript, string shown)
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "changed";
        _view.SaveAnswer = choice;

        // Act
        _view.RaiseFileSelected(_hotkeys);

        // Assert
        Assert.Equal(1, _view.SaveQuestions);
        Assert.Equal(savedScript, _store.Files[_script.Path]);
        Assert.Equal(shown, _view.CodeText);
        Assert.Equal(choice == ConfigEditorSaveChoice.Cancel ? _script : _hotkeys, _view.SelectedFile);
    }

    [Fact]
    public void FileSelected_WhenSavingFails_StaysOnTheFile()
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "changed";
        _view.SaveAnswer = ConfigEditorSaveChoice.Save;
        _store.WriteError = new IOException("full");

        // Act
        _view.RaiseFileSelected(_hotkeys);

        // Assert
        Assert.Equal("changed", _view.CodeText);
        Assert.Equal(_script, _view.SelectedFile);
    }

    [Theory]
    [InlineData(ConfigEditorSaveChoice.Save, false)]
    [InlineData(ConfigEditorSaveChoice.Discard, false)]
    [InlineData(ConfigEditorSaveChoice.Cancel, true)]
    public void Closing_WithChanges_AsksFirst(ConfigEditorSaveChoice choice, bool staysOpen)
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "changed";
        _view.SaveAnswer = choice;

        // Act & Assert
        Assert.Equal(staysOpen, _view.RaiseClosing());
    }

    [Fact]
    public void Closing_WithoutChanges_DoesntAsk()
    {
        // Arrange
        _presenter.Open(_script.Path);

        // Act & Assert
        Assert.False(_view.RaiseClosing());
        Assert.Equal(0, _view.SaveQuestions);
    }

    [Fact]
    public void NewScript_OpensTheNewFile()
    {
        // Arrange
        _presenter.Open(_hotkeys.Path);
        _view.NewScriptName = "b";

        // Act
        _view.RaiseNewScript();

        // Assert
        Assert.Equal("b.mts", _view.SelectedFile?.Name);
        Assert.Contains(_view.ShownFiles, file => file.Name == "b.mts");
    }

    [Fact]
    public void NewScript_WithABadName_ReportsIt_AndStays()
    {
        // Arrange
        _presenter.Open(_hotkeys.Path);
        _view.NewScriptName = "b";
        _catalog.CreateError = "bad name";

        // Act
        _view.RaiseNewScript();

        // Assert
        Assert.Equal("bad name", _view.Error);
        Assert.Equal(_hotkeys, _view.SelectedFile);
    }

    [Fact]
    public void NewScript_Cancelled_DoesntAskAboutChanges()
    {
        // Arrange
        _presenter.Open(_hotkeys.Path);
        _view.CodeText = "changed";
        _view.NewScriptName = null;

        // Act
        _view.RaiseNewScript();

        // Assert
        Assert.Equal(0, _view.SaveQuestions);
        Assert.Equal("changed", _view.CodeText);
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(1, 7)]
    public void ProblemSelected_GoesToItsLine(int index, int line)
    {
        // Arrange
        _language.Problems = [new EditableFileProblemModel(3, "a"), new EditableFileProblemModel(7, "b")];
        _presenter.Open(_script.Path);

        // Act
        _view.RaiseProblemSelected(index);

        // Assert
        Assert.Equal(line, _view.LineShown);
    }

    [Fact]
    public void ProblemSelected_OutOfRange_IsIgnored()
    {
        // Arrange
        _presenter.Open(_script.Path);

        // Act
        _view.RaiseProblemSelected(5);

        // Assert
        Assert.Null(_view.LineShown);
    }

    [Fact]
    public void Activated_AFileChangedElsewhere_ShowsTheNewText()
    {
        // Arrange
        _presenter.Open(_script.Path);
        _store.Files[_script.Path] = "theirs";

        // Act
        _view.RaiseActivated();

        // Assert
        Assert.Equal("theirs", _view.CodeText);
    }

    [Fact]
    public void Activated_WithChanges_KeepsThem()
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "mine";
        _store.Files[_script.Path] = "theirs";

        // Act
        _view.RaiseActivated();

        // Assert
        Assert.Equal("mine", _view.CodeText);
    }

    [Fact]
    public void Suggestions_ShowWhatTheLanguageOffers_AtTheCaret()
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "clip";
        _view.CaretPosition = 4;
        _language.Suggestions = new CodeSuggestionsModel(0, 4, [new("clipboard", "Module", "clipboard.")]);

        // Act
        _view.RaiseSuggest(SuggestionTrigger.Typing);

        // Assert
        Assert.Equal(
            (EditableFileKind.Script, 4, SuggestionTrigger.Typing),
            Assert.Single(_language.SuggestionRequests));
        Assert.Equal("clipboard", Assert.Single(_view.Suggestions!).Text);
    }

    [Fact]
    public void ChoosingASuggestion_WritesItInPlaceOfWhatWasTyped_AndOffersWhatComesNext()
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "x = clip";
        _view.CaretPosition = 8;
        _language.Suggestions = new CodeSuggestionsModel(4, 4, [new("clipboard", "Module", "clipboard.")]);
        _view.RaiseSuggest(SuggestionTrigger.Typing);

        // Act
        _view.RaiseChoose(0);

        // Assert: after "clipboard." its functions are asked for at once
        Assert.Equal("x = clipboard.", _view.CodeText);
        Assert.Equal(2, _language.SuggestionRequests.Count);
        Assert.Equal(14, _language.SuggestionRequests[1].Caret);
    }

    [Theory]
    [InlineData(SuggestionTrigger.NewLine, false)]
    [InlineData(SuggestionTrigger.Typing, true)]
    [InlineData(SuggestionTrigger.Asked, true)]
    public void Suggestions_OnANewLine_HaveNoneChosen_SoEnterMakesAnotherLine(
        SuggestionTrigger trigger,
        bool selectsFirst)
    {
        // Arrange
        _presenter.Open(_hotkeys.Path);
        _language.Suggestions = new CodeSuggestionsModel(0, 0, [new("ShowCalculator", "Calculator")]);

        // Act
        _view.RaiseSuggest(trigger);

        // Assert
        Assert.Equal(selectsFirst, _view.SelectsFirst);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Suggestions_OfNothing_OrOnlyWhatIsTyped_AreHidden(bool onlyTyped)
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "end";
        _view.CaretPosition = 3;
        _view.ShowSuggestions([new("old", "Keyword")], selectFirst: true);
        _language.Suggestions = onlyTyped ? new CodeSuggestionsModel(0, 3, [new("end", "Keyword")]) : null;

        // Act
        _view.RaiseSuggest(SuggestionTrigger.Asked);

        // Assert
        Assert.Null(_view.Suggestions);
    }

    [Fact]
    public void ThePointerOnAName_ShowsWhatTheLanguageSaysOfIt_OnlyWithAFileOpen()
    {
        // Arrange
        _language.Description = "ShowCalculator: Shows the calculator";
        string? none = _view.Hover(0);
        _presenter.Open(_hotkeys.Path);

        // Act
        string? shown = _view.Hover(0);

        // Assert
        Assert.Null(none);
        Assert.Equal("ShowCalculator: Shows the calculator", shown);
    }

    [Fact]
    public void Refresh_ShowsTheFilesThereAreNow_WithTheOpenOneStillSelected()
    {
        // Arrange: a script added and one removed elsewhere
        _presenter.Open(_script.Path);
        var added = new EditableFileModel("b.mts", "b.mts", EditableFileKind.Script);
        _catalog.Files.Add(added);

        // Act
        _view.RaiseRefresh();

        // Assert
        Assert.Equal([_hotkeys, _script, added], _view.ShownFiles);
        Assert.Equal(_script, _view.SelectedFile);
        Assert.Equal("x = 1", _view.CodeText);
    }

    [Fact]
    public void Refresh_KeepsTheOpenFile_WhenItIsNoLongerThere()
    {
        // Arrange
        _presenter.Open(_script.Path);
        _view.CodeText = "edited";
        _catalog.Files.Remove(_script);

        // Act
        _view.RaiseRefresh();

        // Assert: still shown, with the changes made to it
        Assert.Equal([_hotkeys], _view.ShownFiles);
        Assert.Equal(_script, _view.SelectedFile);
        Assert.Equal("edited", _view.CodeText);
    }

    [Fact]
    public void Theme_FollowsWindowsUntilChosen_ThenTheChoiceIsKeptForTheNextWindow()
    {
        // Arrange: Windows is light, nothing chosen yet
        var settings = new FakeSettings();
        var view = new FakeView();
        var presenter = new ConfigEditorPresenter(view, _catalog, _store, _language, settings);

        // Act
        bool before = view.IsDark;
        view.ToggleTheme();
        var next = new FakeView();
        _ = new ConfigEditorPresenter(next, _catalog, _store, _language, settings);

        // Assert
        Assert.NotNull(presenter);
        Assert.False(before);
        Assert.True(view.IsDark);
        Assert.Equal(new ConfigEditorSettingsModel(true), settings.Saved);
        Assert.True(next.IsDark);
    }

    [Fact]
    public void Theme_IsKeptInAFile_AndABrokenFileIsNoChoice()
    {
        // Arrange
        string folder = Path.Combine(Path.GetTempPath(), "ConfigEditorSettings_" + Guid.NewGuid());
        string path = Path.Combine(folder, "config", "configeditor.json");
        var store = new CincoVertice.MyTools.Ui.ConfigEditor.Services.JsonFileConfigEditorSettingsStore(path);

        try
        {
            // Act
            ConfigEditorSettingsModel? none = store.Load();
            store.Save(new ConfigEditorSettingsModel(false));
            ConfigEditorSettingsModel? saved = store.Load();
            File.WriteAllText(path, "{ broken");
            ConfigEditorSettingsModel? broken = store.Load();

            // Assert
            Assert.Null(none);
            Assert.Equal(new ConfigEditorSettingsModel(false), saved);
            Assert.Null(broken);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void HotkeysWindow_IsOfferedOnlyForHotkeysCfg_AndOpensWithNothingUnsaved()
    {
        // Arrange
        var view = new FakeView();
        int opened = 0;
        var presenter = new ConfigEditorPresenter(view, _catalog, _store, _language, openHotkeysWindow: () => opened++);

        // Act
        presenter.Open(_script.Path);
        bool offeredForScript = view.CanOpenHotkeysWindow;
        presenter.Open(_hotkeys.Path);
        bool offeredForHotkeys = view.CanOpenHotkeysWindow;
        view.RequestHotkeysWindow();

        // Assert
        Assert.False(offeredForScript);
        Assert.True(offeredForHotkeys);
        Assert.Equal(1, opened);
        Assert.Equal(0, view.SaveQuestions);
    }

    [Theory]
    [InlineData(ConfigEditorSaveChoice.Save, "A = 2", "A = 2", 1)]
    [InlineData(ConfigEditorSaveChoice.Discard, "A = 1", "A = 1", 1)]
    [InlineData(ConfigEditorSaveChoice.Cancel, "A = 1", "A = 2", 0)]
    public void HotkeysWindow_WithChangesHere_AsksFirst_SoItReadsTheFileAsShown(
        ConfigEditorSaveChoice choice,
        string file,
        string shown,
        int expectedOpened)
    {
        // Arrange: hotkeys.cfg is "A = 1", edited here
        var view = new FakeView();
        int opened = 0;
        var presenter = new ConfigEditorPresenter(view, _catalog, _store, _language, openHotkeysWindow: () => opened++);
        presenter.Open(_hotkeys.Path);
        view.CodeText = "A = 2";
        view.SaveAnswer = choice;

        // Act
        view.RequestHotkeysWindow();

        // Assert
        Assert.Equal(1, view.SaveQuestions);
        Assert.Equal(file, _store.Files[_hotkeys.Path]);
        Assert.Equal(shown, view.CodeText);
        Assert.Equal(expectedOpened, opened);
    }

    [Fact]
    public void HotkeysWindow_IsNotOffered_WithoutAWayToOpenIt()
    {
        _presenter.Open(_hotkeys.Path);

        Assert.False(_view.CanOpenHotkeysWindow);
    }

    private sealed class FakeSettings : IConfigEditorSettingsStore
    {
        public ConfigEditorSettingsModel? Saved { get; private set; }

        public ConfigEditorSettingsModel? Load() => Saved;

        public void Save(ConfigEditorSettingsModel settings) => Saved = settings;
    }

    private sealed class FakeView : IConfigEditorView
    {
        public event EventHandler<EditableFileModel>? FileSelected;

        public event EventHandler? TextEdited;

        public event EventHandler? SaveRequested;

        public event EventHandler? NewScriptRequested;

        public event EventHandler? RefreshFilesRequested;

        public event EventHandler<int>? ProblemSelected;

        public event EventHandler? ViewActivated;

        public event EventHandler<CancelEventArgs>? CloseRequested;

        public event EventHandler<SuggestionTrigger>? SuggestionsRequested;

        public event EventHandler<int>? SuggestionChosen;

        public event EventHandler<CodeHoverModel>? HoverRequested;

        public event EventHandler? ThemeToggled;

        public event EventHandler? HotkeysWindowRequested;

        public bool CanOpenHotkeysWindow { get; private set; }

        public void ShowCanOpenHotkeysWindow(bool canOpen) => CanOpenHotkeysWindow = canOpen;

        public void RequestHotkeysWindow() => HotkeysWindowRequested?.Invoke(this, EventArgs.Empty);

        public string? Hover(int position)
        {
            var hover = new CodeHoverModel(position);
            HoverRequested?.Invoke(this, hover);

            return hover.Text;
        }

        public string CodeText { get; set; } = string.Empty;

        public int CaretPosition { get; set; }

        public IReadOnlyList<CodeSuggestionModel>? Suggestions { get; private set; }

        public IReadOnlyList<EditableFileModel> ShownFiles { get; private set; } = [];

        public EditableFileModel? SelectedFile { get; private set; }

        public IReadOnlyList<CodeSpan> Spans { get; private set; } = [];

        public IReadOnlyList<EditableFileProblemModel> Problems { get; private set; } = [];

        public string Title { get; private set; } = string.Empty;

        public bool CanSave { get; private set; }

        public string? Error { get; private set; }

        public int? LineShown { get; private set; }

        public int SaveQuestions { get; private set; }

        public int OverwriteQuestions { get; private set; }

        public ConfigEditorSaveChoice SaveAnswer { get; set; }

        public bool OverwriteAnswer { get; set; } = true;

        public string? NewScriptName { get; set; }

        public void ShowFiles(IReadOnlyList<EditableFileModel> files, EditableFileModel? selected)
        {
            ShownFiles = files;
            SelectedFile = selected;
        }

        public void ShowCode(string text) => CodeText = text;

        public void ShowHighlights(IReadOnlyList<CodeSpan> spans) => Spans = spans;

        public void ShowProblems(IReadOnlyList<EditableFileProblemModel> problems) => Problems = problems;

        public void ShowTitle(string title) => Title = title;

        public bool IsDark { get; set; }

        public void ShowTheme(bool isDark) => IsDark = isDark;

        public void ToggleTheme() => ThemeToggled?.Invoke(this, EventArgs.Empty);

        public void ShowCanSave(bool canSave) => CanSave = canSave;

        public void ShowError(string message) => Error = message;

        public void GoToLine(int line) => LineShown = line;

        public ConfigEditorSaveChoice AskSaveChanges(string name)
        {
            SaveQuestions++;

            return SaveAnswer;
        }

        public bool AskOverwrite(string name)
        {
            OverwriteQuestions++;

            return OverwriteAnswer;
        }

        public string? AskNewScriptName() => NewScriptName;

        public void ShowSuggestions(IReadOnlyList<CodeSuggestionModel> suggestions, bool selectFirst)
        {
            Suggestions = suggestions;
            SelectsFirst = selectFirst;
        }

        public bool SelectsFirst { get; private set; }

        public void HideSuggestions() => Suggestions = null;

        public void ReplaceText(int start, int length, string text)
        {
            CodeText = CodeText[..start] + text + CodeText[(start + length)..];
            CaretPosition = start + text.Length;
        }

        public void RaiseSuggest(SuggestionTrigger trigger) => SuggestionsRequested?.Invoke(this, trigger);

        public void RaiseChoose(int index) => SuggestionChosen?.Invoke(this, index);

        public void RaiseFileSelected(EditableFileModel file) => FileSelected?.Invoke(this, file);

        public void RaiseEdited() => TextEdited?.Invoke(this, EventArgs.Empty);

        public void RaiseSave() => SaveRequested?.Invoke(this, EventArgs.Empty);

        public void RaiseNewScript() => NewScriptRequested?.Invoke(this, EventArgs.Empty);

        public void RaiseRefresh() => RefreshFilesRequested?.Invoke(this, EventArgs.Empty);

        public void RaiseProblemSelected(int index) => ProblemSelected?.Invoke(this, index);

        public void RaiseActivated() => ViewActivated?.Invoke(this, EventArgs.Empty);

        public bool RaiseClosing()
        {
            var args = new CancelEventArgs();
            CloseRequested?.Invoke(this, args);

            return args.Cancel;
        }
    }

    private sealed class FakeCatalog : IEditableFileCatalog
    {
        private readonly List<EditableFileModel> _files = [_hotkeys, _script];

        public string? CreateError { get; set; }

        public IReadOnlyList<EditableFileModel> GetFiles() => _files;

        /// <summary>The files there are now, as if changed elsewhere.</summary>
        public List<EditableFileModel> Files => _files;

        public bool TryCreateScript(string name, out EditableFileModel? file, out string error)
        {
            error = CreateError ?? string.Empty;
            file = null;

            if (CreateError is not null)
            {
                return false;
            }

            file = new EditableFileModel(name + ".mts", name + ".mts", EditableFileKind.Script);
            _files.Add(file);

            return true;
        }
    }

    private sealed class FakeStore : IEditableFileStore
    {
        public Dictionary<string, string> Files { get; } = [];

        public Dictionary<string, (string NewLine, bool HasBom)> Formats { get; } = [];

        public Exception? ReadError { get; set; }

        public Exception? WriteError { get; set; }

        public EditableFileContentModel Read(string path)
        {
            if (ReadError is not null)
            {
                throw ReadError;
            }

            if (!Files.TryGetValue(path, out string? text))
            {
                throw new FileNotFoundException(path);
            }

            (string newLine, bool hasBom) = Formats.GetValueOrDefault(path, ("\n", false));

            return new EditableFileContentModel(text, newLine, hasBom);
        }

        public void Write(string path, EditableFileContentModel content)
        {
            if (WriteError is not null)
            {
                throw WriteError;
            }

            Files[path] = content.Text;
            Formats[path] = (content.NewLine, content.HasBom);
        }
    }

    private sealed class FakeLanguage : IEditableFileLanguage
    {
        public IReadOnlyList<EditableFileProblemModel> Problems { get; set; } = [];

        public EditableFileKind? LastKind { get; private set; }

        public IReadOnlyList<CodeSpan> Highlight(EditableFileKind kind, string text)
        {
            LastKind = kind;

            return [new CodeSpan(0, 1, CodeSpanKind.Keyword)];
        }

        public IReadOnlyList<EditableFileProblemModel> Check(EditableFileKind kind, string text) => Problems;

        public string? Description { get; set; }

        public string? Describe(EditableFileKind kind, string text, int position) =>
            position < text.Length ? Description : null;

        public CodeSuggestionsModel? Suggestions { get; set; }

        public List<(EditableFileKind Kind, int Caret, SuggestionTrigger Trigger)> SuggestionRequests { get; } = [];

        public CodeSuggestionsModel? Suggest(EditableFileKind kind, string text, int caret, SuggestionTrigger trigger)
        {
            SuggestionRequests.Add((kind, caret, trigger));

            return Suggestions;
        }
    }
}
