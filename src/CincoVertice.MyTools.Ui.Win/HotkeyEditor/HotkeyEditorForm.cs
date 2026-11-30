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
    private readonly Dictionary<HotkeyCategory, ListViewGroup> _groups = [];
    private HotkeyRowModel? _capturing;

    public HotkeyEditorForm()
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        DpiFollower.Attach(this, _ => { });

        // A list per category, each with its title, that can be collapsed; made once, so it stays as the user left it
        foreach (HotkeyCategory category in Enum.GetValues<HotkeyCategory>())
        {
            var group = new ListViewGroup(HotkeyCategories.TitleOf(category))
            {
                CollapsedState = ListViewGroupCollapsedState.Expanded,
            };

            _groups[category] = group;
            ActionsList.Groups.Add(group);
        }

        EnableButtons();
    }

    public event EventHandler<HotkeyRowModel>? AssignRequested;

    public event EventHandler<HotkeyRowModel>? RemoveRequested;

    public event EventHandler<string>? ShortcutPressed;

    public event EventHandler? CaptureCancelled;

    public event EventHandler? EditAsTextRequested;

    public event EventHandler? RefreshNeeded;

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

    public void ShowRows(IReadOnlyList<HotkeyRowModel> rows, HotkeyRowModel? selected = null)
    {
        HotkeyRowModel? keep = selected ?? Selected;
        int top = ActionsList.TopItem?.Index ?? 0;

        ActionsList.BeginUpdate();
        ActionsList.Items.Clear();

        foreach (HotkeyRowModel row in rows)
        {
            var item = new ListViewItem(row.ActionName)
            {
                Tag = row,
                UseItemStyleForSubItems = false,
                Group = _groups[row.Category],
            };
            ListViewItem.ListViewSubItem shortcut = item.SubItems.Add(row.Shortcut ?? "none");
            item.SubItems.Add(row.Argument ?? string.Empty);
            item.SubItems.Add(row.Description);
            item.SubItems.Add(row.DefaultShortcut ?? "none");

            if (row.Shortcut is null)
            {
                shortcut.ForeColor = SystemColors.GrayText;
            }
            else if (row.Problem is not null)
            {
                shortcut.ForeColor = Color.Firebrick;
                item.ToolTipText = row.Problem;
            }

            ActionsList.Items.Add(item);
        }

        // Its title, with how many it has and how many of them have a shortcut
        foreach ((HotkeyCategory category, ListViewGroup group) in _groups)
        {
            List<HotkeyRowModel> inIt = [.. rows.Where(row => row.Category == category)];
            int assigned = inIt.Count(row => row.Shortcut is not null);

            group.Header = $"{HotkeyCategories.TitleOf(category)} ({inIt.Count}, {assigned} with a shortcut)";
        }

        ListViewItem? chosen = ActionsList.Items.Cast<ListViewItem>().FirstOrDefault(item =>
            keep is not null && item.Tag is HotkeyRowModel row && row.ActionName == keep.ActionName
            && row.Argument == keep.Argument);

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
        chosen?.EnsureVisible();
        EnableButtons();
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
        StatusLabel.ForeColor = isProblem ? Color.Firebrick : SystemColors.ControlText;
    }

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
        if (e.KeyCode == Keys.Enter)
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
