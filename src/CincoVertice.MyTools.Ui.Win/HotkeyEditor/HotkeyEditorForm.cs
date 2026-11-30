using CincoVertice.Common.WinApi.Helpers;
using CincoVertice.MyTools.Ui.HotkeyEditor.Models;
using CincoVertice.MyTools.Ui.HotkeyEditor.Services;
using CincoVertice.MyTools.Ui.HotkeyEditor.Views;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.HotkeyEditor.Services;

namespace CincoVertice.MyTools.Ui.Win.HotkeyEditor;

/// <summary>
///     The hotkeys window: shows what <see cref="Ui.HotkeyEditor.Presenters.HotkeyEditorPresenter"/> gives, and while
///     it waits for a shortcut, takes every key pressed (<see cref="ProcessCmdKey"/>), Alt and Tab included, as one.
/// </summary>
public partial class HotkeyEditorForm : Form, IHotkeyEditorView
{
    private const TextFormatFlags CellFlags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
        | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    // The lists collapsed: kept while the rows are shown again, as after each change
    private readonly HashSet<HotkeyCategory> _collapsed = [];
    private IReadOnlyList<HotkeyRowModel> _rows = [];
    private HotkeyRowModel? _capturing;
    private bool _isDark;
    private Font? _titleFont;

    public HotkeyEditorForm()
        : this(DarkMode.IsOn())
    {
    }

    /// <param name="isDark">Dark, whatever Windows' mode is; for the tests.</param>
    internal HotkeyEditorForm(bool isDark)
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        DpiFollower.Attach(this, _ => { });
        _isDark = isDark;
        ApplyColors();
        EnableButtons();
    }

    public event EventHandler<HotkeyRowModel>? AssignRequested;

    public event EventHandler<HotkeyRowModel>? RemoveRequested;

    public event EventHandler<string>? ShortcutPressed;

    public event EventHandler? CaptureCancelled;

    public event EventHandler? EditAsTextRequested;

    public event EventHandler? RefreshNeeded;

    public event EventHandler? ThemeToggled;

    public bool IsDark => _isDark;

    /// <summary>The list, for the tests.</summary>
    internal ListView List => ActionsList;

    /// <summary>The status line, for the tests.</summary>
    internal string StatusText => StatusLabel.Text ?? string.Empty;

    /// <summary>The line shown while waiting for a shortcut; null when not waiting. For the tests.</summary>
    internal string? CaptureText => CaptureLabel.Visible ? CaptureLabel.Text : null;

    /// <summary>A key pressed, as the window gets it; for the tests.</summary>
    internal bool Press(Keys keyData)
    {
        Message message = default;

        return ProcessCmdKey(ref message, keyData);
    }

    /// <summary>A key pressed in the list, as Enter or Delete; for the tests.</summary>
    internal void PressInList(Keys key) => ActionsList_KeyDown(ActionsList, new KeyEventArgs(key));

    private HotkeyRowModel? Selected =>
        ActionsList.SelectedItems.Count > 0 ? ActionsList.SelectedItems[0].Tag as HotkeyRowModel : null;

    /// <summary>A list's title row, which the window draws in bold on a band; for the tests.</summary>
    internal static bool IsTitle(ListViewItem item) => item.Tag is HotkeyCategory;

    public void ShowRows(IReadOnlyList<HotkeyRowModel> rows, HotkeyRowModel? selected = null)
    {
        HotkeyRowModel? keep = selected ?? Selected;

        _rows = rows;
        Fill(keep, keepTitle: null);
    }

    public void ShowTheme(bool isDark)
    {
        if (isDark == _isDark)
        {
            return;
        }

        _isDark = isDark;
        ApplyColors();

        if (IsHandleCreated)
        {
            ApplyWindowTheme();
        }

        Invalidate(invalidateChildren: true);
    }

    /// <summary>Opens a list collapsed, or collapses it; for the tests, as a click on its title does.</summary>
    internal void ToggleList(HotkeyCategory category)
    {
        if (!_collapsed.Remove(category))
        {
            _collapsed.Add(category);
        }

        // The row selected stays so, unless it's in the list collapsed: then its title is
        HotkeyRowModel? keep = Selected is { } row && row.Category != category ? row : null;
        Fill(keep, keep is null ? category : null);
    }

    // Each list: its title, then its rows unless it's collapsed
    private void Fill(HotkeyRowModel? keep, HotkeyCategory? keepTitle)
    {
        int top = ActionsList.TopItem?.Index ?? 0;
        ListViewItem? chosen = null;

        ActionsList.BeginUpdate();
        ActionsList.Items.Clear();

        foreach (HotkeyCategory category in Enum.GetValues<HotkeyCategory>())
        {
            List<HotkeyRowModel> inIt = [.. _rows.Where(row => row.Category == category)];

            if (inIt.Count == 0)
            {
                continue;
            }

            int assigned = inIt.Count(row => row.Shortcut is not null);
            ListViewItem title = ItemOf(
                category,
                $"{HotkeyCategories.TitleOf(category)}   {inIt.Count}, {assigned} with a shortcut");
            ActionsList.Items.Add(title);

            if (category == keepTitle)
            {
                chosen = title;
            }

            if (_collapsed.Contains(category))
            {
                continue;
            }

            foreach (HotkeyRowModel row in inIt)
            {
                ListViewItem item = ItemOf(
                    row,
                    row.ActionName,
                    row.Shortcut ?? "none",
                    row.Argument ?? string.Empty,
                    row.Description,
                    row.DefaultShortcut ?? "none");
                item.ToolTipText = row.Problem ?? string.Empty;
                ActionsList.Items.Add(item);

                if (keep is not null && row.ActionName == keep.ActionName && row.Argument == keep.Argument)
                {
                    chosen = item;
                }
            }
        }

        if (chosen is not null)
        {
            chosen.Selected = true;
            chosen.Focused = true;
        }

        if (ActionsList.Items.Count > 0)
        {
            ActionsList.TopItem = ActionsList.Items[Math.Min(top, ActionsList.Items.Count - 1)];
        }

        ActionsList.EndUpdate();
        FitLastColumn();
        chosen?.EnsureVisible();
        EnableButtons();
    }

    // The last column takes the rest of the width: the header past the columns is Windows' own, white when dark
    private void FitLastColumn()
    {
        int others = ActionsList.Columns.Cast<ColumnHeader>().Where(column => column != DefaultColumn)
            .Sum(column => column.Width);

        DefaultColumn.Width = Math.Max(LogicalToDeviceUnits(80), ActionsList.ClientSize.Width - others);
    }

    private void ActionsList_ClientSizeChanged(object? sender, EventArgs e) => FitLastColumn();

    private void ActionsList_ColumnWidthChanged(object? sender, ColumnWidthChangedEventArgs e)
    {
        if (e.ColumnIndex != DefaultColumn.Index)
        {
            FitLastColumn();
        }
    }

    private static ListViewItem ItemOf(object tag, string text, params string[] cells)
    {
        var item = new ListViewItem(text) { Tag = tag };

        // A title has its cells too, empty: the list asks to draw each
        foreach (string cell in cells.Length > 0 ? cells : ["", "", "", ""])
        {
            item.SubItems.Add(cell);
        }

        return item;
    }

    public void ShowCapturing(HotkeyRowModel? row)
    {
        _capturing = row;
        CaptureLabel.Text = row is null
            ? string.Empty
            : $"Press the shortcut for {row.ActionName}{(row.Argument is null ? "" : $" ({row.Argument})")}...   "
                + "Esc cancels";
        CaptureLabel.Visible = row is not null;
        ActionsList.Enabled = row is null;
        Tools.Enabled = row is null;
    }

    public void ShowStatus(string text, bool isProblem = false)
    {
        StatusLabel.Text = text;
        StatusLabel.Tag = isProblem;
        StatusLabel.ForeColor = isProblem ? ProblemColor : TextColor;
    }

    /// <summary>
    ///     Windows draws the title bar, scroll bars and column header; dark, it's told so once they're there.
    /// </summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        if (_isDark)
        {
            ApplyWindowTheme();
        }
    }

    private Color TextColor => _isDark ? DarkColorTable.Text : SystemColors.WindowText;

    private Color DimColor => _isDark ? Color.FromArgb(140, 140, 140) : SystemColors.GrayText;

    private Color ProblemColor => _isDark ? Color.FromArgb(244, 112, 112) : Color.Firebrick;

    private Color ListBack => _isDark ? Color.FromArgb(30, 30, 30) : SystemColors.Window;

    private Color SelectedBack => _isDark ? Color.FromArgb(38, 79, 120) : Color.FromArgb(204, 228, 247);

    private Color TitleBack => _isDark ? Color.FromArgb(50, 56, 66) : Color.FromArgb(225, 235, 247);

    private Color TitleText => _isDark ? Color.FromArgb(235, 240, 248) : Color.FromArgb(0, 51, 102);

    private static Color TitleLine => Color.FromArgb(0, 120, 212);

    private void ApplyWindowTheme()
    {
        DarkMode.UseDarkTitleBar(Handle, _isDark);
        DarkMode.UseDarkListView(ActionsList.Handle, _isDark);
    }

    // The bars and the list; the rows draw themselves with the colors above
    private void ApplyColors()
    {
        Color back = _isDark ? DarkColorTable.Background : SystemColors.Control;
        Color text = _isDark ? DarkColorTable.Text : SystemColors.ControlText;

        BackColor = back;

        foreach (ToolStrip strip in new ToolStrip[] { Tools, Status })
        {
            if (_isDark)
            {
                strip.Renderer = new DarkToolStripRenderer();
            }
            else
            {
                strip.RenderMode = ToolStripRenderMode.ManagerRenderMode;
            }

            strip.BackColor = back;
            strip.ForeColor = text;
        }

        ThemeButton.Text = _isDark ? "&Light" : "&Dark";
        ThemeButton.ToolTipText = _isDark ? "Show the window in light colors" : "Show the window in dark colors";
        StatusLabel.ForeColor = StatusLabel.Tag is true ? ProblemColor : TextColor;
        ActionsList.BackColor = ListBack;
        ActionsList.ForeColor = TextColor;
    }

    private Font TitleFont
    {
        get
        {
            // Made again when the list's font changes, as on a monitor with other scaling
            if (_titleFont is null || _titleFont.Size != ActionsList.Font.Size)
            {
                _titleFont?.Dispose();
                _titleFont = new Font(ActionsList.Font, FontStyle.Bold);
            }

            return _titleFont;
        }
    }

    // A list's title: across the whole row, bold on its band, with its arrow and a line under it
    private void DrawTitle(Graphics graphics, ListViewItem item, Rectangle row)
    {
        var band = new Rectangle(0, row.Y, Math.Max(row.Right, ActionsList.ClientSize.Width), row.Height);
        bool isCollapsed = item.Tag is HotkeyCategory category && _collapsed.Contains(category);
        int padding = LogicalToDeviceUnits(6);

        using (var brush = new SolidBrush(item.Selected ? SelectedBack : TitleBack))
        {
            graphics.FillRectangle(brush, band);
        }

        using (var pen = new Pen(TitleLine, LogicalToDeviceUnits(2)))
        {
            graphics.DrawLine(pen, band.Left, band.Bottom - 1, band.Right, band.Bottom - 1);
        }

        var text = Rectangle.FromLTRB(band.Left + padding, band.Top, band.Right - padding, band.Bottom);
        string title = $"{(isCollapsed ? "▸" : "▾")}  {item.Text}";
        TextRenderer.DrawText(graphics, title, TitleFont, text, TitleText, CellFlags);
    }

    // Windows' own, light; dark, its theme draws the text dark too, so drawn here
    private void ActionsList_DrawColumnHeader(object? sender, DrawListViewColumnHeaderEventArgs e)
    {
        if (!_isDark || e.Header is null)
        {
            e.DrawDefault = true;

            return;
        }

        using (var back = new SolidBrush(Color.FromArgb(45, 45, 48)))
        {
            e.Graphics.FillRectangle(back, e.Bounds);
        }

        using (var line = new Pen(Color.FromArgb(70, 70, 74)))
        {
            e.Graphics.DrawLine(line, e.Bounds.Right - 1, e.Bounds.Top + 4, e.Bounds.Right - 1, e.Bounds.Bottom - 4);
            e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        }

        int padding = LogicalToDeviceUnits(6);
        var text = Rectangle.FromLTRB(e.Bounds.Left + padding, e.Bounds.Top, e.Bounds.Right - padding, e.Bounds.Bottom);
        TextRenderer.DrawText(e.Graphics, e.Header.Text, ActionsList.Font, text, DarkColorTable.Text, CellFlags);
    }

    private void ActionsList_DrawItem(object? sender, DrawListViewItemEventArgs e)
    {
        if (IsTitle(e.Item))
        {
            DrawTitle(e.Graphics, e.Item, e.Bounds);
        }
    }

    // A row's cell: its text on the list's color or the selection's; "none" dim, a shortcut that doesn't work red
    private void ActionsList_DrawSubItem(object? sender, DrawListViewSubItemEventArgs e)
    {
        if (e.Item is null || IsTitle(e.Item) || e.SubItem is null || e.Item.Tag is not HotkeyRowModel row)
        {
            return;
        }

        using (var brush = new SolidBrush(e.Item.Selected ? SelectedBack : ListBack))
        {
            e.Graphics.FillRectangle(brush, e.Bounds);
        }

        Color color = e.ColumnIndex switch
        {
            1 when row.Shortcut is null => DimColor,
            1 when row.Problem is not null => ProblemColor,
            4 when row.DefaultShortcut is null => DimColor,
            _ => TextColor,
        };
        int padding = LogicalToDeviceUnits(e.ColumnIndex == 0 ? 4 : 6);
        var text = Rectangle.FromLTRB(e.Bounds.Left + padding, e.Bounds.Top, e.Bounds.Right - 2, e.Bounds.Bottom);
        TextRenderer.DrawText(e.Graphics, e.SubItem.Text, ActionsList.Font, text, color, CellFlags);
    }

    // A click on a title collapses or opens its list; not the second of a double-click, which would undo it
    private void ActionsList_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && e.Clicks == 1
            && ActionsList.GetItemAt(e.X, e.Y) is { Tag: HotkeyCategory category })
        {
            BeginInvoke(() => ToggleList(category));
        }
    }

    private void ThemeButton_Click(object? sender, EventArgs e) => ThemeToggled?.Invoke(this, EventArgs.Empty);

    public bool AskReplace(string shortcut, string otherAction) =>
        MessageBox.Show(
            this,
            $"{shortcut} is {otherAction}'s hotkey. Give it to this action, and take it from {otherAction}?",
            "Hotkeys",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    // While waiting, every key is the shortcut's, or Esc: none does what it would otherwise
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_capturing is null)
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        bool isWinDown = ShortcutCapture.IsWinDown();

        if (keyData == Keys.Escape && !isWinDown)
        {
            CaptureCancelled?.Invoke(this, EventArgs.Empty);
        }
        else if (ShortcutCapture.TextOf(keyData, isWinDown) is string shortcut)
        {
            ShortcutPressed?.Invoke(this, shortcut);
        }

        return true;
    }

    private void EnableButtons()
    {
        AssignButton.Enabled = Selected is not null;
        RemoveButton.Enabled = Selected?.Shortcut is not null;
    }

    private void Assign()
    {
        if (Selected is { } row)
        {
            AssignRequested?.Invoke(this, row);
        }
    }

    private void Remove()
    {
        if (Selected is { Shortcut: not null } row)
        {
            RemoveRequested?.Invoke(this, row);
        }
    }

    private void AssignButton_Click(object? sender, EventArgs e) => Assign();

    private void RemoveButton_Click(object? sender, EventArgs e) => Remove();

    private void EditAsTextButton_Click(object? sender, EventArgs e) =>
        EditAsTextRequested?.Invoke(this, EventArgs.Empty);

    private void ActionsList_SelectedIndexChanged(object? sender, EventArgs e) => EnableButtons();

    private void ActionsList_DoubleClick(object? sender, EventArgs e) => Assign();

    private void ActionsList_KeyDown(object? sender, KeyEventArgs e)
    {
        // On a title: Enter or Space collapses or opens its list, Left collapses it and Right opens it
        if (ActionsList.SelectedItems.Count > 0 && ActionsList.SelectedItems[0].Tag is HotkeyCategory category
            && (e.KeyCode is Keys.Enter or Keys.Space
                || (e.KeyCode == Keys.Left && !_collapsed.Contains(category))
                || (e.KeyCode == Keys.Right && _collapsed.Contains(category))))
        {
            ToggleList(category);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Enter)
        {
            Assign();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Delete)
        {
            Remove();
            e.Handled = true;
        }
    }

    private void HotkeyEditorForm_Activated(object? sender, EventArgs e) =>
        RefreshNeeded?.Invoke(this, EventArgs.Empty);

    // Waiting with the hotkeys off would leave them off while the user is elsewhere
    private void HotkeyEditorForm_Deactivate(object? sender, EventArgs e)
    {
        if (_capturing is not null)
        {
            CaptureCancelled?.Invoke(this, EventArgs.Empty);
        }
    }

    private void HotkeyEditorForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_capturing is not null)
        {
            CaptureCancelled?.Invoke(this, EventArgs.Empty);
        }
    }
}
