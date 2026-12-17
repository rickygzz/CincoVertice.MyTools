using System.Text;
using CincoVertice.MyTools.Ui.Diff.Models;
using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Notes.Interfaces;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;
using CincoVertice.MyTools.Ui.Notes.Views;
using CincoVertice.MyTools.Ui.Snipping.Services;

namespace CincoVertice.MyTools.Ui.Notes.Presenters;

/// <summary>
///     The notes window: each tab a file, written a moment after each change (<see cref="INotesView.AutosaveDue" />),
///     so nothing is ever saved by hand, and the tabs open again next time as they were left.
/// </summary>
public sealed class NotesPresenter
{
    /// <summary>Notes opened when there's no session to restore, the newest first.</summary>
    public const int MaxNotesOpenedAtFirst = 10;

    /// <summary>The folder beside a note where pictures pasted into it go.</summary>
    public const string ImagesFolder = "images";

    private readonly INotesView _view;
    private readonly INoteFiles _files;
    private readonly INotesSettingsStore _settings;
    private readonly string _folder;
    private readonly List<NoteTab> _tabs = [];

    private readonly TimeProvider _time;
    private readonly INotePdfWriter? _pdf;

    private int _shown;
    private NotesWindowModel? _window;

    // Dark or light once chosen here; null follows Windows
    private bool? _isDark;

    private bool _isPreviewShown;
    private bool _isPreviewOnly;
    private bool _showLineNumbers = true;
    private bool _wrapsLines = true;
    private int _zoom = NoteZoom.Default;

    // The emoji inserted last, most recent first, at most EmojiCatalog.MaxRecent
    private readonly List<string> _recentEmojis = [];

    // The pictures the preview showed, by file, with when each was written, so typing doesn't read them again
    private readonly Dictionary<string, (DateTime Written, byte[] Bytes)> _pictures = new(StringComparer.OrdinalIgnoreCase);

    // What the find bar looks for in the note shown; null while it's closed
    private NoteFindModel? _find;

    public NotesPresenter(
        INotesView view,
        INoteFiles files,
        INotesSettingsStore settings,
        string folder,
        TimeProvider? time = null,
        INotePdfWriter? pdf = null)
    {
        _view = view;
        _files = files;
        _settings = settings;
        _folder = Path.GetFullPath(folder);
        _time = time ?? TimeProvider.System;
        _pdf = pdf;

        _view.TextEdited += OnTextEdited;
        _view.TabChosen += OnTabChosen;
        _view.TabCloseRequested += OnTabCloseRequested;
        _view.NewRequested += (_, _) => OnNewRequested();
        _view.OpenRequested += (_, _) => OnOpenRequested();
        _view.RenameRequested += (_, _) => OnRenameRequested();
        _view.AutosaveDue += (_, _) => SaveAll();
        _view.WindowActivated += (_, _) => OnWindowActivated();
        _view.WindowClosing += OnClosing;
        _view.FindChanged += OnFindChanged;
        _view.FindStepRequested += OnFindStepRequested;
        _view.FindClosed += (_, _) => OnFindClosed();
        _view.SearchRequested += OnSearchRequested;
        _view.SearchHitChosen += OnSearchHitChosen;
        _view.LinkClicked += OnLinkClicked;
        _view.ImagePasted += OnImagePasted;
        _view.TabMoved += OnTabMoved;
        _view.ThemeToggled += (_, _) => OnThemeToggled();
        _view.PreviewToggled += (_, _) => OnPreviewToggled();
        _view.PreviewOnlyToggled += (_, _) => OnPreviewOnlyToggled();
        _view.PreviewLinkClicked += OnPreviewLinkClicked;
        _view.LineNumbersToggled += (_, _) => OnLineNumbersToggled();
        _view.WordWrapToggled += (_, _) => OnWordWrapToggled();
        _view.ZoomRequested += (_, step) => OnZoomRequested(step);
        _view.EmojiInserted += (_, emoji) => OnEmojiInserted(emoji);
        _view.ExportRequested += OnExportRequested;
    }

    /// <summary>Opens the tabs left last time, else the newest notes, else a new one.</summary>
    public void Start()
    {
        NotesSettingsModel? settings = _settings.Load();
        _window = settings?.Window;

        if (_window is not null)
        {
            _view.ShowWindowSize(_window);
        }

        _isDark = settings?.IsDark;

        if (_isDark is bool isDark)
        {
            _view.ShowTheme(isDark);
        }

        _showLineNumbers = settings?.ShowLineNumbers ?? true;
        _view.ShowLineNumbers(_showLineNumbers);
        _wrapsLines = settings?.WrapsLines ?? true;
        _view.ShowWordWrap(_wrapsLines);
        _recentEmojis.AddRange((settings?.RecentEmojis ?? []).Distinct().Take(EmojiCatalog.MaxRecent));
        _view.ShowRecentEmojis([.. _recentEmojis]);
        _zoom = NoteZoom.Valid(settings?.Zoom ?? NoteZoom.Default);

        if (_zoom != NoteZoom.Default)
        {
            _view.ShowZoom(_zoom);
        }

        _isPreviewShown = settings?.IsPreviewShown ?? false;

        if (_isPreviewShown)
        {
            _view.ShowPreview(true);
            _isPreviewOnly = settings?.IsPreviewOnly ?? false;
            _view.ShowPreviewOnly(_isPreviewOnly);
        }

        int shown = 0;

        if (settings is not null)
        {
            for (int index = 0; index < settings.Tabs.Count; index++)
            {
                NoteTabSettingsModel saved = settings.Tabs[index];

                if (index == settings.Shown)
                {
                    shown = _tabs.Count;
                }

                TryOpen(saved.Path, saved.Caret);
            }
        }

        if (_tabs.Count == 0)
        {
            foreach (string path in _files.NotesIn(_folder).Take(MaxNotesOpenedAtFirst))
            {
                TryOpen(path, 0);
            }
        }

        if (_tabs.Count == 0)
        {
            AddNew();
        }

        Show(Math.Clamp(shown, 0, _tabs.Count - 1));
    }

    private void OnTextEdited(object? sender, NoteEditModel edit)
    {
        if (edit.Tab < 0 || edit.Tab >= _tabs.Count)
        {
            return;
        }

        NoteTab tab = _tabs[edit.Tab];
        tab.Text = edit.Text;
        tab.Caret = edit.Caret;
        tab.IsPending = true;

        _view.ShowStyles(edit.Tab, NoteMarkdown.Find(edit.Text));

        if (edit.Tab == _shown)
        {
            ShowStatus();

            // The matches move with the text; the selection stays where it's being typed
            ShowFind(select: false);
            ShowPreviewOfShown();
        }
    }

    private void OnTabChosen(object? sender, int index)
    {
        if (index < 0 || index >= _tabs.Count)
        {
            return;
        }

        ClearFind();
        _shown = index;
        ShowStatus();
        ShowFind(select: false);
        ShowPreviewOfShown();
    }

    private void OnFindChanged(object? sender, NoteFindModel find)
    {
        _find = find;
        ShowFind(select: true);
    }

    private void OnFindStepRequested(object? sender, int direction)
    {
        if (_find is null)
        {
            return;
        }

        IReadOnlyList<NoteRangeModel> matches = NoteFind.Matches(_tabs[_shown].Text, _find);
        int current = NoteFind.Step(matches, _view.CaretOf(_shown), direction);

        _view.ShowMatches(_shown, matches, current);
        _view.ShowFindStatus(FindStatusOf(matches, current));
    }

    private void OnFindClosed()
    {
        ClearFind();
        _find = null;
    }

    /// <param name="select">Selects the first match from the caret, as while the text to find is typed.</param>
    private void ShowFind(bool select)
    {
        if (_find is null)
        {
            return;
        }

        IReadOnlyList<NoteRangeModel> matches = NoteFind.Matches(_tabs[_shown].Text, _find);
        int current = select ? NoteFind.AtOrAfter(matches, _view.CaretOf(_shown)) : -1;

        _view.ShowMatches(_shown, matches, current);
        _view.ShowFindStatus(FindStatusOf(matches, current));
    }

    private void ClearFind()
    {
        if (_find is not null && _shown < _tabs.Count)
        {
            _view.ShowMatches(_shown, [], -1);
        }
    }

    private string FindStatusOf(IReadOnlyList<NoteRangeModel> matches, int current) =>
        _find is null || _find.Query.Length == 0 ? string.Empty
        : matches.Count == 0 ? "No matches"
        : current < 0 ? (matches.Count == 1 ? "1 match" : $"{matches.Count} matches")
        : $"{current + 1} of {matches.Count}";

    /// <summary>Lists the lines the text is on in every note: those open as they're typed, the others as saved.</summary>
    private void OnSearchRequested(object? sender, NoteFindModel find)
    {
        if (find.Query.Length == 0)
        {
            _view.ShowSearchHits([], string.Empty);

            return;
        }

        IReadOnlyList<NoteSearchHitModel> hits = NotesSearch.Find(NotesToSearch(), find);
        int notes = hits.Select(hit => hit.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        string status = hits.Count == 0 ? "No matches"
            : hits.Count > NotesSearch.MaxHits ? $"The first {NotesSearch.MaxHits} matches"
            : $"{hits.Count} {(hits.Count == 1 ? "match" : "matches")} in {notes} {(notes == 1 ? "note" : "notes")}";

        _view.ShowSearchHits([.. hits.Take(NotesSearch.MaxHits)], status);
    }

    private IEnumerable<(string Path, string Title, string Text)> NotesToSearch()
    {
        foreach (NoteTab tab in _tabs)
        {
            yield return (tab.Path, tab.Title, tab.Text);
        }

        foreach (string path in _files.NotesIn(_folder))
        {
            if (IndexOf(path) >= 0)
            {
                continue;
            }

            string text;

            try
            {
                text = Normalized(_files.Read(path).Text);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            yield return (path, new NoteTab(path).Title, text);
        }
    }

    private void OnSearchHitChosen(object? sender, NoteSearchHitModel hit)
    {
        int index = OpenOrShow(hit.Path);

        if (index < 0)
        {
            return;
        }

        // The note may have changed since it was searched
        int start = Math.Clamp(hit.Start, 0, _tabs[index].Text.Length);
        ShowNoteAgain();
        _view.ShowRange(index, new NoteRangeModel(start, Math.Min(hit.Length, _tabs[index].Text.Length - start)));
    }

    /// <summary>A Ctrl+click in a note: the link there, if it's on one.</summary>
    private void OnLinkClicked(object? sender, NoteClickModel click)
    {
        if (click.Tab < 0 || click.Tab >= _tabs.Count
            || NoteLinks.TargetAt(_tabs[click.Tab].Text, click.Index) is not string target)
        {
            return;
        }

        OpenLink(_tabs[click.Tab], target);
    }

    /// <summary>Opens a web address with the browser, a note in a tab, any other file with its program.</summary>
    private void OpenLink(NoteTab tab, string target)
    {
        if (NoteLinks.IsAddress(target))
        {
            _view.OpenExternal(target);

            return;
        }

        string? path = PathOfLink(tab, target);

        if (path is null || _files.WrittenUtc(path) is null)
        {
            _view.ShowError($"{target} isn't there.");

            return;
        }

        if (IsText(path))
        {
            OpenOrShow(path);
        }
        else
        {
            _view.OpenExternal(path);
        }
    }

    // A file the link names, as an address writes it (%20 for a space), from the note's folder; null when it can't be one
    private static string? PathOfLink(NoteTab tab, string target)
    {
        try
        {
            string file = Uri.UnescapeDataString(target.Split('#')[0]);

            if (file.Length == 0)
            {
                return null;
            }

            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(tab.Path)!, file));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    private static bool IsText(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is DiskNoteFiles.Extension or ".markdown" or ".txt";

    /// <summary>
    ///     Saves a picture pasted in the images folder beside the note, named after it and the time, and writes its link
    ///     where it was pasted, so the note shows where it goes and Ctrl+click opens it.
    /// </summary>
    private void OnImagePasted(object? sender, NoteImageModel image)
    {
        if (image.Tab < 0 || image.Tab >= _tabs.Count)
        {
            return;
        }

        NoteTab tab = _tabs[image.Tab];
        string folder = Path.Combine(Path.GetDirectoryName(tab.Path)!, ImagesFolder);
        string name = $"{SafeName(tab.Title)}-{_time.GetLocalNow():yyyyMMdd-HHmmss}";
        string file = name + ".png";

        for (int number = 2; _files.WrittenUtc(Path.Combine(folder, file)) is not null; number++)
        {
            file = $"{name}-{number}.png";
        }

        try
        {
            _files.WriteBytes(Path.Combine(folder, file), image.Png);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _view.ShowError($"The picture couldn't be saved: {ex.Message}");

            return;
        }

        _view.InsertText(image.Tab, $"![screenshot]({ImagesFolder}/{file})");
    }

    // Letters, digits, - and _ only, so the link needs no %20 and works in any Markdown viewer
    private static string SafeName(string title)
    {
        string name = new([.. title.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-')]);
        name = name.Trim('-');

        return name.Length == 0 ? "image" : name;
    }

    private void OnTabMoved(object? sender, NoteTabMoveModel move)
    {
        if (move.From < 0 || move.From >= _tabs.Count || move.To < 0 || move.To >= _tabs.Count || move.From == move.To)
        {
            return;
        }

        NoteTab tab = _tabs[move.From];
        _tabs.RemoveAt(move.From);
        _tabs.Insert(move.To, tab);

        // The tab shown is the same one, maybe at another place
        if (_shown == move.From)
        {
            _shown = move.To;
        }
        else if (move.From < _shown && move.To >= _shown)
        {
            _shown--;
        }
        else if (move.From > _shown && move.To <= _shown)
        {
            _shown++;
        }

        SaveSession();
    }

    private void OnThemeToggled()
    {
        bool isDark = !_view.IsDark;

        _isDark = isDark;
        _view.ShowTheme(isDark);
        SaveSession();
    }

    private void OnLineNumbersToggled()
    {
        _showLineNumbers = !_showLineNumbers;
        _view.ShowLineNumbers(_showLineNumbers);
        SaveSession();
    }

    private void OnWordWrapToggled()
    {
        _wrapsLines = !_wrapsLines;
        _view.ShowWordWrap(_wrapsLines);
        SaveSession();
    }

    private void OnEmojiInserted(string emoji)
    {
        _recentEmojis.Remove(emoji);
        _recentEmojis.Insert(0, emoji);

        if (_recentEmojis.Count > EmojiCatalog.MaxRecent)
        {
            _recentEmojis.RemoveAt(EmojiCatalog.MaxRecent);
        }

        _view.ShowRecentEmojis([.. _recentEmojis]);
        SaveSession();
    }

    private void OnZoomRequested(NoteZoomStep step)
    {
        int zoom = NoteZoom.Of(_zoom, step);

        if (zoom != _zoom)
        {
            _zoom = zoom;
            _view.ShowZoom(zoom);
            SaveSession();
        }
    }

    private void OnPreviewToggled()
    {
        _isPreviewShown = !_isPreviewShown;

        // Hiding the preview shows the note, which the preview alone had hidden
        if (!_isPreviewShown && _isPreviewOnly)
        {
            _isPreviewOnly = false;
            _view.ShowPreviewOnly(false);
        }

        _view.ShowPreview(_isPreviewShown);
        ShowPreviewOfShown();
        SaveSession();
    }

    /// <summary>The preview alone, shown first if it wasn't; or the note beside it again.</summary>
    private void OnPreviewOnlyToggled()
    {
        _isPreviewOnly = !_isPreviewOnly;

        if (_isPreviewOnly && !_isPreviewShown)
        {
            _isPreviewShown = true;
            _view.ShowPreview(true);
        }

        _view.ShowPreviewOnly(_isPreviewOnly);
        ShowPreviewOfShown();
        SaveSession();
    }

    /// <summary>The note shown again beside the preview, for what needs it: a new note, a line found.</summary>
    private void ShowNoteAgain()
    {
        if (_isPreviewOnly)
        {
            OnPreviewOnlyToggled();
        }
    }

    /// <summary>A link clicked in the preview opens as a Ctrl+click on it does; one to a heading does nothing.</summary>
    private void OnPreviewLinkClicked(object? sender, string target)
    {
        if (target.Length == 0 || target.StartsWith('#'))
        {
            return;
        }

        OpenLink(
            _tabs[_shown],
            target.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? "https://" + target : target);
    }

    /// <summary>The note shown as a page, its pictures read from beside it; nothing while the preview is hidden.</summary>
    private void ShowPreviewOfShown()
    {
        if (!_isPreviewShown || _shown >= _tabs.Count)
        {
            return;
        }

        _view.ShowPreviewDocument(DocumentOf(_tabs[_shown]));
    }

    /// <summary>A note as a page, as the preview and an export show it: its pictures read from beside it.</summary>
    private MarkdownDocumentModel DocumentOf(NoteTab tab)
    {
        MarkdownDocumentModel document = MarkdownParser.ParseKeepingBlankLines(tab.Text);
        Dictionary<string, byte[]> pictures = new(StringComparer.Ordinal);

        foreach (string link in document.ImageLinks.Where(link => !NoteLinks.IsAddress(link)))
        {
            if (PathOfLink(tab, link) is string path && PictureOf(path) is byte[] bytes)
            {
                pictures[link] = bytes;
            }
        }

        return document with { Images = pictures };
    }

    /// <summary>The note shown, written as a page where the user says, its pictures inside it.</summary>
    private void OnExportRequested(object? sender, NoteExportFormat format)
    {
        if (_shown >= _tabs.Count)
        {
            return;
        }

        NoteTab tab = _tabs[_shown];

        if (string.IsNullOrWhiteSpace(tab.Text))
        {
            _view.ShowError("This note is empty: there's nothing to export.");

            return;
        }

        if (format == NoteExportFormat.Pdf && _pdf is null)
        {
            _view.ShowError("Notes can't be exported as PDF here.");

            return;
        }

        string? path = _view.AskExportPath(Path.GetDirectoryName(tab.Path) ?? _folder, tab.Title, format);

        if (path is null)
        {
            return;
        }

        MarkdownDocumentModel document = DocumentOf(tab);
        string title = document.Title ?? tab.Title;

        try
        {
            if (format == NoteExportFormat.Pdf)
            {
                _pdf!.Write(document, title, path);
            }
            else
            {
                _files.Write(path, MarkdownHtmlWriter.Write(document, title), new UTF8Encoding(false));
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _view.ShowError($"{tab.Title} couldn't be exported to {path}: {exception.Message}");

            return;
        }

        _view.ShowStatus($"Exported to {path}");
    }

    // A picture's bytes, read again only when its file changed; null when it isn't there or can't be read
    private byte[]? PictureOf(string path)
    {
        if (_files.WrittenUtc(path) is not DateTime written)
        {
            return null;
        }

        if (_pictures.TryGetValue(path, out var kept) && kept.Written == written)
        {
            return kept.Bytes;
        }

        try
        {
            byte[] bytes = _files.ReadBytes(path);
            _pictures[path] = (written, bytes);

            return bytes;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private void OnTabCloseRequested(object? sender, int index)
    {
        if (index < 0 || index >= _tabs.Count)
        {
            return;
        }

        NoteTab tab = _tabs[index];

        if (!Save(tab))
        {
            _view.ShowError($"{tab.Title} couldn't be saved, so its tab stays open: {tab.Error}");

            return;
        }

        DeleteIfEmpty(tab);

        _tabs.RemoveAt(index);
        _view.RemoveTab(index);

        if (_tabs.Count == 0)
        {
            AddNew();
        }

        // The tab after the one closed shows in its place, as in a browser
        int shown = index < _shown ? _shown - 1 : index == _shown ? index : _shown;
        Show(Math.Clamp(shown, 0, _tabs.Count - 1));
        SaveSession();
    }

    /// <summary>
    ///     A new note shown, to type in at once: the new one already open, if there's one with nothing in it yet; else a
    ///     new tab.
    /// </summary>
    public void NewNote()
    {
        int empty = _tabs.FindIndex(tab => tab.WrittenUtc is null && tab.Text.Length == 0);

        if (empty < 0)
        {
            OnNewRequested();

            return;
        }

        ShowNoteAgain();

        if (empty != _shown)
        {
            Show(empty);
            SaveSession();
        }
    }

    // An empty note is no note: its file goes with its tab, as a new one never written does
    private void DeleteIfEmpty(NoteTab tab)
    {
        if (tab.Text.Length > 0 || tab.WrittenUtc is null || !IsInFolder(tab.Path))
        {
            return;
        }

        try
        {
            _files.Delete(tab.Path);
            tab.WrittenUtc = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Left on disk: an empty file harms nothing
        }
    }

    private void OnNewRequested()
    {
        ShowNoteAgain();
        AddNew();
        Show(_tabs.Count - 1);
        SaveSession();
    }

    private void OnOpenRequested()
    {
        string? path = _view.AskOpenPath(_folder);

        if (path is null)
        {
            return;
        }

        OpenOrShow(path);
    }

    /// <summary>Shows the file's tab, opening it first when it has none.</summary>
    /// <returns>Its tab; -1 when it couldn't be opened, which the user is told.</returns>
    private int OpenOrShow(string path)
    {
        int open = IndexOf(path);

        if (open < 0)
        {
            try
            {
                Open(path, 0);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _view.ShowError($"{path} couldn't be opened: {ex.Message}");

                return -1;
            }

            open = _tabs.Count - 1;
            SaveSession();
        }

        if (open != _shown)
        {
            Show(open);
        }

        return open;
    }

    private void OnRenameRequested()
    {
        NoteTab tab = _tabs[_shown];
        string? typed = _view.AskName(Path.GetFileNameWithoutExtension(tab.Path))?.Trim();

        if (string.IsNullOrEmpty(typed))
        {
            return;
        }

        if (typed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || typed.IndexOfAny(['/', '\\', ':']) >= 0
            || typed.Trim('.').Length == 0)
        {
            _view.ShowError($"\"{typed}\" can't be a file's name: leave out / \\ : * ? \" < > |.");

            return;
        }

        string name = Path.HasExtension(typed) ? typed : typed + Path.GetExtension(tab.Path);
        string path = Path.Combine(Path.GetDirectoryName(tab.Path)!, name);

        if (string.Equals(path, tab.Path, StringComparison.Ordinal))
        {
            return;
        }

        bool sameFile = string.Equals(path, tab.Path, StringComparison.OrdinalIgnoreCase);

        if (!sameFile && (_files.WrittenUtc(path) is not null || IndexOf(path) >= 0))
        {
            _view.ShowError($"There's already a note called {name}.");

            return;
        }

        if (!Save(tab))
        {
            _view.ShowError($"{tab.Title} couldn't be saved, so it wasn't renamed: {tab.Error}");

            return;
        }

        if (tab.WrittenUtc is not null)
        {
            try
            {
                _files.Move(tab.Path, path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _view.ShowError($"{tab.Title} couldn't be renamed: {ex.Message}");

                return;
            }

            tab.WrittenUtc = _files.WrittenUtc(path);
        }

        tab.Path = path;
        _view.ShowTabTitle(_shown, tab.Title);
        ShowStatus();
        SaveSession();
    }

    /// <summary>Reads again the notes changed outside since they were read or written here.</summary>
    private void OnWindowActivated()
    {
        for (int index = 0; index < _tabs.Count; index++)
        {
            NoteTab tab = _tabs[index];

            if (tab.IsPending || tab.WrittenUtc is null)
            {
                continue;
            }

            DateTime? written = _files.WrittenUtc(tab.Path);

            if (written is null || written == tab.WrittenUtc)
            {
                continue;
            }

            try
            {
                Read(tab);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            _view.SetText(index, tab.Text);
            _view.ShowStyles(index, NoteMarkdown.Find(tab.Text));
        }

        ShowStatus();
        ShowPreviewOfShown();
    }

    private void OnClosing(object? sender, NotesClosingModel closing)
    {
        _window = closing.Window;
        SaveAll();

        List<NoteTab> unsaved = [.. _tabs.Where(tab => tab.IsPending)];

        if (unsaved.Count > 0 && closing.IsUserClosing)
        {
            string names = string.Join(", ", unsaved.Select(tab => tab.Title));

            if (!_view.AskCloseUnsaved($"{names} couldn't be saved: {unsaved[0].Error}\n\nClose and lose the changes?"))
            {
                closing.Cancel = true;

                return;
            }
        }

        // An emptied note isn't opened again: its file goes, as closing its tab does
        foreach (NoteTab tab in _tabs)
        {
            DeleteIfEmpty(tab);
        }

        SaveSession();
    }

    private void SaveAll()
    {
        bool changed = false;

        foreach (NoteTab tab in _tabs.Where(tab => tab.IsPending))
        {
            Save(tab);
            changed = true;
        }

        if (changed)
        {
            ShowStatus();
        }
    }

    /// <returns>False when it couldn't be written; it's tried again at the next autosave.</returns>
    private bool Save(NoteTab tab)
    {
        if (!tab.IsPending)
        {
            return true;
        }

        if (tab.WrittenUtc is null && tab.Text.Length == 0)
        {
            // A new note gets its file once it has something in it
            tab.IsPending = false;

            return true;
        }

        string text = tab.Text.Replace("\n", tab.Format.LineBreak, StringComparison.Ordinal);

        try
        {
            tab.WrittenUtc = Write(tab, text);
            tab.IsPending = false;
            tab.Error = null;

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            tab.Error = ex.Message;

            return false;
        }
    }

    private DateTime Write(NoteTab tab, string text)
    {
        try
        {
            return _files.Write(tab.Path, text, tab.Format.Encoding);
        }
        catch (EncoderFallbackException)
        {
            // A character the file's old encoding hasn't: the note becomes UTF-8 rather than lose it
            tab.Format = tab.Format with { Encoding = new UTF8Encoding(false) };

            return _files.Write(tab.Path, text, tab.Format.Encoding);
        }
    }

    private void SaveSession()
    {
        List<NoteTabSettingsModel> tabs = [];
        int shown = 0;

        for (int index = 0; index < _tabs.Count; index++)
        {
            NoteTab tab = _tabs[index];

            if (tab.WrittenUtc is null || tab.Text.Length == 0)
            {
                // Never written, or emptied: nothing to open again
                continue;
            }

            if (index == _shown)
            {
                shown = tabs.Count;
            }

            tabs.Add(new NoteTabSettingsModel(tab.Path, _view.CaretOf(index)));
        }

        _settings.Save(new NotesSettingsModel(
            tabs, shown, _window, _isDark, _isPreviewShown, _showLineNumbers, _wrapsLines,
            _isPreviewOnly, _zoom, [.. _recentEmojis]));
    }

    private void TryOpen(string path, int caret)
    {
        if (IndexOf(path) >= 0)
        {
            return;
        }

        try
        {
            Open(path, caret);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Deleted or moved since: its tab isn't opened again
        }
    }

    private void Open(string path, int caret)
    {
        var tab = new NoteTab(Path.GetFullPath(path));
        Read(tab);
        tab.Caret = Math.Clamp(caret, 0, tab.Text.Length);
        Add(tab);
    }

    private void Read(NoteTab tab)
    {
        DiffFileModel file = _files.Read(tab.Path);

        tab.Text = Normalized(file.Text);
        tab.Format = DiffTextFormatModel.Of(file.Text, file.Encoding);
        tab.WrittenUtc = file.WrittenUtc;
        tab.IsPending = false;
        tab.Error = null;
    }

    private void AddNew() => Add(new NoteTab(Path.Combine(_folder, FreeName())));

    private void Add(NoteTab tab)
    {
        _tabs.Add(tab);
        _view.AddTab(tab.Title, tab.Text, tab.Caret);
        _view.ShowStyles(_tabs.Count - 1, NoteMarkdown.Find(tab.Text));
    }

    /// <returns>"Note N.md", N the lowest no file and no tab has.</returns>
    private string FreeName()
    {
        for (int number = 1; ; number++)
        {
            string name = $"Note {number}{DiskNoteFiles.Extension}";
            string path = Path.Combine(_folder, name);

            if (_files.WrittenUtc(path) is null && IndexOf(path) < 0)
            {
                return name;
            }
        }
    }

    private void Show(int index)
    {
        ClearFind();
        _shown = index;
        _view.SelectTab(index);
        ShowStatus();
        ShowFind(select: false);
        ShowPreviewOfShown();
    }

    /// <summary>A text as the box has it: each line ending with \n.</summary>
    private static string Normalized(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    private void ShowStatus()
    {
        NoteTab tab = _tabs[_shown];
        string state = tab.Error is not null ? $"Not saved: {tab.Error}"
            : tab.IsPending ? "Saving..."
            : tab.WrittenUtc is null ? "Saved once something is typed"
            : "Saved";

        _view.ShowStatus($"{tab.Path}  |  {state}");
    }

    private int IndexOf(string path)
    {
        string full = Path.GetFullPath(path);

        return _tabs.FindIndex(tab => string.Equals(tab.Path, full, StringComparison.OrdinalIgnoreCase));
    }

    private bool IsInFolder(string path) =>
        string.Equals(Path.GetDirectoryName(path), _folder.TrimEnd(Path.DirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase);

    /// <summary>A note open in a tab: its file, its text as the box has it (\n), and how its file was written.</summary>
    private sealed class NoteTab(string path)
    {
        public string Path { get; set; } = path;

        public string Text { get; set; } = string.Empty;

        public DiffTextFormatModel Format { get; set; } = DiffTextFormatModel.Default;

        /// <summary>When its file was last read or written here; null while it has none.</summary>
        public DateTime? WrittenUtc { get; set; }

        /// <summary>Changed since it was last written.</summary>
        public bool IsPending { get; set; }

        /// <summary>Why it couldn't be written last time; null once it is.</summary>
        public string? Error { get; set; }

        public int Caret { get; set; }

        public string Title => string.Equals(System.IO.Path.GetExtension(Path), DiskNoteFiles.Extension,
            StringComparison.OrdinalIgnoreCase)
            ? System.IO.Path.GetFileNameWithoutExtension(Path)
            : System.IO.Path.GetFileName(Path);
    }
}
