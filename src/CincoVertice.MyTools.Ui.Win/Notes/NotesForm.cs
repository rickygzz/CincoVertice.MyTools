using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using CincoVertice.Common.WinApi.Helpers;
using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;
using CincoVertice.MyTools.Ui.Notes.Views;
using CincoVertice.MyTools.Ui.Snipping.Models;
using CincoVertice.MyTools.Ui.Snipping.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Help;
using CincoVertice.MyTools.Ui.Win.Scripting;
using CincoVertice.MyTools.Ui.Win.Snipping;
using CincoVertice.MyTools.Ui.Win.Snipping.Services;

namespace CincoVertice.MyTools.Ui.Win.Notes;

/// <summary>
///     The notes window: a tab per note, each a <see cref="NoteTextControl" /> with its own undo and scroll, a find
///     bar for the note shown (Ctrl+F) and a search of all the notes (Ctrl+Shift+F) under them.
///     <see cref="Ui.Notes.Presenters.NotesPresenter" /> decides everything, saving included: there's no Save.
/// </summary>
public partial class NotesForm : Form, INotesView
{
    private readonly List<NoteTextControl> _editors = [];
    private readonly List<NoteTabButton> _tabButtons = [];
    private readonly ToolbarIcons _toolbarIcons;
    private int _shown;
    private bool _isDark;

    // The tab being dragged along the tab bar, and where the press was; -1 while none is
    private int _draggedTab = -1;
    private Point _pressedAt;

    // The page for the preview, shown once typing pauses; and whether the preview was given its width yet
    private MarkdownDocumentModel? _pendingPreview;
    private bool _isPreviewSized;
    private bool _isPreviewShown;
    private bool _isPreviewOnly;

    // The preview's width beside the note, kept while it fills the window
    private int _previewWidth;
    private bool _wrapsLines = true;

    // The zoom shown, in percent, and the wheel turned with Ctrl toward the next step
    private int _zoom = 100;
    private int _zoomWheel;

    // The grid of each group of emoji in the Emoji menu
    private readonly List<EmojiPaletteControl> _emojiPalettes = [];

    public NotesForm()
        : this(DarkMode.IsOn())
    {
    }

    /// <param name="isDark">Dark, whatever Windows' mode is; for the tests.</param>
    internal NotesForm(bool isDark)
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        _toolbarIcons = new ToolbarIcons
        {
            { NewButton, ToolbarGlyphs.NewNote },
            { OpenButton, ToolbarGlyphs.Open },
            { RenameButton, ToolbarGlyphs.Rename },
            { CloseTabButton, ToolbarGlyphs.Close },
            { ExportMenu, ToolbarGlyphs.Export },
            { CodeBlockMenu, ToolbarGlyphs.Code },
            { FindButton, ToolbarGlyphs.Find },
            { SearchButton, ToolbarGlyphs.SearchAll },
            { ViewMenu, ToolbarGlyphs.View },
            { HelpMenu, ToolbarGlyphs.Help },
            { ThemeButton, ToolbarGlyphs.Moon },
            { FindPreviousButton, ToolbarGlyphs.ChevronUp },
            { FindNextButton, ToolbarGlyphs.ChevronDown },
            { FindCloseButton, ToolbarGlyphs.Close },
            { SearchCloseButton, ToolbarGlyphs.Close },
        };
        _toolbarIcons.Attach(this);
        AddEmojiGroups();
        AddCodeLanguages();
        DpiFollower.Attach(this, FollowDpi);
        _isDark = isDark;
        ApplyColors();
    }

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

    /// <summary>Raised to open the user guide at a place, as a link (<see cref="HelpTopics" />).</summary>
    public event EventHandler<string>? GuideRequested;

    public event EventHandler<string>? PreviewLinkClicked;

    public event EventHandler? LineNumbersToggled;

    public event EventHandler? WordWrapToggled;

    public event EventHandler<NoteExportFormat>? ExportRequested;

    public event EventHandler<NoteZoomStep>? ZoomRequested;

    public event EventHandler<string>? EmojiInserted;

    public bool IsDark => _isDark;

    /// <summary>The tabs' titles, for tests.</summary>
    internal IReadOnlyList<string> TabTitles => [.. _tabButtons.Select(button => button.Text ?? string.Empty)];

    /// <summary>The number each tab shows, for tests.</summary>
    internal IReadOnlyList<string?> TabNumbers => [.. _tabButtons.Select(button => button.Number)];

    /// <summary>How wide each tab is, and how wide its title and number need it, for tests.</summary>
    internal IReadOnlyList<(int Width, int Needed)> TabWidths =>
        [.. _tabButtons.Select(button => (button.Width, button.GetPreferredSize(Size.Empty).Width))];

    /// <summary>The index of the tab shown, for tests.</summary>
    internal int ShownTab => _shown;

    internal string Status => StatusLabel.Text ?? string.Empty;

    internal string FindStatus => FindStatusLabel.Text ?? string.Empty;

    internal bool IsFindShown => FindBar.Visible;

    internal bool IsSearchShown => SearchPanel.Visible;

    internal ListView SearchResults => SearchList;

    internal string SearchStatus => SearchStatusLabel.Text ?? string.Empty;

    internal bool IsPreviewShown => _isPreviewShown;

    internal bool IsPreviewOnly => _isPreviewOnly;

    internal bool IsNoteShown => EditorPanel.Visible;

    internal NoteLineGutter LineNumbers => Gutter;

    /// <summary>A click on View > Line numbers, for tests.</summary>
    internal void ClickLineNumbers() => LineNumbersItem.PerformClick();

    /// <summary>A click on View > Word wrap, for tests.</summary>
    internal void ClickWordWrap() => WordWrapItem.PerformClick();

    /// <summary>A click on View > Zoom in, Zoom out or Reset zoom, for tests.</summary>
    internal void ClickZoom(NoteZoomStep step) =>
        (step switch { NoteZoomStep.In => ZoomInItem, NoteZoomStep.Out => ZoomOutItem, _ => ResetZoomItem }).PerformClick();

    /// <summary>An emoji clicked in the Emoji menu, for tests.</summary>
    internal void PickEmoji(string emoji) => EmojiPalette_EmojiPicked(RecentEmojis, emoji);

    /// <summary>The Emoji menu's groups and the emoji used last, for tests.</summary>
    internal IReadOnlyList<string> EmojiGroups =>
        [.. EmojiMenu.DropDownItems.OfType<ToolStripMenuItem>().Select(group => group.Text ?? string.Empty)];

    internal IReadOnlyList<string> ShownRecentEmojis => RecentEmojisHost.Available ? RecentEmojis.Emojis : [];

    /// <summary>A language clicked in the Code block menu, by its title, for tests.</summary>
    internal void ClickCodeLanguage(string title) =>
        CodeBlockMenu.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == title).PerformClick();

    /// <summary>The notes' font, which the zoom scales, for tests.</summary>
    internal Font NotesFont => EditorPanel.Font;

    /// <summary>A click on View > Preview only, for tests.</summary>
    internal void ClickPreviewOnly() => PreviewOnlyItem.PerformClick();

    /// <summary>A click on Help > Markdown in notes, for tests.</summary>
    internal void ClickMarkdownHelp() => MarkdownHelpItem.PerformClick();

    /// <summary>A click on Help > Code blocks, for tests.</summary>
    internal void ClickCodeBlocksHelp() => CodeBlocksHelpItem.PerformClick();

    /// <summary>A click on Export > As HTML or As PDF, for tests.</summary>
    internal void ClickExport(NoteExportFormat format) =>
        (format == NoteExportFormat.Pdf ? ExportPdfItem : ExportHtmlItem).PerformClick();

    /// <summary>Whether the preview is to be laid out once typing pauses, for tests.</summary>
    internal bool IsPreviewPending => PreviewTimer.Enabled;

    /// <summary>The preview, its page laid out now rather than once typing pauses, for tests.</summary>
    internal MarkdownPreviewControl Preview
    {
        get
        {
            ShowPendingPreview();

            return PreviewBox;
        }
    }

    private NoteTextControl? Editor => _shown < _editors.Count ? _editors[_shown] : null;

    /// <summary>A tab's text box, for tests.</summary>
    internal NoteTextControl EditorOf(int index) => _editors[index];

    /// <summary>A click on a tab, for tests.</summary>
    internal void ClickTab(int index) => _tabButtons[index].PerformClick();

    /// <summary>A shortcut pressed in the window, for tests: whether the window took it.</summary>
    internal bool PressKey(Keys keys)
    {
        var message = default(Message);

        return ProcessCmdKey(ref message, keys);
    }

    /// <summary>The autosave timer's tick, for tests.</summary>
    internal void Autosave() => AutosaveDue?.Invoke(this, EventArgs.Empty);

    /// <summary>Text typed in the find bar, for tests.</summary>
    internal void TypeFind(string text) => FindBox.Text = text;

    /// <summary>Text typed in the search of all notes, searched at once, for tests.</summary>
    internal void TypeSearch(string text)
    {
        SearchBox.Text = text;
        SearchTimer.Stop();
        Search();
    }

    /// <summary>A click on a line of the search's results, for tests.</summary>
    internal void ChooseSearchHit(int index)
    {
        SearchList.Items[index].Selected = true;
        ChooseSelectedHit();
    }

    /// <summary>Where a tab's button is on the screen, for tests that drag it with the mouse.</summary>
    internal Rectangle TabOnScreen(int index) => TabStrip.RectangleToScreen(_tabButtons[index].Bounds);

    /// <summary>A tab dragged to another place, for tests.</summary>
    internal void DragTab(int from, int to) => MoveTab(from, to);

    public void AddTab(string title, string text, int caret)
    {
        // Its font is the panel's, which WinForms rescales on another monitor
        var editor = new NoteTextControl { Dock = DockStyle.Fill, Visible = false, WrapsLines = _wrapsLines };
        EditorPanel.Controls.Add(editor);

        // Laid out last, in what the line numbers leave
        editor.BringToFront();
        editor.IsDark = _isDark;
        editor.SetNote(text, caret);
        editor.NoteChanged += Editor_NoteChanged;
        editor.LinkCtrlClicked += Editor_LinkClicked;
        editor.ImagePasted += Editor_ImagePasted;
        editor.ZoomWheeled += Editor_ZoomWheeled;
        DarkMode.UseDarkScrollBars(editor.Handle, _isDark);
        _editors.Add(editor);

        var button = new NoteTabButton(title)
        {
            ToolTipText = "Drag to move; middle-click or Ctrl+W to close; Ctrl+Tab for the next tab, Ctrl and its number"
                + " for one of the first ten",
        };
        button.Click += TabButton_Click;
        button.MouseDown += TabButton_MouseDown;
        button.MouseMove += TabButton_MouseMove;
        button.MouseUp += TabButton_MouseUp;
        button.MouseUp += TabStrip_MouseUp;
        TabStrip.Items.Add(button);
        _tabButtons.Add(button);
        NumberTabs();

        SelectTab(_editors.Count - 1);
    }

    public void SelectTab(int index)
    {
        if (index < 0 || index >= _editors.Count)
        {
            return;
        }

        _shown = index;

        for (int i = 0; i < _editors.Count; i++)
        {
            _tabButtons[i].Checked = i == index;
        }

        // The new one shown before the old one hides, so the area never shows empty
        NoteTextControl editor = _editors[index];
        editor.Visible = true;

        foreach (NoteTextControl other in _editors.Where(other => other != editor))
        {
            other.Visible = false;
        }

        if (!FindBox.Focused && !SearchBox.Focused)
        {
            editor.Focus();
        }

        editor.ScrollToCaret();
        Gutter.Editor = editor;
    }

    public void RemoveTab(int index)
    {
        if (index < 0 || index >= _editors.Count)
        {
            return;
        }

        NoteTextControl editor = _editors[index];
        NoteTabButton button = _tabButtons[index];
        _editors.RemoveAt(index);
        _tabButtons.RemoveAt(index);
        NumberTabs();
        TabStrip.Items.Remove(button);
        button.Dispose();
        EditorPanel.Controls.Remove(editor);

        if (Gutter.Editor == editor)
        {
            Gutter.Editor = null;
        }

        editor.Dispose();

        if (_shown > index || _shown >= _editors.Count)
        {
            _shown = Math.Max(_shown - 1, 0);
        }
    }

    public void ShowTabTitle(int index, string title)
    {
        if (index >= 0 && index < _tabButtons.Count)
        {
            _tabButtons[index].Text = title;
        }
    }

    public void SetText(int index, string text)
    {
        NoteTextControl editor = _editors[index];

        editor.SetNote(text, Math.Min(editor.SelectionStart, text.Length));
    }

    public void ShowStyles(int index, IReadOnlyList<NoteSpanModel> spans) => _editors[index].SetStyles(spans);

    public int CaretOf(int index) => _editors[index].SelectionStart;

    public void ShowStatus(string status) => StatusLabel.Text = status;

    public void ShowWindowSize(NotesWindowModel window)
    {
        // It may have been saved on a larger screen than this one
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;

        Size = new Size(Math.Min(window.Width, area.Width), Math.Min(window.Height, area.Height));
        WindowState = window.IsMaximized ? FormWindowState.Maximized : FormWindowState.Normal;
    }

    public string? AskOpenPath(string folder)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Open a note",
            Filter = "Notes (*.md;*.markdown;*.txt)|*.md;*.markdown;*.txt|All files (*.*)|*.*",
            InitialDirectory = Directory.Exists(folder) ? folder : string.Empty,
        };

        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    public string? AskName(string name) => InputDialog.Show("Rename note", "New name:", name);

    public string? AskExportPath(string folder, string name, NoteExportFormat format)
    {
        (string extension, string filter) = format == NoteExportFormat.Pdf
            ? (".pdf", "PDF (*.pdf)|*.pdf")
            : (".html", "Web page (*.html)|*.html;*.htm");

        using var dialog = new SaveFileDialog
        {
            Title = "Export the note",
            Filter = filter,
            DefaultExt = extension,
            FileName = name + extension,
            InitialDirectory = Directory.Exists(folder) ? folder : string.Empty,
            OverwritePrompt = true,
        };

        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    public void ShowError(string message) =>
        MessageBox.Show(this, message, "Notes", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public bool AskCloseUnsaved(string message) =>
        MessageBox.Show(this, message, "Notes", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;

    public void ShowMatches(int index, IReadOnlyList<NoteRangeModel> matches, int current)
    {
        if (index >= 0 && index < _editors.Count)
        {
            _editors[index].SetMatches(matches, current);
        }
    }

    public void ShowFindStatus(string status) => FindStatusLabel.Text = status;

    public void ShowSearchHits(IReadOnlyList<NoteSearchHitModel> hits, string status)
    {
        SearchStatusLabel.Text = status;
        SearchList.BeginUpdate();
        SearchList.Items.Clear();

        foreach (NoteSearchHitModel hit in hits)
        {
            SearchList.Items.Add(new ListViewItem([hit.Title, hit.Line.ToString(), hit.LineText]) { Tag = hit });
        }

        SearchList.EndUpdate();
    }

    public void ShowRange(int index, NoteRangeModel range)
    {
        NoteTextControl editor = _editors[index];

        editor.Select(range.Start, range.Length);
        editor.ScrollToCaret();
        editor.Focus();
    }

    public void InsertText(int index, string text)
    {
        NoteTextControl editor = _editors[index];

        editor.ApplyChange(new NoteTextChangeModel(
            editor.SelectionStart, editor.SelectionLength, text, editor.SelectionStart + text.Length));
    }

    public void OpenExternal(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            ShowError($"{target} couldn't be opened: {ex.Message}");
        }
    }

    public void ShowLineNumbers(bool isShown)
    {
        Gutter.Visible = isShown;
        LineNumbersItem.Checked = isShown;
    }

    public void ShowZoom(int percent)
    {
        // Scaled from the font it has: WinForms rescales it on another monitor, which keeps the zoom's ratio. The
        // editors and the line numbers take it, and style their text again
        Font font = EditorPanel.Font;
        FontSwap.Of(EditorPanel, font, new Font(font.FontFamily, font.Size * percent / _zoom, font.Style, font.Unit));
        _zoom = percent;
        PreviewBox.Zoom = percent / 100f;
        ResetZoomItem.Text = $"&Reset zoom ({percent}%)";
        ResetZoomItem.Enabled = percent != 100;
    }

    public void ShowRecentEmojis(IReadOnlyList<string> emojis)
    {
        if (!RecentEmojis.Emojis.SequenceEqual(emojis))
        {
            RecentEmojis.Emojis = emojis;
        }

        RecentEmojisLabel.Available = emojis.Count > 0;
        RecentEmojisHost.Available = emojis.Count > 0;
        RecentEmojisSeparator.Available = emojis.Count > 0;
    }

    public void ShowWordWrap(bool wraps)
    {
        _wrapsLines = wraps;
        WordWrapItem.Checked = wraps;

        foreach (NoteTextControl editor in _editors)
        {
            editor.WrapsLines = wraps;

            // Its window is made again, without the dark scroll bars
            DarkMode.UseDarkScrollBars(editor.Handle, _isDark);
        }
    }

    public void ShowPreview(bool isShown)
    {
        // Half the window, the first time; then the width the user dragged it to
        if (isShown && !_isPreviewSized)
        {
            PreviewPanel.Width = EditorPanel.Width / 2;
            _isPreviewSized = true;
        }

        _isPreviewShown = isShown;
        PreviewPanel.Visible = isShown;
        PreviewSplitter.Visible = isShown && !_isPreviewOnly;
        PreviewItem.Checked = isShown;

        if (isShown)
        {
            ShowPendingPreview();
        }
    }

    public void ShowPreviewOnly(bool isOnly)
    {
        if (isOnly && !_isPreviewOnly)
        {
            _previewWidth = PreviewPanel.Width;
        }

        _isPreviewOnly = isOnly;
        EditorPanel.Visible = !isOnly;
        PreviewSplitter.Visible = _isPreviewShown && !isOnly;

        // It fills what the toolbars, the search and the status bar leave, as the note does
        PreviewPanel.Dock = isOnly ? DockStyle.Fill : DockStyle.Right;

        if (!isOnly && _previewWidth > 0)
        {
            PreviewPanel.Width = _previewWidth;
        }

        PreviewOnlyItem.Checked = isOnly;

        // They go into the note, which isn't shown
        EmojiMenu.Enabled = !isOnly;
        CodeBlockMenu.Enabled = !isOnly;

        if (isOnly)
        {
            PreviewBox.Focus();
        }
        else
        {
            Editor?.Focus();
        }
    }

    public void ShowPreviewDocument(MarkdownDocumentModel document)
    {
        // A window can still be activated while it closes: its timer, started again, would find the preview gone
        if (IsDisposed || Disposing)
        {
            return;
        }

        bool isFirst = _pendingPreview is null && PreviewBox.TextLength == 0;
        _pendingPreview = document;
        PreviewTimer.Stop();

        if (isFirst)
        {
            ShowPendingPreview();
        }
        else
        {
            PreviewTimer.Start();
        }
    }

    private void ShowPendingPreview()
    {
        PreviewTimer.Stop();

        if (_pendingPreview is MarkdownDocumentModel document && _isPreviewShown)
        {
            _pendingPreview = null;
            PreviewBox.ShowDocument(document);
        }
    }
    public void ShowTheme(bool isDark)
    {
        _isDark = isDark;
        ApplyColors();

        foreach (NoteTextControl editor in _editors)
        {
            editor.IsDark = isDark;
        }


        if (IsHandleCreated)
        {
            ApplyWindowTheme();
        }
    }

    /// <summary>Windows draws the title bar and the scroll bars; dark, it's told so once they're there.</summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        if (_isDark)
        {
            ApplyWindowTheme();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Ctrl and a number: one of the first ten tabs. Always taken, even past the last tab: RichEdit would change the
        // line spacing
        if ((keyData & Keys.Modifiers) == Keys.Control && NoteTabButton.IndexOfKey(keyData & Keys.KeyCode) is int tab)
        {
            ChooseTab(tab);

            return true;
        }

        switch (keyData)
        {
            case Keys.Control | Keys.N:
            case Keys.Control | Keys.T:
                NewRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.O:
                OpenRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.Alt | Keys.Left:
                // Not Ctrl+Left and Right, which move the caret a word
                MoveTab(_shown, _shown - 1);
                return true;
            case Keys.Control | Keys.Alt | Keys.Right:
                MoveTab(_shown, _shown + 1);
                return true;
            case Keys.F2:
                RenameRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.W:
            case Keys.Control | Keys.F4:
                TabCloseRequested?.Invoke(this, _shown);
                return true;
            case Keys.Control | Keys.S:
                // Notes are saved as they're typed: Ctrl+S, from habit, saves now
                AutosaveDue?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.Tab:
            case Keys.Control | Keys.PageDown:
                ChooseTab((_shown + 1) % _editors.Count);
                return true;
            case Keys.Control | Keys.Shift | Keys.Tab:
            case Keys.Control | Keys.PageUp:
                ChooseTab((_shown + _editors.Count - 1) % _editors.Count);
                return true;
            case Keys.Control | Keys.F:
                OpenFind();
                return true;
            // Ctrl+= is Ctrl++ without Shift, and RichEdit's subscript, which Markdown has no use for
            case Keys.Control | Keys.Oemplus:
            case Keys.Control | Keys.Shift | Keys.Oemplus:
            case Keys.Control | Keys.Add:
                ZoomRequested?.Invoke(this, NoteZoomStep.In);
                return true;
            case Keys.Control | Keys.OemMinus:
            case Keys.Control | Keys.Subtract:
                ZoomRequested?.Invoke(this, NoteZoomStep.Out);
                return true;
            case Keys.Alt | Keys.Z:
                WordWrapToggled?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.Shift | Keys.P:
                PreviewOnlyToggled?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.P:
                PreviewToggled?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.Shift | Keys.F:
                OpenSearch();
                return true;
            case Keys.F3:
            case Keys.Shift | Keys.F3:
                ShowNote();

                if (!FindBar.Visible)
                {
                    OpenFind();
                }

                FindStepRequested?.Invoke(this, keyData == Keys.F3 ? 1 : -1);
                return true;
            case Keys.Escape when FindBar.Visible:
                CloseFind();
                return true;
            case Keys.Escape when SearchPanel.Visible:
                CloseSearch();
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    // The find bar, with the text selected in the note when it's on one line, all of it selected to type over
    private void OpenFind()
    {
        ShowNote();
        OpenFindBar();
    }

    // Find works in the note, so the preview alone gives it its place back
    private void ShowNote()
    {
        if (_isPreviewOnly)
        {
            PreviewOnlyToggled?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OpenFindBar()
    {
        string selected = Editor?.SelectedText ?? string.Empty;

        FindBar.Visible = true;

        if (selected.Length > 0 && !selected.Contains('\n'))
        {
            FindBox.Text = selected;
        }

        FindBox.Focus();
        FindBox.SelectAll();
        FindChanged?.Invoke(this, FindOf(FindBox.Text, MatchCaseButton.Checked));
    }

    private void CloseFind()
    {
        FindBar.Visible = false;
        FindClosed?.Invoke(this, EventArgs.Empty);
        Editor?.Focus();
    }

    private void OpenSearch()
    {
        string selected = Editor?.SelectedText ?? string.Empty;

        SearchPanel.Visible = true;
        SearchSplitter.Visible = true;

        if (selected.Length > 0 && !selected.Contains('\n'))
        {
            SearchBox.Text = selected;
        }

        SearchBox.Focus();
        SearchBox.SelectAll();
        Search();
    }

    private void CloseSearch()
    {
        SearchPanel.Visible = false;
        SearchSplitter.Visible = false;
        Editor?.Focus();
    }

    private void Search()
    {
        SearchTimer.Stop();
        SearchRequested?.Invoke(this, FindOf(SearchBox.Text, SearchMatchCaseButton.Checked));
    }

    private static NoteFindModel FindOf(string? text, bool matchCase) => new(text ?? string.Empty, matchCase);

    private void ChooseSelectedHit()
    {
        if (SearchList.SelectedItems.Count == 1 && SearchList.SelectedItems[0].Tag is NoteSearchHitModel hit)
        {
            SearchHitChosen?.Invoke(this, hit);
        }
    }

    // Each of the first ten tabs shows the number Ctrl and it choose: 1 to 9, then 0
    private void NumberTabs()
    {
        for (int i = 0; i < _tabButtons.Count; i++)
        {
            _tabButtons[i].Number = NoteTabButton.NumberOf(i);
        }
    }

    // The user's choice of a tab: shown here, then the presenter knows
    private void ChooseTab(int index)
    {
        if (index != _shown && index >= 0 && index < _editors.Count)
        {
            SelectTab(index);
            TabChosen?.Invoke(this, index);
        }
    }

    // A tab moved, its button and text box with it, the same one shown
    private void MoveTab(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= _editors.Count || to >= _editors.Count)
        {
            return;
        }

        NoteTextControl editor = _editors[from];
        NoteTabButton button = _tabButtons[from];
        NoteTextControl shown = _editors[_shown];

        _editors.RemoveAt(from);
        _editors.Insert(to, editor);
        _tabButtons.RemoveAt(from);
        _tabButtons.Insert(to, button);
        NumberTabs();
        TabStrip.Items.Remove(button);
        TabStrip.Items.Insert(to, button);
        _shown = _editors.IndexOf(shown);

        TabMoved?.Invoke(this, new NoteTabMoveModel(from, to));
    }

    // The toolbar, tab bar, find bar, search and status bar; the notes draw their own
    private void ApplyColors()
    {
        Color back = _isDark ? DarkColorTable.Background : SystemColors.Control;
        Color box = DarkColorTable.BoxOf(_isDark);
        Color text = _isDark ? DarkColorTable.Text : SystemColors.ControlText;

        BackColor = back;
        ForeColor = text;

        DarkToolStrips.Apply(
            _isDark,
            Tools,
            TabStrip,
            FindBar,
            SearchTools,
            StatusBar,
            ExportMenu.DropDown,
            EmojiMenu.DropDown,
            CodeBlockMenu.DropDown,
            ViewMenu.DropDown,
            HelpMenu.DropDown);

        // A drop-down menu of each group, and the grids, which draw their marks from their background
        DarkToolStrips.Apply(_isDark, [.. EmojiMenu.DropDownItems.OfType<ToolStripMenuItem>().Select(group => group.DropDown)]);

        foreach (EmojiPaletteControl palette in _emojiPalettes.Append(RecentEmojis))
        {
            if (_isDark)
            {
                palette.BackColor = DarkColorTable.Background;
            }
            else
            {
                // The menu's, as in the snip editor
                palette.ResetBackColor();
            }
        }

        // A toolbar's text box takes its colors only on the box inside, and draws no border of its own when dark
        foreach (ToolStripTextBox input in new[] { FindBox, SearchBox })
        {
            input.BorderStyle = _isDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
            input.TextBox.BackColor = box;
            input.TextBox.ForeColor = text;
        }

        EditorPanel.BackColor = box;
        SearchList.BackColor = box;
        SearchList.ForeColor = text;
        SearchSplitter.BackColor = back;
        PreviewSplitter.BackColor = back;
        Gutter.BackColor = box;
        Gutter.NumberColor = _isDark ? Color.FromArgb(110, 110, 110) : Color.FromArgb(160, 160, 160);
        DarkItem.Checked = _isDark;

        PreviewBox.IsDark = _isDark;
        PreviewPanel.BackColor = PreviewBox.BackColor;
        ThemeButton.Text = _isDark ? "&Light" : "&Dark";
        _toolbarIcons.Set(ThemeButton, _isDark ? ToolbarGlyphs.Sun : ToolbarGlyphs.Moon);
        ThemeButton.ToolTipText = _isDark ? "Show the notes in light colors" : "Show the notes in dark colors";
    }

    private void ApplyWindowTheme()
    {
        DarkMode.UseDarkTitleBar(Handle, _isDark);
        DarkMode.UseDarkListView(SearchList.Handle, _isDark);
        DarkMode.UseDarkScrollBars(PreviewBox.Handle, _isDark);

        foreach (NoteTextControl editor in _editors)
        {
            DarkMode.UseDarkScrollBars(editor.Handle, _isDark);
        }
    }

    private void Editor_NoteChanged(object? sender, EventArgs e)
    {
        if (sender is NoteTextControl editor)
        {
            TextEdited?.Invoke(this, new NoteEditModel(_editors.IndexOf(editor), editor.Text, editor.SelectionStart));
        }
    }

    private void Editor_LinkClicked(object? sender, int index)
    {
        if (sender is NoteTextControl editor)
        {
            LinkClicked?.Invoke(this, new NoteClickModel(_editors.IndexOf(editor), index));
        }
    }

    private void Editor_ImagePasted(object? sender, byte[] png)
    {
        if (sender is NoteTextControl editor)
        {
            ImagePasted?.Invoke(this, new NoteImageModel(_editors.IndexOf(editor), png));
        }
    }

    private void TabButton_Click(object? sender, EventArgs e)
    {
        if (sender is NoteTabButton button)
        {
            ChooseTab(_tabButtons.IndexOf(button));
        }
    }

    private void TabButton_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Middle && sender is NoteTabButton button)
        {
            TabCloseRequested?.Invoke(this, _tabButtons.IndexOf(button));
        }
    }

    // A ToolStrip raises its own mouse events only away from its items: a press on a tab is the button's, and moves
    // are the button's under the mouse. Both are followed, in the strip's own coordinates, from the pointer.
    private void TabButton_MouseDown(object? sender, MouseEventArgs e)
    {
        _draggedTab = e.Button == MouseButtons.Left && sender is NoteTabButton button ? _tabButtons.IndexOf(button) : -1;
        _pressedAt = TabStrip.PointToClient(Cursor.Position);
    }

    private void TabButton_MouseMove(object? sender, MouseEventArgs e) => DragTabToPointer();

    private void TabStrip_MouseMove(object? sender, MouseEventArgs e) => DragTabToPointer();

    private void TabStrip_MouseUp(object? sender, MouseEventArgs e) => _draggedTab = -1;

    // Dragged over another tab, the tab takes its place at once, as in a browser
    private void DragTabToPointer()
    {
        if (_draggedTab < 0)
        {
            return;
        }

        if (MouseButtons != MouseButtons.Left)
        {
            _draggedTab = -1;

            return;
        }

        Point pointer = TabStrip.PointToClient(Cursor.Position);

        if (Math.Abs(pointer.X - _pressedAt.X) < SystemInformation.DragSize.Width)
        {
            return;
        }

        if (TabStrip.GetItemAt(pointer.X, _pressedAt.Y) is NoteTabButton over
            && _tabButtons.IndexOf(over) is int target and >= 0
            && target != _draggedTab)
        {
            MoveTab(_draggedTab, target);
            _draggedTab = target;
        }
    }

    private void NewButton_Click(object? sender, EventArgs e) => NewRequested?.Invoke(this, EventArgs.Empty);

    private void OpenButton_Click(object? sender, EventArgs e) => OpenRequested?.Invoke(this, EventArgs.Empty);

    private void RenameButton_Click(object? sender, EventArgs e) => RenameRequested?.Invoke(this, EventArgs.Empty);

    private void CloseTabButton_Click(object? sender, EventArgs e) => TabCloseRequested?.Invoke(this, _shown);

    private void FindButton_Click(object? sender, EventArgs e) => OpenFind();

    private void SearchButton_Click(object? sender, EventArgs e) => OpenSearch();

    private void ThemeButton_Click(object? sender, EventArgs e) => ThemeToggled?.Invoke(this, EventArgs.Empty);

    private void PreviewItem_Click(object? sender, EventArgs e) => PreviewToggled?.Invoke(this, EventArgs.Empty);

    private void PreviewOnlyItem_Click(object? sender, EventArgs e) => PreviewOnlyToggled?.Invoke(this, EventArgs.Empty);

    private void MarkdownHelpItem_Click(object? sender, EventArgs e) =>
        GuideRequested?.Invoke(this, HelpTopics.NotesMarkdown);

    private void CodeBlocksHelpItem_Click(object? sender, EventArgs e) =>
        GuideRequested?.Invoke(this, HelpTopics.NotesCodeBlocks);

    private void NotesHelpItem_Click(object? sender, EventArgs e) => GuideRequested?.Invoke(this, HelpTopics.Notes);

    private void ExportHtmlItem_Click(object? sender, EventArgs e) =>
        ExportRequested?.Invoke(this, NoteExportFormat.Html);

    private void ExportPdfItem_Click(object? sender, EventArgs e) =>
        ExportRequested?.Invoke(this, NoteExportFormat.Pdf);

    private void PreviewTimer_Tick(object? sender, EventArgs e) => ShowPendingPreview();

    // A submenu per group, each a grid of its emoji: they come from the catalog, so they're made here, not in the
    // designer
    private void AddEmojiGroups()
    {
        ((ToolStripDropDownMenu)EmojiMenu.DropDown).ShowImageMargin = false;

        foreach (EmojiCategoryModel category in EmojiCatalog.Categories)
        {
            var palette = new EmojiPaletteControl { Emojis = category.Emojis };
            palette.EmojiPicked += EmojiPalette_EmojiPicked;
            _emojiPalettes.Add(palette);

            var group = new ToolStripMenuItem(category.Name);
            ((ToolStripDropDownMenu)group.DropDown).ShowImageMargin = false;
            group.DropDownItems.Add(new ToolStripControlHost(palette) { AutoSize = true });
            EmojiMenu.DropDownItems.Add(group);
        }
    }

    // An item per language, from the list in Ui, so they're made here too
    private void AddCodeLanguages()
    {
        ((ToolStripDropDownMenu)CodeBlockMenu.DropDown).ShowImageMargin = false;

        foreach (NoteCodeLanguageModel language in NoteCodeBlocks.Languages)
        {
            var item = new ToolStripMenuItem(language.Title) { Tag = language.Name };
            item.Click += CodeLanguageItem_Click;
            CodeBlockMenu.DropDownItems.Add(item);
        }
    }

    // The emoji shown on the Emoji button, drawn at the monitor's scaling
    private void FollowDpi(int dpi)
    {
        Image? old = EmojiMenu.Image;
        EmojiMenu.Image = new Bitmap(ColorEmojiRenderer.Render(EmojiCatalog.DefaultEmoji, 16 * dpi / 96));
        old?.Dispose();
    }

    private void EmojiPalette_EmojiPicked(object? sender, string emoji)
    {
        EmojiMenu.HideDropDown();

        if (Editor is NoteTextControl editor)
        {
            editor.InsertText(emoji);
            editor.Focus();
            EmojiInserted?.Invoke(this, emoji);
        }
    }

    private void CodeLanguageItem_Click(object? sender, EventArgs e)
    {
        if (sender is ToolStripItem { Tag: string language } && Editor is NoteTextControl editor)
        {
            editor.InsertCodeBlock(language);
            editor.Focus();
        }
    }

    private void ZoomInItem_Click(object? sender, EventArgs e) => ZoomRequested?.Invoke(this, NoteZoomStep.In);

    private void ZoomOutItem_Click(object? sender, EventArgs e) => ZoomRequested?.Invoke(this, NoteZoomStep.Out);

    private void ResetZoomItem_Click(object? sender, EventArgs e) =>
        ZoomRequested?.Invoke(this, NoteZoomStep.Reset);

    // A step a notch; a touchpad sends a notch in small parts
    private void Editor_ZoomWheeled(object? sender, int delta)
    {
        _zoomWheel += delta;

        while (Math.Abs(_zoomWheel) >= 120)
        {
            ZoomRequested?.Invoke(this, _zoomWheel > 0 ? NoteZoomStep.In : NoteZoomStep.Out);
            _zoomWheel -= Math.Sign(_zoomWheel) * 120;
        }
    }

    private void WordWrapItem_Click(object? sender, EventArgs e) =>
        WordWrapToggled?.Invoke(this, EventArgs.Empty);

    private void LineNumbersItem_Click(object? sender, EventArgs e) =>
        LineNumbersToggled?.Invoke(this, EventArgs.Empty);

    private void PreviewBox_PageLinkClicked(object? sender, string target) => PreviewLinkClicked?.Invoke(this, target);

    private void FindBox_TextChanged(object? sender, EventArgs e)
    {
        if (FindBar.Visible)
        {
            FindChanged?.Invoke(this, FindOf(FindBox.Text, MatchCaseButton.Checked));
        }
    }

    private void FindBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            FindStepRequested?.Invoke(this, e.Shift ? -1 : 1);
        }
    }

    private void FindPreviousButton_Click(object? sender, EventArgs e) => FindStepRequested?.Invoke(this, -1);

    private void FindNextButton_Click(object? sender, EventArgs e) => FindStepRequested?.Invoke(this, 1);

    private void MatchCaseButton_Click(object? sender, EventArgs e) =>
        FindChanged?.Invoke(this, FindOf(FindBox.Text, MatchCaseButton.Checked));

    private void FindCloseButton_Click(object? sender, EventArgs e) => CloseFind();

    // A search a moment after typing stops, not at every letter: it reads every note
    private void SearchBox_TextChanged(object? sender, EventArgs e)
    {
        SearchTimer.Stop();
        SearchTimer.Start();
    }

    private void SearchBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            Search();
        }
        else if (e.KeyCode == Keys.Down && SearchList.Items.Count > 0)
        {
            e.SuppressKeyPress = true;
            SearchList.Focus();
            SearchList.Items[0].Selected = true;
            SearchList.Items[0].Focused = true;
        }
    }

    private void SearchTimer_Tick(object? sender, EventArgs e) => Search();

    private void SearchMatchCaseButton_Click(object? sender, EventArgs e) => Search();

    private void SearchCloseButton_Click(object? sender, EventArgs e) => CloseSearch();

    private void SearchList_MouseClick(object? sender, MouseEventArgs e) => ChooseSelectedHit();

    // Owner-drawn only for its header, dark when the window is: the rows are Windows'
    private void SearchList_DrawColumnHeader(object? sender, DrawListViewColumnHeaderEventArgs e) =>
        DarkColumnHeaders.Draw(e, _isDark, SearchList);

    private void SearchList_DrawItem(object? sender, DrawListViewItemEventArgs e) => e.DrawDefault = true;

    // The text as wide as what the others leave: the header past the last column stays light, Windows' own
    private void FitTextColumn()
    {
        int others = NoteColumn.Width + LineColumn.Width;

        TextColumn.Width = Math.Max(LogicalToDeviceUnits(80), SearchList.ClientSize.Width - others);
    }

    private void SearchList_ClientSizeChanged(object? sender, EventArgs e) => FitTextColumn();

    private void SearchList_ColumnWidthChanged(object? sender, ColumnWidthChangedEventArgs e)
    {
        if (e.ColumnIndex != TextColumn.Index)
        {
            FitTextColumn();
        }
    }

    private void SearchList_DrawSubItem(object? sender, DrawListViewSubItemEventArgs e) => e.DrawDefault = true;

    private void SearchList_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            ChooseSelectedHit();
        }
    }

    private void AutosaveTimer_Tick(object? sender, EventArgs e) => AutosaveDue?.Invoke(this, EventArgs.Empty);

    private void NotesForm_Activated(object? sender, EventArgs e)
    {
        // Not while it closes: its notes' boxes are going
        if (!IsDisposed && !Disposing)
        {
            WindowActivated?.Invoke(this, EventArgs.Empty);
        }
    }

    private void NotesForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        // Its normal size, also while it's maximized or minimized
        Size size = WindowState == FormWindowState.Normal ? Size : RestoreBounds.Size;
        var closing = new NotesClosingModel(
            new NotesWindowModel(size.Width, size.Height, WindowState == FormWindowState.Maximized),
            e.CloseReason == CloseReason.UserClosing);

        WindowClosing?.Invoke(this, closing);
        e.Cancel = closing.Cancel;

        if (!e.Cancel)
        {
            AutosaveTimer.Stop();
            SearchTimer.Stop();
            PreviewTimer.Stop();
        }
    }
}
