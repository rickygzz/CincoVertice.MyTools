using System.Text;
using CincoVertice.MyTools.Ui.Diff.Models;
using CincoVertice.MyTools.Ui.Notes.Interfaces;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;
using CincoVertice.MyTools.Ui.Notes.Views;

namespace CincoVertice.MyTools.Ui.Notes.Presenters;

/// <summary>
///     The notes window: each tab a file, written a moment after each change (<see cref="INotesView.AutosaveDue" />),
///     so nothing is ever saved by hand, and the tabs open again next time as they were left.
/// </summary>
public sealed class NotesPresenter
{
    /// <summary>Notes opened when there's no session to restore, the newest first.</summary>
    public const int MaxNotesOpenedAtFirst = 10;

    private readonly INotesView _view;
    private readonly INoteFiles _files;
    private readonly INotesSettingsStore _settings;
    private readonly string _folder;
    private readonly List<NoteTab> _tabs = [];

    private int _shown;
    private NotesWindowModel? _window;

    public NotesPresenter(INotesView view, INoteFiles files, INotesSettingsStore settings, string folder)
    {
        _view = view;
        _files = files;
        _settings = settings;
        _folder = Path.GetFullPath(folder);

        _view.TextEdited += OnTextEdited;
        _view.TabChosen += OnTabChosen;
        _view.TabCloseRequested += OnTabCloseRequested;
        _view.NewRequested += (_, _) => OnNewRequested();
        _view.OpenRequested += (_, _) => OnOpenRequested();
        _view.RenameRequested += (_, _) => OnRenameRequested();
        _view.AutosaveDue += (_, _) => SaveAll();
        _view.WindowActivated += (_, _) => OnWindowActivated();
        _view.WindowClosing += OnClosing;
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
        }
    }

    private void OnTabChosen(object? sender, int index)
    {
        if (index < 0 || index >= _tabs.Count)
        {
            return;
        }

        _shown = index;
        ShowStatus();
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

        if (tab.Text.Length == 0 && tab.WrittenUtc is not null && IsInFolder(tab.Path))
        {
            // An empty note is no note: its file goes with its tab, as a new one never written does
            try
            {
                _files.Delete(tab.Path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Left on disk: an empty file harms nothing
            }
        }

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

    private void OnNewRequested()
    {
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

        int open = IndexOf(path);

        if (open >= 0)
        {
            Show(open);

            return;
        }

        try
        {
            Open(path, 0);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _view.ShowError($"{path} couldn't be opened: {ex.Message}");

            return;
        }

        Show(_tabs.Count - 1);
        SaveSession();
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

            if (tab.WrittenUtc is null)
            {
                // Never written: nothing to open again
                continue;
            }

            if (index == _shown)
            {
                shown = tabs.Count;
            }

            tabs.Add(new NoteTabSettingsModel(tab.Path, _view.CaretOf(index)));
        }

        _settings.Save(new NotesSettingsModel(tabs, shown, _window));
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

        tab.Text = file.Text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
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
        _shown = index;
        _view.SelectTab(index);
        ShowStatus();
    }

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
