using System.ComponentModel;
using System.Globalization;
using CincoVertice.Common.WinApi.Helpers;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.Notes;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer;

/// <summary>
///     A pane of the file explorer: its tabs, its path (buttons, or a box to type one in) and its folder's list. The
///     list is virtual: a row is made only when it shows, so a folder of thousands shows at once. It only shows what
///     it's given and says what the user did, with its pane's number.
/// </summary>
public partial class FilePaneControl : UserControl
{
    private static readonly string[] ColumnTitles = ["Name", "Date modified", "Type", "Size"];

    private IReadOnlyList<FileEntryModel> _entries = [];
    private FileFolderModel? _folder;
    private ShellIcons? _icons;
    private bool _ownIcons;
    private bool _isSetting;
    private bool _isActive;
    private bool _isDark;
    private bool _isEditingName;

    // The tab pressed, while it may be dragged to another place, and where the press was on the tab bar
    private int _draggedTab = -1;
    private Point _pressedAt;

    // The tab right-clicked, which the tab menu is for
    private int _menuTab;

    // The list's zoom in percent, and the font it was given for it
    private int _zoom = 100;
    private Font? _zoomFont;

    public FilePaneControl()
    {
        InitializeComponent();
        new ToolbarIcons
        {
            { NewTabButton, ToolbarGlyphs.Add },
            { NewTabItem, ToolbarGlyphs.Add },
            { DuplicateTabItem, ToolbarGlyphs.Copy },
            { CloseTabItem, ToolbarGlyphs.Close },
        }.Attach(this);
    }

    /// <summary>Raised when the pane is clicked or gets the keys.</summary>
    public event EventHandler? PaneEntered;

    public event EventHandler<FileAddressModel>? NavigateRequested;

    public event EventHandler<FilePathsModel>? OpenRequested;

    public event EventHandler<FilePathsModel>? SelectionChanged;

    public event EventHandler<FileSortRequestModel>? SortRequested;

    public event EventHandler<FileRenameModel>? RenameRequested;

    public event EventHandler<FileDropModel>? FilesDropped;

    public event EventHandler<FileTabModel>? TabChosen;

    public event EventHandler<FileTabModel>? TabCloseRequested;

    public event EventHandler<FileTabModel>? TabDuplicateRequested;

    /// <summary>Raised to copy the path of a tab's folder.</summary>
    public event EventHandler<FilePathsModel>? CopyPathRequested;

    /// <summary>Raised to add a tab's folder to the favorites.</summary>
    public event EventHandler<string>? FavoriteAdded;

    public event EventHandler<string>? FavoriteRemoved;

    /// <summary>Raised when a tab was dragged to another place; its button has moved already.</summary>
    public event EventHandler<FileTabMoveModel>? TabMoved;

    /// <summary>Raised for the wheel turned over the list with Ctrl held: how far, as a wheel says it.</summary>
    public event EventHandler<int>? ZoomWheeled;

    public event EventHandler<int>? NewTabRequested;

    /// <summary>Raised when the path bar wants a folder's subfolders, for <see cref="ShowSubfolders" />.</summary>
    public event EventHandler<string>? SubfoldersRequested;

    /// <summary>Raised for a right-click in the list, at that point of the screen, the click's row selected.</summary>
    public event EventHandler<Point>? ContextMenuRequested;

    /// <summary>Which pane this is: 0 the left, 1 the right.</summary>
    [DefaultValue(0)]
    public int Pane { get; set; }

    /// <summary>The favorite folders, for the tab menu to offer adding a tab's or removing it.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<string> Favorites { get; set; } = [];

    /// <summary>The folder shown.</summary>
    public string Folder => _folder?.Folder ?? string.Empty;

    /// <summary>The icons and type names, shared by both panes and the tree.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ShellIcons? Icons
    {
        get => _icons;
        set
        {
            _icons = value;
            List.SmallImageList = value?.Images;
        }
    }

    public IReadOnlyList<string> SelectedPaths =>
        [
            .. List.SelectedIndices.Cast<int>()
                .Where(index => index < _entries.Count)
                .Select(index => _entries[index].Path),
        ];

    /// <summary>The tab bar, which the window colors with its toolbars.</summary>
    public ToolStrip Tabs => TabStrip;

    /// <summary>Whether the list or the address box has the keys.</summary>
    public bool HasKeys => List.Focused || AddressBox.Focused;

    public bool IsAddressFocused => AddressBox.Focused;

    /// <summary>Whether the list has the keys; not while a name is edited in it, which has them then.</summary>
    public bool IsListFocused => List.Focused && !_isEditingName;

    /// <summary>Whether a name is being edited in the list, which then has the keys a text box has.</summary>
    public bool IsEditingName => _isEditingName;

    /// <summary>Whether the pane is the one in use: a colored line across its top, when two show.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsActive
    {
        get => _isActive;
        set
        {
            _isActive = value;
            ShowActiveMark();
        }
    }

    /// <summary>The names the list shows, in order; for tests.</summary>
    internal IReadOnlyList<string> Names => [.. _entries.Select(entry => entry.Name)];

    /// <summary>The place in the image list of the icon an entry shows; for tests.</summary>
    internal int IconOf(string name) =>
        List.Items[_entries.Select(entry => entry.Name).ToList().IndexOf(name)].ImageIndex;

    /// <summary>The tabs' titles; for tests.</summary>
    internal IReadOnlyList<string> TabTitles =>
        [.. TabButtons.Select(button => (button.Text ?? string.Empty).Replace("&&", "&", StringComparison.Ordinal))];

    /// <summary>The numbers the tabs show, null for none; for tests.</summary>
    internal IReadOnlyList<string?> TabNumbers => [.. TabButtons.Select(button => button.Number)];

    /// <summary>The tab marked as shown; for tests.</summary>
    internal int MarkedTab => TabButtons.ToList().FindIndex(button => button.Checked);

    // The notes' tabs, numbered as theirs; the strip's other item is the + button
    private List<NoteTabButton> TabButtons => [.. TabStrip.Items.OfType<NoteTabButton>()];

    internal string AddressText => AddressBox.Text;

    public void ShowTabs(IReadOnlyList<string> folders, int shown)
    {
        _draggedTab = -1;

        foreach (ToolStripItem old in TabButtons)
        {
            TabStrip.Items.Remove(old);
            old.Dispose();
        }

        for (int index = 0; index < folders.Count; index++)
        {
            string title = FileAddress.TitleOf(folders[index]);
            var button = new NoteTabButton(title.Replace("&", "&&", StringComparison.Ordinal))
            {
                // Its folder, which moves with it when it's dragged
                Tag = folders[index],
                Checked = index == shown,
                Number = NoteTabButton.NumberOf(index),
                ToolTipText = "Drag to move; middle-click or Ctrl+W to close; right-click for more; "
                    + "Ctrl and its number to show it",
            };

            // Made for each list of tabs, so wired here: the designer never sees them
            button.Click += TabButton_Click;
            button.MouseDown += TabButton_MouseDown;
            button.MouseMove += TabButton_MouseMove;
            button.MouseUp += TabButton_MouseUp;
            TabStrip.Items.Insert(index, button);
        }
    }

    /// <summary>
    ///     The list at a zoom: its text and columns scaled from what they have, so a monitor's scaling, which WinForms
    ///     applies to them too, keeps the ratio. Its rows follow the font and the icons the window sizes.
    /// </summary>
    public void ShowZoom(int percent)
    {
        if (percent == _zoom)
        {
            return;
        }

        float ratio = (float)percent / _zoom;
        Font font = List.Font;
        _zoomFont = FontSwap.Of(List, _zoomFont, new Font(font.FontFamily, font.Size * ratio, font.Style, font.Unit));

        foreach (ColumnHeader column in List.Columns)
        {
            column.Width = (int)Math.Round(column.Width * ratio);
        }

        _zoom = percent;
    }

    /// <summary>The list's font size, in points; for tests.</summary>
    internal float ListFontSize => List.Font.SizeInPoints;

    /// <summary>Marks a tab as the one shown, as a click on it does.</summary>
    public void MarkTab(int index)
    {
        List<NoteTabButton> buttons = TabButtons;

        for (int i = 0; i < buttons.Count; i++)
        {
            buttons[i].Checked = i == index;
        }
    }

    public void ShowFolder(FileFolderModel folder)
    {
        bool isOtherFolder = _folder is null || !FileAddress.AreSame(_folder.Folder, folder.Folder);

        _folder = folder;
        _entries = folder.Entries;
        _ownIcons = folder.Entries.Count(ShellIcons.HasOwnIcon) <= ShellIcons.MaxOwnIcons;

        PathBar.Folder = folder.Folder;

        if (!AddressBox.Focused)
        {
            AddressBox.Text = folder.Folder;
        }

        ShowSortMark(folder.Sort);

        var indexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int index = 0; index < _entries.Count; index++)
        {
            indexes[_entries[index].Path] = index;
        }

        _isSetting = true;
        List.BeginUpdate();

        try
        {
            List.SelectedIndices.Clear();
            List.VirtualListSize = _entries.Count;

            foreach (string path in folder.Selected)
            {
                if (indexes.TryGetValue(path, out int index))
                {
                    List.SelectedIndices.Add(index);
                }
            }

            if (folder.Focused is string focused && indexes.TryGetValue(focused, out int focusedIndex))
            {
                List.Items[focusedIndex].Focused = true;
                List.EnsureVisible(focusedIndex);
            }
            else if (isOtherFolder && _entries.Count > 0)
            {
                // A new folder starts at its top, with the keys on its first row
                List.Items[0].Focused = true;
                List.EnsureVisible(0);
            }

            List.Invalidate();
        }
        finally
        {
            List.EndUpdate();
            _isSetting = false;
        }
    }

    public void StartRename(string path)
    {
        int index = IndexOf(path);

        if (index >= 0)
        {
            List.Focus();
            List.EnsureVisible(index);
            List.Items[index].BeginEdit();
        }
    }

    /// <summary>Starts editing the name of the row with the keys, as F2 does.</summary>
    public void StartRenameFocused()
    {
        if (List.FocusedItem is ListViewItem item && List.SelectedIndices.Contains(item.Index))
        {
            item.BeginEdit();
        }
        else if (List.SelectedIndices.Count > 0)
        {
            List.Items[List.SelectedIndices[0]].BeginEdit();
        }
    }

    public void SelectAll()
    {
        List.BeginUpdate();

        try
        {
            for (int index = 0; index < _entries.Count; index++)
            {
                List.SelectedIndices.Add(index);
            }
        }
        finally
        {
            List.EndUpdate();
        }
    }

    /// <summary>Shows the box to type a path in, instead of the path's buttons, with the path selected.</summary>
    public void FocusAddress()
    {
        AddressBox.Text = Folder;
        AddressBox.Visible = true;
        PathBar.Visible = false;
        AddressBox.Focus();
        AddressBox.SelectAll();
    }

    /// <summary>The subfolders the path bar asked for with <see cref="SubfoldersRequested" />.</summary>
    public void ShowSubfolders(string folder, IReadOnlyList<string> subfolders) =>
        PathBar.ShowSubfolders(folder, subfolders);

    /// <summary>The drives, which the path bar lists from its first folder.</summary>
    public void ShowRoots(IReadOnlyList<string> roots) => PathBar.Roots = roots;

    /// <summary>The path bar, for the tests.</summary>
    internal PathBarControl PathButtons => PathBar;

    public void FocusList() => List.Focus();

    /// <summary>
    ///     Where a menu opened with the keyboard goes: under the row with the keys, or at the list's corner.
    /// </summary>
    public Point MenuPoint()
    {
        if (List.FocusedItem is ListViewItem item && List.SelectedIndices.Contains(item.Index))
        {
            Rectangle bounds = item.GetBounds(ItemBoundsPortion.Label);

            return List.PointToScreen(new Point(bounds.Left, bounds.Bottom));
        }

        return List.PointToScreen(new Point(List.LogicalToDeviceUnits(20), List.LogicalToDeviceUnits(30)));
    }

    public void ApplyColors(bool isDark)
    {
        _isDark = isDark;

        Color box = DarkColorTable.BoxOf(isDark);
        Color text = isDark ? DarkColorTable.Text : SystemColors.WindowText;

        BackColor = isDark ? DarkColorTable.Background : SystemColors.Control;
        List.BackColor = box;
        List.ForeColor = text;
        AddressBox.BackColor = box;
        AddressBox.ForeColor = text;
        AddressBox.BorderStyle = isDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
        PathBar.IsDark = isDark;
        DarkToolStrips.Apply(isDark, TabMenu);
        ShowActiveMark();

        if (List.IsHandleCreated)
        {
            DarkMode.UseDarkListView(List.Handle, isDark);
        }

        List.Invalidate();
    }

    /// <summary>Asks the rows for their icons again: the icons were made again at another size.</summary>
    public void RefreshIcons() => List.Invalidate();

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkMode.UseDarkListView(List.Handle, _isDark);
    }

    private int IndexOf(string path)
    {
        for (int index = 0; index < _entries.Count; index++)
        {
            if (string.Equals(_entries[index].Path, path, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    private void ShowActiveMark() =>
        ActiveMark.BackColor = _isActive
            ? (_isDark ? Color.FromArgb(0, 120, 215) : SystemColors.Highlight)
            : (_isDark ? DarkColorTable.Background : SystemColors.Control);

    private void ShowSortMark(FileSortModel sort)
    {
        for (int column = 0; column < List.Columns.Count; column++)
        {
            string mark = column == (int)sort.Column ? (sort.IsDescending ? "  ▾" : "  ▴") : string.Empty;
            List.Columns[column].Text = ColumnTitles[column] + mark;
        }
    }

    private FilePathsModel Selection => new(Pane, SelectedPaths);

    // The folder under a point of the screen, for a drop on it; null over a file or empty space
    /// <summary>Whether all the paths are folders this list shows.</summary>
    public bool AreAllFolders(IReadOnlyList<string> paths)
    {
        var folders = new HashSet<string>(
            _entries.Where(entry => entry.IsFolder).Select(entry => entry.Path), StringComparer.OrdinalIgnoreCase);

        return paths.Count > 0 && paths.All(folders.Contains);
    }

    private string? FolderAt(Point screen)
    {
        ListViewItem? item = List.HitTest(List.PointToClient(screen)).Item;

        return item is not null && item.Index < _entries.Count && _entries[item.Index].IsFolder
            ? _entries[item.Index].Path
            : null;
    }

    private static string[]? DroppedPaths(DragEventArgs e) =>
        e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths ? paths : null;

    private void NewTabButton_Click(object? sender, EventArgs e) => NewTabRequested?.Invoke(this, Pane);

    // A click shows the tab (one just dragged too, as in a browser)
    private void TabButton_Click(object? sender, EventArgs e)
    {
        if (sender is NoteTabButton button && TabButtons.IndexOf(button) is int tab and >= 0)
        {
            MarkTab(tab);
            TabChosen?.Invoke(this, new FileTabModel(Pane, tab));
        }
    }

    // A middle click closes it, a right one shows its menu; any release ends a drag
    private void TabButton_MouseUp(object? sender, MouseEventArgs e)
    {
        _draggedTab = -1;

        if (sender is not NoteTabButton button || TabButtons.IndexOf(button) is not (int tab and >= 0))
        {
            return;
        }

        if (e.Button == MouseButtons.Middle)
        {
            TabCloseRequested?.Invoke(this, new FileTabModel(Pane, tab));
        }
        else if (e.Button == MouseButtons.Right)
        {
            PrepareTabMenu(tab);
            TabMenu.Show(Cursor.Position);
        }
    }

    /// <summary>The menu of a tab right-clicked; for tests.</summary>
    internal ContextMenuStrip TabsMenu => TabMenu;

    /// <summary>Makes the tab menu this tab's: the last one can't be closed, and a favorite can be removed, not added.</summary>
    internal ContextMenuStrip PrepareTabMenu(int tab)
    {
        _menuTab = tab;
        CloseTabItem.Enabled = TabButtons.Count > 1;

        bool isFavorite = Favorites.Any(favorite => FileAddress.AreSame(favorite, MenuFolder));
        AddTabFavoriteItem.Visible = !isFavorite;
        RemoveTabFavoriteItem.Visible = isFavorite;

        return TabMenu;
    }

    private void DuplicateTabItem_Click(object? sender, EventArgs e) =>
        TabDuplicateRequested?.Invoke(this, new FileTabModel(Pane, _menuTab));

    // The folder of the tab the menu is for
    private string MenuFolder => (string)TabButtons[_menuTab].Tag!;

    private void CopyTabPathItem_Click(object? sender, EventArgs e) =>
        CopyPathRequested?.Invoke(this, new FilePathsModel(Pane, [MenuFolder]));

    private void AddTabFavoriteItem_Click(object? sender, EventArgs e) => FavoriteAdded?.Invoke(this, MenuFolder);

    private void RemoveTabFavoriteItem_Click(object? sender, EventArgs e) =>
        FavoriteRemoved?.Invoke(this, MenuFolder);

    private void CloseTabItem_Click(object? sender, EventArgs e) =>
        TabCloseRequested?.Invoke(this, new FileTabModel(Pane, _menuTab));

    // A ToolStrip raises its own mouse events only away from its items: a press on a tab is the button's, and moves
    // are the button's under the mouse. Both are followed, in the strip's own coordinates, from the pointer.
    private void TabButton_MouseDown(object? sender, MouseEventArgs e)
    {
        _draggedTab = e.Button == MouseButtons.Left && sender is NoteTabButton button
            ? TabButtons.IndexOf(button)
            : -1;
        _pressedAt = TabStrip.PointToClient(Cursor.Position);
    }

    private void TabButton_MouseMove(object? sender, MouseEventArgs e) => DragTabToPointer();

    private void TabStrip_MouseMove(object? sender, MouseEventArgs e) => DragTabToPointer();

    private void TabStrip_MouseUp(object? sender, MouseEventArgs e) => _draggedTab = -1;

    // Dragged over another tab, the tab takes its place at once, as the notes' tabs do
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
        List<NoteTabButton> buttons = TabButtons;

        if (Math.Abs(pointer.X - _pressedAt.X) >= SystemInformation.DragSize.Width
            && TabStrip.GetItemAt(pointer.X, _pressedAt.Y) is NoteTabButton over
            && buttons.IndexOf(over) is int target and >= 0
            && target != _draggedTab)
        {
            MoveTab(_draggedTab, target);
            _draggedTab = target;
        }
    }

    /// <summary>Moves a tab's button to another place, renumbering them, as a drag does.</summary>
    internal void MoveTab(int from, int to)
    {
        List<NoteTabButton> buttons = TabButtons;

        if (from == to || from < 0 || to < 0 || from >= buttons.Count || to >= buttons.Count)
        {
            return;
        }

        NoteTabButton button = buttons[from];
        TabStrip.Items.Remove(button);
        TabStrip.Items.Insert(to, button);
        buttons = TabButtons;

        for (int index = 0; index < buttons.Count; index++)
        {
            buttons[index].Number = NoteTabButton.NumberOf(index);
        }

        TabMoved?.Invoke(this, new FileTabMoveModel(Pane, from, to));
    }

    private void AddressBox_Enter(object? sender, EventArgs e) => PaneEntered?.Invoke(this, EventArgs.Empty);

    // Typing done or left: the path's buttons again
    private void AddressBox_Leave(object? sender, EventArgs e)
    {
        PathBar.Visible = true;
        AddressBox.Visible = false;
    }

    private void PathBar_FolderChosen(object? sender, FileAddressModel e) =>
        NavigateRequested?.Invoke(this, e with { Pane = Pane });

    private void PathBar_EditRequested(object? sender, EventArgs e) => FocusAddress();

    private void PathBar_SubfoldersRequested(object? sender, string e)
    {
        PaneEntered?.Invoke(this, EventArgs.Empty);
        SubfoldersRequested?.Invoke(this, e);
    }

    private void AddressBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            NavigateRequested?.Invoke(this, new FileAddressModel(Pane, AddressBox.Text, e.Control));
            List.Focus();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            AddressBox.Text = Folder;
            List.Focus();
        }
    }

    private void List_Enter(object? sender, EventArgs e) => PaneEntered?.Invoke(this, EventArgs.Empty);

    private void List_RetrieveVirtualItem(object? sender, RetrieveVirtualItemEventArgs e)
    {
        if (e.ItemIndex >= _entries.Count)
        {
            e.Item = new ListViewItem(string.Empty);

            return;
        }

        FileEntryModel entry = _entries[e.ItemIndex];
        var item = new ListViewItem(entry.Name, _icons?.IndexOf(entry, _ownIcons) ?? -1);

        item.SubItems.Add(entry.Modified.ToString("g", CultureInfo.CurrentCulture));
        item.SubItems.Add(_icons?.TypeOf(entry) ?? entry.Extension);
        item.SubItems.Add(entry.Size is long size ? FileSizeText.Of(size) : string.Empty);

        if (entry.IsHidden)
        {
            item.ForeColor = _isDark ? Color.FromArgb(140, 140, 140) : SystemColors.GrayText;
        }

        e.Item = item;
    }

    // Typing a name's first letters goes to it
    private void List_SearchForVirtualItem(object? sender, SearchForVirtualItemEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text) || _entries.Count == 0)
        {
            return;
        }

        for (int step = 0; step < _entries.Count; step++)
        {
            int index = (Math.Max(e.StartIndex, 0) + step) % _entries.Count;

            if (_entries[index].Name.StartsWith(e.Text, StringComparison.CurrentCultureIgnoreCase))
            {
                e.Index = index;

                return;
            }
        }
    }

    private void List_SelectedIndexChanged(object? sender, EventArgs e) => SelectionMoved();

    private void List_VirtualItemsSelectionRangeChanged(
        object? sender, ListViewVirtualItemsSelectionRangeChangedEventArgs e) =>
        SelectionMoved();

    // A selection of many rows changes row by row: told once they're all done
    private void SelectionMoved()
    {
        if (!_isSetting)
        {
            SelectionTimer.Stop();
            SelectionTimer.Start();
        }
    }

    private void SelectionTimer_Tick(object? sender, EventArgs e)
    {
        SelectionTimer.Stop();
        SelectionChanged?.Invoke(this, Selection);
    }

    // Enter or a double-click
    private void List_ItemActivate(object? sender, EventArgs e)
    {
        if (List.SelectedIndices.Count > 0)
        {
            OpenRequested?.Invoke(this, Selection);
        }
    }

    private void List_ColumnClick(object? sender, ColumnClickEventArgs e) =>
        SortRequested?.Invoke(this, new FileSortRequestModel(Pane, (FileSortColumn)e.Column));

    private void List_BeforeLabelEdit(object? sender, LabelEditEventArgs e) => _isEditingName = true;

    // The list keeps the old name until the folder is read again with the new one
    private void List_AfterLabelEdit(object? sender, LabelEditEventArgs e)
    {
        _isEditingName = false;
        e.CancelEdit = true;

        if (e.Label is string label && e.Item >= 0 && e.Item < _entries.Count)
        {
            RenameRequested?.Invoke(this, new FileRenameModel(Pane, _entries[e.Item].Path, label));
        }
    }

    private void List_DrawColumnHeader(object? sender, DrawListViewColumnHeaderEventArgs e) =>
        DarkColumnHeaders.Draw(e, _isDark, List);

    private void List_DrawItem(object? sender, DrawListViewItemEventArgs e) => e.DrawDefault = true;

    private void List_DrawSubItem(object? sender, DrawListViewSubItemEventArgs e) => e.DrawDefault = true;

    // Ctrl and the wheel zoom, as in the notes and Windows Explorer; the list doesn't scroll then
    private void List_MouseWheel(object? sender, MouseEventArgs e)
    {
        bool isZoom = (ModifierKeys & Keys.Control) != 0;

        if (!isZoom && (ModifierKeys & Keys.Shift) == 0)
        {
            return;
        }

        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }

        if (isZoom)
        {
            ZoomWheeled?.Invoke(this, e.Delta);
        }
        else
        {
            ScrollSideways(e.Delta);
        }
    }

    /// <summary>
    ///     Scrolls the list sideways, as Shift and the wheel do: right for a turn towards the user, as far as the same
    ///     turn scrolls up or down.
    /// </summary>
    internal void ScrollSideways(int delta)
    {
        const uint LVM_SCROLL = 0x1014;
        const int notch = 120;
        int lines = SystemInformation.MouseWheelScrollLines is > 0 and int set ? set : 3;

        _ = User32.SendMessage(List.Handle, LVM_SCROLL, -(delta * lines * List.Font.Height / notch), 0);
    }

    /// <summary>Where the first column starts, below zero once scrolled sideways; for tests.</summary>
    internal int ListLeft => List.Items[0].Bounds.Left;

    /// <summary>How wide the columns are together; for tests.</summary>
    internal int ListColumnsWidth => List.Columns.Cast<ColumnHeader>().Sum(column => column.Width);

    private void List_MouseDown(object? sender, MouseEventArgs e)
    {
        PaneEntered?.Invoke(this, EventArgs.Empty);

        // A folder middle-clicked opens in a new tab
        if (e.Button == MouseButtons.Middle && FolderAt(List.PointToScreen(e.Location)) is string folder)
        {
            NavigateRequested?.Invoke(this, new FileAddressModel(Pane, folder, InNewTab: true));
        }
    }

    private void List_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            ContextMenuRequested?.Invoke(this, List.PointToScreen(e.Location));
        }
    }

    private void List_ItemDrag(object? sender, ItemDragEventArgs e)
    {
        IReadOnlyList<string> paths = SelectedPaths;

        if (paths.Count > 0)
        {
            var data = new DataObject(DataFormats.FileDrop, paths.ToArray());
            List.DoDragDrop(data, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link);
        }
    }

    private void List_DragOver(object? sender, DragEventArgs e)
    {
        if (DroppedPaths(e) is not string[] paths || _folder is null)
        {
            e.Effect = DragDropEffects.None;

            return;
        }

        string target = FolderAt(new Point(e.X, e.Y)) ?? _folder.Folder;
        FileDropEffect effect = FileDrops.EffectOf(paths, target, (e.KeyState & 8) != 0, (e.KeyState & 4) != 0);
        DragDropEffects wanted = effect == FileDropEffect.Move ? DragDropEffects.Move : DragDropEffects.Copy;

        e.Effect = FileDrops.CanDrop(paths, target, effect) && e.AllowedEffect.HasFlag(wanted)
            ? wanted
            : DragDropEffects.None;
    }

    // Told after the drop returns, so the program the files came from isn't kept waiting while they're copied
    private void List_DragDrop(object? sender, DragEventArgs e)
    {
        if (DroppedPaths(e) is not string[] paths || e.Effect == DragDropEffects.None)
        {
            return;
        }

        var drop = new FileDropModel(
            Pane,
            paths,
            FolderAt(new Point(e.X, e.Y)),
            IsControlDown: (e.KeyState & 8) != 0,
            IsShiftDown: (e.KeyState & 4) != 0);

        BeginInvoke(() => FilesDropped?.Invoke(this, drop));
    }
}
