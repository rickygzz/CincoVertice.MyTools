using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Views;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Scripting;

namespace CincoVertice.MyTools.Ui.Win.Notes;

/// <summary>
///     The notes window: a tab per note, each a <see cref="NoteTextControl" /> with its own undo and scroll, and
///     where the note shown is kept. <see cref="Ui.Notes.Presenters.NotesPresenter" /> decides everything, saving
///     included: there's no Save.
/// </summary>
public partial class NotesForm : Form, INotesView
{
    private readonly List<NoteTextControl> _editors = [];
    private readonly List<ToolStripButton> _tabButtons = [];
    private int _shown;

    public NotesForm()
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        DpiRescaleOnDrop.Attach(this);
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

    /// <summary>The tabs' titles, for tests.</summary>
    internal IReadOnlyList<string> TabTitles => [.. _tabButtons.Select(button => button.Text ?? string.Empty)];

    /// <summary>The index of the tab shown, for tests.</summary>
    internal int ShownTab => _shown;

    /// <summary>A tab's text box, for tests.</summary>
    internal NoteTextControl EditorOf(int index) => _editors[index];

    internal string Status => StatusLabel.Text ?? string.Empty;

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

    private NoteTextControl? Editor => _shown < _editors.Count ? _editors[_shown] : null;

    public void AddTab(string title, string text, int caret)
    {
        // Its font is the panel's, which WinForms rescales on another monitor
        var editor = new NoteTextControl { Dock = DockStyle.Fill, Visible = false };
        EditorPanel.Controls.Add(editor);
        editor.SetNote(text, caret);
        editor.NoteChanged += Editor_NoteChanged;
        _editors.Add(editor);

        var button = new ToolStripButton(title)
        {
            DisplayStyle = ToolStripItemDisplayStyle.Text,
            ToolTipText = "Middle-click or Ctrl+W to close; Ctrl+Tab for the next tab",
        };
        button.Click += TabButton_Click;
        button.MouseUp += TabButton_MouseUp;
        TabStrip.Items.Add(button);
        _tabButtons.Add(button);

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

        editor.Focus();
        editor.ScrollToCaret();
    }

    public void RemoveTab(int index)
    {
        if (index < 0 || index >= _editors.Count)
        {
            return;
        }

        NoteTextControl editor = _editors[index];
        ToolStripButton button = _tabButtons[index];
        _editors.RemoveAt(index);
        _tabButtons.RemoveAt(index);
        TabStrip.Items.Remove(button);
        button.Dispose();
        EditorPanel.Controls.Remove(editor);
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

    public void ShowError(string message) =>
        MessageBox.Show(this, message, "Notes", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public bool AskCloseUnsaved(string message) =>
        MessageBox.Show(this, message, "Notes", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.N:
            case Keys.Control | Keys.T:
                NewRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Control | Keys.O:
                OpenRequested?.Invoke(this, EventArgs.Empty);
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
        }

        return base.ProcessCmdKey(ref msg, keyData);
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

    private void Editor_NoteChanged(object? sender, EventArgs e)
    {
        if (sender is NoteTextControl editor)
        {
            TextEdited?.Invoke(this, new NoteEditModel(_editors.IndexOf(editor), editor.Text, editor.SelectionStart));
        }
    }

    private void TabButton_Click(object? sender, EventArgs e)
    {
        if (sender is ToolStripButton button)
        {
            ChooseTab(_tabButtons.IndexOf(button));
        }
    }

    private void TabButton_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Middle && sender is ToolStripButton button)
        {
            TabCloseRequested?.Invoke(this, _tabButtons.IndexOf(button));
        }
    }

    private void NewButton_Click(object? sender, EventArgs e) => NewRequested?.Invoke(this, EventArgs.Empty);

    private void OpenButton_Click(object? sender, EventArgs e) => OpenRequested?.Invoke(this, EventArgs.Empty);

    private void RenameButton_Click(object? sender, EventArgs e) => RenameRequested?.Invoke(this, EventArgs.Empty);

    private void CloseTabButton_Click(object? sender, EventArgs e) => TabCloseRequested?.Invoke(this, _shown);

    private void AutosaveTimer_Tick(object? sender, EventArgs e) => AutosaveDue?.Invoke(this, EventArgs.Empty);

    private void NotesForm_Activated(object? sender, EventArgs e) => WindowActivated?.Invoke(this, EventArgs.Empty);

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
        }
    }
}
