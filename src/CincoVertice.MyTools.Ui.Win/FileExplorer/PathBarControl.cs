using System.ComponentModel;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer;

/// <summary>
///     The path of the folder shown as buttons, one per folder: a click lists the folders beside it (the drives for
///     the first), to go to one, a double click goes to the folder itself, a middle click opens it in a new tab, the › after a folder lists its folders, « lists
///     those left out of a long path, and a click on the empty part asks to type a path instead. Lists show their
///     folder of the path ticked. It only draws and says what was chosen.
/// </summary>
public sealed class PathBarControl : Control
{
    private const string Separator = "›";
    private const string Overflow = "«";

    private readonly ContextMenuStrip _menu = new();
    private IReadOnlyList<FileCrumbModel> _crumbs = [];
    private List<Part> _parts = [];
    private Part? _hot;
    private Part? _open;
    private string? _waitingFor;
    private string? _ticked;
    private bool _isDark;

    // The release that ends a double click is no click of its own
    private bool _isDoubleClick;

    public PathBarControl()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw,
            true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        _menu.Closed += Menu_Closed;
    }

    /// <summary>Raised for a folder clicked, or chosen from a list: its path, whether in a new tab (pane 0).</summary>
    public event EventHandler<FileAddressModel>? FolderChosen;

    /// <summary>Raised for a click on the empty part: the path is to be typed.</summary>
    public event EventHandler? EditRequested;

    /// <summary>Raised for a list to show: the folder it lists, given back to <see cref="ShowSubfolders" />.</summary>
    public event EventHandler<string>? SubfoldersRequested;

    private enum PartKind
    {
        Crumb,
        Separator,
        Overflow,
    }

    /// <summary>The folder shown.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Folder
    {
        get => _crumbs.Count > 0 ? _crumbs[^1].Path : string.Empty;
        set
        {
            if (value == Folder)
            {
                return;
            }

            _crumbs = FileCrumbs.Of(value);
            _menu.Close();
            ArrangeParts();
        }
    }

    /// <summary>The drives, which the first folder's list shows.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<string> Roots { get; set; } = [];

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDark
    {
        get => _isDark;
        set
        {
            _isDark = value;
            DarkToolStrips.Apply(value, _menu);
            Invalidate();
        }
    }

    /// <summary>The folders' titles shown as buttons, in order; for the tests.</summary>
    internal IReadOnlyList<string> ShownTitles =>
        [.. _parts.Where(part => part.Kind == PartKind.Crumb).Select(part => _crumbs[part.Index].Title)];

    /// <summary>Whether the « menu holds folders left out; for the tests.</summary>
    internal bool HasOverflow => _parts.Any(part => part.Kind == PartKind.Overflow);

    /// <summary>The list shown: each folder's title, and whether it's ticked; for the tests.</summary>
    internal IReadOnlyList<(string Title, bool IsTicked)> ListShown =>
        _menu.Visible
            ? [.. _menu.Items.OfType<ToolStripMenuItem>().Where(item => item.Tag is string).Select(TitleAndTick)]
            : [];

    /// <summary>The subfolders asked for: shown as the list, if it's still the one waiting for them.</summary>
    public void ShowSubfolders(string folder, IReadOnlyList<string> subfolders)
    {
        if (_waitingFor is null || _open is null || !FileAddress.AreSame(_waitingFor, folder))
        {
            return;
        }

        _waitingFor = null;
        ShowMenu(_open, [.. subfolders.Select(path => new FileCrumbModel(FileAddress.TitleOf(path), path))]);
    }

    /// <summary>Clicks a folder's button, as the mouse would; for the tests.</summary>
    internal void ClickFolder(string title) =>
        ShowBeside(_parts.First(part => part.Kind == PartKind.Crumb && _crumbs[part.Index].Title == title));

    /// <summary>The middle of a folder's button; for the tests.</summary>
    internal Point MiddleOf(string title)
    {
        Rectangle bounds = _parts.First(part => part.Kind == PartKind.Crumb && _crumbs[part.Index].Title == title).Bounds;

        return new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
    }

    /// <summary>Closes the list shown, as Esc would; for the tests.</summary>
    internal void CloseList() => _menu.Close();

    /// <summary>Chooses a folder of the list shown, as a click would; for the tests.</summary>
    internal void ChooseListed(string title)
    {
        string path = (string)_menu.Items.OfType<ToolStripMenuItem>()
            .First(item => TitleAndTick(item).Title == title).Tag!;
        _menu.Close();
        Choose(path, inNewTab: false);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _menu.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ArrangeParts();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        ArrangeParts();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color back = DarkColorTable.BoxOf(_isDark);
        Color text = _isDark ? DarkColorTable.Text : SystemColors.WindowText;
        Color hot = _isDark ? Color.FromArgb(62, 62, 66) : Color.FromArgb(229, 243, 255);
        Color pressed = _isDark ? Color.FromArgb(80, 80, 86) : Color.FromArgb(204, 232, 255);
        Color border = _isDark ? Color.FromArgb(80, 80, 80) : SystemColors.ControlDark;

        e.Graphics.Clear(back);

        foreach (Part part in _parts)
        {
            if (part == _open || part == _hot)
            {
                using var fill = new SolidBrush(part == _open ? pressed : hot);
                e.Graphics.FillRectangle(fill, part.Bounds);
            }

            string title = part.Kind switch
            {
                PartKind.Crumb => _crumbs[part.Index].Title,
                PartKind.Separator => Separator,
                _ => Overflow,
            };
            TextRenderer.DrawText(
                e.Graphics,
                title,
                Font,
                part.Bounds,
                text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix
                    | TextFormatFlags.SingleLine);
        }

        using var pen = new Pen(border);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        SetHot(PartAt(e.Location));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHot(null);
    }

    // The first click asked for the list of the folders beside it, shown or still being read: it goes away
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        _isDoubleClick = e is { Button: MouseButtons.Left, Clicks: 2 }
            && PartAt(e.Location) is { Kind: PartKind.Crumb };

        if (_isDoubleClick)
        {
            string path = _crumbs[PartAt(e.Location)!.Index].Path;

            _menu.Close();
            ForgetList();

            if (path != Folder)
            {
                Choose(path, inNewTab: false);
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (_isDoubleClick)
        {
            _isDoubleClick = false;

            return;
        }

        if (e.Button is not (MouseButtons.Left or MouseButtons.Middle))
        {
            return;
        }

        Part? part = PartAt(e.Location);

        if (part is null)
        {
            if (e.Button == MouseButtons.Left)
            {
                EditRequested?.Invoke(this, EventArgs.Empty);
            }
        }
        else if (part.Kind == PartKind.Crumb && e.Button == MouseButtons.Middle)
        {
            Choose(_crumbs[part.Index].Path, inNewTab: true);
        }
        else if (part.Kind == PartKind.Crumb)
        {
            ShowBeside(part);
        }
        else if (e.Button == MouseButtons.Left && part.Kind == PartKind.Overflow)
        {
            // The folders left out, the nearest first, as Windows Explorer lists them
            _ticked = null;
            ShowMenu(part, [.. _crumbs.Take(FirstShownIndex).Reverse()]);
        }
        else if (e.Button == MouseButtons.Left)
        {
            // The folders in it, the next one of the path ticked
            int next = part.Index + 1;
            Ask(part, _crumbs[part.Index].Path, next < _crumbs.Count ? _crumbs[next].Path : null);
        }
    }

    private static (string Title, bool IsTicked) TitleAndTick(ToolStripMenuItem item) =>
        (item.Text!.Replace("&&", "&", StringComparison.Ordinal), item.Checked);

    // The folders beside a folder of the path, itself ticked: its parent's, or the drives beside a drive
    private void ShowBeside(Part part)
    {
        string path = _crumbs[part.Index].Path;
        string? parent = FileAddress.ParentOf(path);

        if (parent is null)
        {
            _ticked = path;
            ShowMenu(part, [.. Roots.Select(root => new FileCrumbModel(FileCrumbs.TitleOf(root), root))]);
        }
        else
        {
            Ask(part, parent, path);
        }
    }

    // The button shows pressed while the presenter reads the folder; ShowSubfolders then shows the list
    private void Ask(Part part, string folder, string? ticked)
    {
        _menu.Close();
        _open = part;
        _waitingFor = folder;
        _ticked = ticked;
        Invalidate();
        SubfoldersRequested?.Invoke(this, folder);
    }

    private int FirstShownIndex => _parts.FirstOrDefault(part => part.Kind == PartKind.Crumb)?.Index ?? 0;

    // Each folder with its › after it, from the end back to as many as fit; « before them for the others
    private void ArrangeParts()
    {
        int gap = LogicalToDeviceUnits(4);
        int separatorWidth = TextWidth(Separator) + 2 * gap;
        int overflowWidth = TextWidth(Overflow) + 2 * gap;
        int[] widths = [.. _crumbs.Select(crumb => TextWidth(crumb.Title) + 2 * gap + separatorWidth)];
        int available = Width - 2 * gap;
        int first = FileCrumbs.FirstShown(widths, available);

        if (first > 0)
        {
            first = FileCrumbs.FirstShown(widths, available - overflowWidth);
        }

        var inside = new Rectangle(1, 1, Math.Max(Width - 2, 0), Math.Max(Height - 2, 0));
        int x = inside.Left + gap / 2;
        List<Part> parts = [];

        if (first > 0)
        {
            parts.Add(new Part(PartKind.Overflow, -1, new Rectangle(x, inside.Top, overflowWidth, inside.Height)));
            x += overflowWidth;
        }

        for (int index = first; index < _crumbs.Count; index++)
        {
            int width = widths[index] - separatorWidth;
            parts.Add(new Part(PartKind.Crumb, index, new Rectangle(x, inside.Top, width, inside.Height)));
            x += width;
            parts.Add(new Part(PartKind.Separator, index, new Rectangle(x, inside.Top, separatorWidth, inside.Height)));
            x += separatorWidth;
        }

        _parts = parts;
        _hot = null;
        Invalidate();
    }

    private int TextWidth(string text) =>
        TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;

    private Part? PartAt(Point point) => _parts.FirstOrDefault(part => part.Bounds.Contains(point));

    private void SetHot(Part? part)
    {
        if (part != _hot)
        {
            _hot = part;
            Invalidate();
        }
    }

    private void Choose(string path, bool inNewTab) =>
        FolderChosen?.Invoke(this, new FileAddressModel(0, path, inNewTab));

    // A list of folders under a button; at most MaxListed, as a folder of thousands would take long to list
    private void ShowMenu(Part part, IReadOnlyList<FileCrumbModel> folders)
    {
        const int MaxListed = 1000;

        _open = part;
        _menu.Items.Clear();

        foreach (FileCrumbModel folder in folders.Take(MaxListed))
        {
            var item = new ToolStripMenuItem(folder.Title.Replace("&", "&&", StringComparison.Ordinal))
            {
                Tag = folder.Path,
                ToolTipText = folder.Path,
                Checked = _ticked is not null && FileAddress.AreSame(folder.Path, _ticked),
            };
            item.MouseUp += MenuItem_MouseUp;
            _menu.Items.Add(item);
        }

        if (_menu.Items.Count == 0)
        {
            _menu.Items.Add(new ToolStripMenuItem("No folders") { Enabled = false });
        }

        Invalidate();
        _menu.Show(this, new Point(part.Bounds.Left, part.Bounds.Bottom));
    }

    // A click goes there, a middle click opens it in a new tab
    private void MenuItem_MouseUp(object? sender, MouseEventArgs e)
    {
        if (sender is ToolStripMenuItem { Tag: string path } && e.Button is MouseButtons.Left or MouseButtons.Middle)
        {
            _menu.Close();
            Choose(path, inNewTab: e.Button == MouseButtons.Middle);
        }
    }

    private void Menu_Closed(object? sender, ToolStripDropDownClosedEventArgs e) => ForgetList();

    private void ForgetList()
    {
        _open = null;
        _waitingFor = null;
        _ticked = null;
        Invalidate();
    }

    private sealed record Part(PartKind Kind, int Index, Rectangle Bounds);
}
