using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Views;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

/// <summary>The notes window as lists: a tab's title, text, caret and styles, kept as the form would.</summary>
internal sealed class FakeNotesView : INotesView
{
    public event EventHandler<NoteEditModel>? TextEdited;

    public event EventHandler<int>? TabChosen;

    public event EventHandler<int>? TabCloseRequested;

    public event EventHandler? NewRequested;

    public event EventHandler? OpenRequested;

    public event EventHandler? RenameRequested;

    public event EventHandler? AutosaveDue;

    public event EventHandler? WindowActivated;

    public event EventHandler<NotesClosingModel>? WindowClosing;

    public event EventHandler<NoteFindModel>? FindChanged;

    public event EventHandler<int>? FindStepRequested;

    public event EventHandler? FindClosed;

    public event EventHandler<NoteFindModel>? SearchRequested;

    public event EventHandler<NoteSearchHitModel>? SearchHitChosen;

    public event EventHandler<NoteClickModel>? LinkClicked;

    public event EventHandler<NoteImageModel>? ImagePasted;

    public event EventHandler<NoteTabMoveModel>? TabMoved;

    public event EventHandler? ThemeToggled;

    public event EventHandler? PreviewToggled;

    public event EventHandler? PreviewOnlyToggled;

    public event EventHandler<string>? PreviewLinkClicked;

    public event EventHandler? LineNumbersToggled;

    public event EventHandler? WordWrapToggled;

    public event EventHandler<NoteExportFormat>? ExportRequested;

    public event EventHandler<NoteZoomStep>? ZoomRequested;

    public event EventHandler<string>? EmojiInserted;

    public IReadOnlyList<string>? RecentEmojis { get; private set; }

    public int? Zoom { get; private set; }

    public bool? WrapsLines { get; private set; }

    public bool? AreLineNumbersShown { get; private set; }

    public bool IsPreviewShown { get; private set; }

    public bool IsPreviewOnly { get; private set; }

    public MarkdownDocumentModel? Preview { get; private set; }

    public int PreviewsShown { get; private set; }

    public bool IsDark { get; private set; }

    /// <summary>The matches marked in each tab, and the current one; none until shown.</summary>
    public Dictionary<int, (IReadOnlyList<NoteRangeModel> Matches, int Current)> Marked { get; } = [];

    public string FindStatus { get; private set; } = string.Empty;

    public IReadOnlyList<NoteSearchHitModel> Hits { get; private set; } = [];

    public string SearchStatus { get; private set; } = string.Empty;

    public NoteRangeModel? ShownRange { get; private set; }

    public List<string> OpenedExternally { get; } = [];

    public List<string> Titles { get; } = [];

    public List<string> Texts { get; } = [];

    public List<int> Carets { get; } = [];

    public List<IReadOnlyList<NoteSpanModel>> Styles { get; } = [];

    public int Shown { get; private set; } = -1;

    public string Status { get; private set; } = string.Empty;

    public NotesWindowModel? WindowSize { get; private set; }

    public List<string> Errors { get; } = [];

    public string? OpenPath { get; set; }

    public string? NameTyped { get; set; }

    public string? ExportPath { get; set; }

    public (string Folder, string Name, NoteExportFormat Format)? ExportAsked { get; private set; }

    public bool CloseUnsaved { get; set; }

    public int CloseUnsavedAsked { get; private set; }

    public void Type(string text)
    {
        Texts[Shown] = text;
        Carets[Shown] = text.Length;
        TextEdited?.Invoke(this, new NoteEditModel(Shown, text, text.Length));
    }

    public void Choose(int tab)
    {
        Shown = tab;
        TabChosen?.Invoke(this, tab);
    }

    public void Close(int tab) => TabCloseRequested?.Invoke(this, tab);

    public void New() => NewRequested?.Invoke(this, EventArgs.Empty);

    public void Open() => OpenRequested?.Invoke(this, EventArgs.Empty);

    public void Rename() => RenameRequested?.Invoke(this, EventArgs.Empty);

    public void Tick() => AutosaveDue?.Invoke(this, EventArgs.Empty);

    public void Activate() => WindowActivated?.Invoke(this, EventArgs.Empty);

    public NotesClosingModel CloseWindow(bool isUserClosing = true)
    {
        var closing = new NotesClosingModel(new NotesWindowModel(800, 500, false), isUserClosing);
        WindowClosing?.Invoke(this, closing);

        return closing;
    }

    public void AddTab(string title, string text, int caret)
    {
        Titles.Add(title);
        Texts.Add(text);
        Carets.Add(caret);
        Styles.Add([]);
    }

    public void SelectTab(int index) => Shown = index;

    public void RemoveTab(int index)
    {
        Titles.RemoveAt(index);
        Texts.RemoveAt(index);
        Carets.RemoveAt(index);
        Styles.RemoveAt(index);
    }

    public void ShowTabTitle(int index, string title) => Titles[index] = title;

    public void SetText(int index, string text) => Texts[index] = text;

    public void ShowStyles(int index, IReadOnlyList<NoteSpanModel> spans) => Styles[index] = spans;

    public int CaretOf(int index) => Carets[index];

    public void ShowStatus(string status) => Status = status;

    public void ShowWindowSize(NotesWindowModel window) => WindowSize = window;

    public string? AskOpenPath(string folder) => OpenPath;

    public string? AskName(string name) => NameTyped;

    public string? AskExportPath(string folder, string name, NoteExportFormat format)
    {
        ExportAsked = (folder, name, format);

        return ExportPath;
    }

    public void ShowError(string message) => Errors.Add(message);

    public bool AskCloseUnsaved(string message)
    {
        CloseUnsavedAsked++;

        return CloseUnsaved;
    }

    public void Find(string query, bool matchCase = false) => FindChanged?.Invoke(this, new NoteFindModel(query, matchCase));

    public void FindStep(int direction) => FindStepRequested?.Invoke(this, direction);

    public void CloseFind() => FindClosed?.Invoke(this, EventArgs.Empty);

    public void SearchAll(string query, bool matchCase = false) =>
        SearchRequested?.Invoke(this, new NoteFindModel(query, matchCase));

    public void ChooseHit(NoteSearchHitModel hit) => SearchHitChosen?.Invoke(this, hit);

    public void CtrlClick(int tab, int index) => LinkClicked?.Invoke(this, new NoteClickModel(tab, index));

    public void PasteImage(byte[] png) => ImagePasted?.Invoke(this, new NoteImageModel(Shown, png));

    /// <summary>A tab dragged, moved here first as the form does.</summary>
    public void MoveTab(int from, int to)
    {
        void Move<T>(List<T> list)
        {
            T item = list[from];
            list.RemoveAt(from);
            list.Insert(to, item);
        }

        Move(Titles);
        Move(Texts);
        Move(Carets);
        Move(Styles);
        Shown = Shown == from ? to : Shown;
        TabMoved?.Invoke(this, new NoteTabMoveModel(from, to));
    }

    public void ToggleTheme() => ThemeToggled?.Invoke(this, EventArgs.Empty);

    public void ShowMatches(int index, IReadOnlyList<NoteRangeModel> matches, int current)
    {
        Marked[index] = (matches, current);

        if (current >= 0)
        {
            Carets[index] = matches[current].Start;
        }
    }

    public void ShowFindStatus(string status) => FindStatus = status;

    public void ShowSearchHits(IReadOnlyList<NoteSearchHitModel> hits, string status)
    {
        Hits = hits;
        SearchStatus = status;
    }

    public void ShowRange(int index, NoteRangeModel range)
    {
        ShownRange = range;
        Carets[index] = range.Start;
    }

    public void InsertText(int index, string text)
    {
        string before = Texts[index];
        int caret = Math.Min(Carets[index], before.Length);
        string after = before.Insert(caret, text);

        Texts[index] = after;
        Carets[index] = caret + text.Length;
        TextEdited?.Invoke(this, new NoteEditModel(index, after, caret + text.Length));
    }

    public void OpenExternal(string target) => OpenedExternally.Add(target);

    public void ShowTheme(bool isDark) => IsDark = isDark;

    public void TogglePreview() => PreviewToggled?.Invoke(this, EventArgs.Empty);

    public void ClickPreviewLink(string target) => PreviewLinkClicked?.Invoke(this, target);

    public void ShowPreview(bool isShown) => IsPreviewShown = isShown;

    public void TogglePreviewOnly() => PreviewOnlyToggled?.Invoke(this, EventArgs.Empty);

    public void ShowPreviewOnly(bool isOnly) => IsPreviewOnly = isOnly;

    public void ShowPreviewDocument(MarkdownDocumentModel document)
    {
        Preview = document;
        PreviewsShown++;
    }

    public void ToggleLineNumbers() => LineNumbersToggled?.Invoke(this, EventArgs.Empty);

    public void ShowLineNumbers(bool isShown) => AreLineNumbersShown = isShown;

    public void ToggleWordWrap() => WordWrapToggled?.Invoke(this, EventArgs.Empty);

    public void ShowWordWrap(bool wraps) => WrapsLines = wraps;

    public void AskZoom(NoteZoomStep step) => ZoomRequested?.Invoke(this, step);

    public void ShowZoom(int percent) => Zoom = percent;

    public void InsertEmoji(string emoji) => EmojiInserted?.Invoke(this, emoji);

    public void ShowRecentEmojis(IReadOnlyList<string> emojis) => RecentEmojis = emojis;

    public void Export(NoteExportFormat format) => ExportRequested?.Invoke(this, format);
}
