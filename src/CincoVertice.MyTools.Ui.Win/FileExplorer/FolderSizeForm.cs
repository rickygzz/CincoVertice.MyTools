using CincoVertice.Common.WinApi.Helpers;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.FileExplorer.Views;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer;

/// <summary>
///     What takes the space in a folder: its folders and files with their size and a bar for their part, the largest
///     first. <see cref="Ui.FileExplorer.Presenters.FolderSizePresenter" /> decides everything; this only shows it.
/// </summary>
public partial class FolderSizeForm : Form, IFolderSizeView
{
    private const TextFormatFlags CellFlags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix
        | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

    private readonly ShellIcons _icons = new();
    private readonly bool _isDark;
    private bool _isMeasuring;

    /// <param name="isDark">The file explorer's look when it's opened.</param>
    public FolderSizeForm(bool isDark)
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        _isDark = isDark;

        new ToolbarIcons
        {
            { UpButton, ToolbarGlyphs.Up },
            { RefreshButton, ToolbarGlyphs.Refresh },
            { StopButton, ToolbarGlyphs.Stop },
            { LargestButton, ToolbarGlyphs.Sort },
        }.Attach(this);
        SizesList.SmallImageList = _icons.Images;
        DpiFollower.Attach(this, FollowDpi);
        ApplyColors();
        Disposed += (_, _) => _icons.Dispose();
    }

    public event EventHandler<FolderSizeRowModel>? RowOpened;

    public event EventHandler<FolderSizeRowModel>? RowShown;

    public event EventHandler? UpRequested;

    public event EventHandler? RefreshRequested;

    public event EventHandler? StopRequested;

    public event EventHandler<bool>? LargestFilesToggled;

    /// <summary>The rows shown, by their cells; for the tests.</summary>
    internal IReadOnlyList<string> RowTexts =>
    [
        .. SizesList.Items.Cast<ListViewItem>()
            .Select(item => string.Join(" | ", item.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(cell => cell.Text))),
    ];

    internal string StatusText => StatusLabel.Text ?? string.Empty;

    private FolderSizeRowModel? SelectedRow =>
        SizesList.SelectedItems.Count > 0 ? (FolderSizeRowModel)SizesList.SelectedItems[0].Tag! : null;

    private Color TextColor => _isDark ? DarkColorTable.Text : SystemColors.WindowText;

    private Color SelectedBack => _isDark ? Color.FromArgb(38, 79, 120) : Color.FromArgb(204, 228, 247);

    private Color BarColor => _isDark ? Color.FromArgb(58, 124, 190) : Color.FromArgb(108, 172, 228);

    private Color BarBack => _isDark ? Color.FromArgb(55, 55, 58) : Color.FromArgb(232, 232, 232);

    public void ShowFolder(string path, bool canGoUp)
    {
        PathLabel.Text = path.Replace("&", "&&", StringComparison.Ordinal);
        Text = $"{FileAddress.TitleOf(path)} - Folder sizes";
        UpButton.Enabled = canGoUp;
    }

    public void ShowRows(IReadOnlyList<FolderSizeRowModel> rows, string? selected)
    {
        SizesList.BeginUpdate();
        SizesList.Items.Clear();
        SizesList.Items.AddRange([.. rows.Select(ItemOf)]);
        SizesList.EndUpdate();

        if (rows.Count > 0)
        {
            int index = Math.Max(rows.ToList().FindIndex(row => row.Path == selected), 0);
            SizesList.Items[index].Selected = true;
            SizesList.Items[index].Focused = true;
            SizesList.EnsureVisible(index);
        }
    }

    public void ShowLargestFiles(bool isOn) => LargestButton.Checked = isOn;

    public void ShowMeasuring(bool isMeasuring)
    {
        _isMeasuring = isMeasuring;
        StopButton.Enabled = isMeasuring;
        RefreshButton.Enabled = !isMeasuring;

        if (isMeasuring)
        {
            UpButton.Enabled = false;
        }
        else
        {
            SizesList.Focus();
        }
    }

    public void ShowStatus(string text) => StatusLabel.Text = text;

    /// <summary>Opens a row as a double click does; for the tests.</summary>
    internal void OpenRow(int index) => RowOpened?.Invoke(this, (FolderSizeRowModel)SizesList.Items[index].Tag!);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkMode.UseDarkTitleBar(Handle, _isDark);
        DarkMode.UseDarkListView(SizesList.Handle, _isDark);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Back:
            case Keys.Alt | Keys.Up:
                UpRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.F5:
                RefreshRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Escape when _isMeasuring:
                StopRequested?.Invoke(this, EventArgs.Empty);
                return true;
            case Keys.Enter when SizesList.Focused && SelectedRow is FolderSizeRowModel row:
                RowOpened?.Invoke(this, row);
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    private ListViewItem ItemOf(FolderSizeRowModel row)
    {
        var item = new ListViewItem(
        [
            row.Name,
            FileSizeText.Of(row.Size),
            row.Part.ToString("P1"),
            row.Files?.ToString("N0") ?? string.Empty,
        ])
        {
            Tag = row,
            ImageIndex = row.Path.Length == 0 ? -1 : IconOf(row),
        };

        return item;
    }

    private int IconOf(FolderSizeRowModel row) => _icons.IndexOf(
        new FileEntryModel(Path.GetFileName(row.Path), row.Path, row.IsFolder, row.Size, default), ownIcon: false);

    private void FollowDpi(int dpi)
    {
        _icons.Resize(DpiFollower.Scaled(16, dpi));

        foreach (ListViewItem item in SizesList.Items)
        {
            if (item.Tag is FolderSizeRowModel { Path.Length: > 0 } row)
            {
                item.ImageIndex = IconOf(row);
            }
        }
    }

    private void ApplyColors()
    {
        BackColor = _isDark ? DarkColorTable.Background : SystemColors.Control;
        DarkToolStrips.Apply(_isDark, Tools, StatusBar, RowMenu);
        SizesList.BackColor = DarkColorTable.BoxOf(_isDark);
        SizesList.ForeColor = TextColor;
    }

    private void SizesList_DrawColumnHeader(object? sender, DrawListViewColumnHeaderEventArgs e) =>
        DarkColumnHeaders.Draw(e, _isDark, SizesList);

    // The name with its icon, the numbers to the right, and the part as a bar with its percentage over it
    private void SizesList_DrawSubItem(object? sender, DrawListViewSubItemEventArgs e)
    {
        if (e.Item?.Tag is not FolderSizeRowModel row || e.SubItem is null)
        {
            return;
        }

        using (var back = new SolidBrush(e.Item.Selected ? SelectedBack : SizesList.BackColor))
        {
            e.Graphics.FillRectangle(back, e.Bounds);
        }

        int padding = LogicalToDeviceUnits(6);
        var text = Rectangle.FromLTRB(e.Bounds.Left + padding, e.Bounds.Top, e.Bounds.Right - padding, e.Bounds.Bottom);
        TextFormatFlags side = TextFormatFlags.Right;

        if (e.ColumnIndex == NameColumn.Index)
        {
            Size icon = _icons.Images.ImageSize;

            if (e.Item.ImageIndex >= 0)
            {
                _icons.Images.Draw(
                    e.Graphics, text.Left, e.Bounds.Top + (e.Bounds.Height - icon.Height) / 2, e.Item.ImageIndex);
            }

            text = Rectangle.FromLTRB(text.Left + icon.Width + padding, text.Top, text.Right, text.Bottom);
            side = TextFormatFlags.Left;
        }
        else if (e.ColumnIndex == PartColumn.Index)
        {
            int number = LogicalToDeviceUnits(56);
            var bar = Rectangle.FromLTRB(
                text.Left, text.Top + padding / 2, Math.Max(text.Right - number, text.Left), text.Bottom - padding / 2);

            using var empty = new SolidBrush(BarBack);
            using var full = new SolidBrush(BarColor);
            e.Graphics.FillRectangle(empty, bar);
            e.Graphics.FillRectangle(full, bar with { Width = (int)Math.Round(bar.Width * row.Part) });
        }

        TextRenderer.DrawText(e.Graphics, e.SubItem.Text, SizesList.Font, text, TextColor, CellFlags | side);
    }

    private void SizesList_DoubleClick(object? sender, EventArgs e)
    {
        if (SelectedRow is FolderSizeRowModel row)
        {
            RowOpened?.Invoke(this, row);
        }
    }

    private void RowMenu_Opening(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = SelectedRow is not { Path.Length: > 0 };
        OpenItem.Visible = SelectedRow is { IsFolder: true };
    }

    private void OpenItem_Click(object? sender, EventArgs e) => SizesList_DoubleClick(sender, e);

    private void ShowItem_Click(object? sender, EventArgs e)
    {
        if (SelectedRow is FolderSizeRowModel row)
        {
            RowShown?.Invoke(this, row);
        }
    }

    private void UpButton_Click(object? sender, EventArgs e) => UpRequested?.Invoke(this, EventArgs.Empty);

    private void RefreshButton_Click(object? sender, EventArgs e) => RefreshRequested?.Invoke(this, EventArgs.Empty);

    private void StopButton_Click(object? sender, EventArgs e) => StopRequested?.Invoke(this, EventArgs.Empty);

    private void LargestButton_Click(object? sender, EventArgs e) =>
        LargestFilesToggled?.Invoke(this, LargestButton.Checked);
}
