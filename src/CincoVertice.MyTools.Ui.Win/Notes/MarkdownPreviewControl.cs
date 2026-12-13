using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Structs;
using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Win.Help.Models;
using CincoVertice.MyTools.Ui.Win.Help.Services;

namespace CincoVertice.MyTools.Ui.Win.Notes;

/// <summary>
///     A Markdown page shown formatted, as the help window shows the guide (<see cref="MarkdownRtfWriter" />), read
///     only: laid out again as wide as it is when its width changes, kept where it's scrolled to when the page changes,
///     and its links clicked with the hand over them.
/// </summary>
public class MarkdownPreviewControl : RichTextBox
{
    private const uint EM_GETSCROLLPOS = 0x04DD;
    private const uint EM_SETSCROLLPOS = 0x04DE;

    // Where each link is in the text, once the marks are taken out
    private readonly List<(int Start, int Length, string Target)> _links = [];

    private MarkdownDocumentModel? _document;
    private bool _isDark;
    private int _laidOutWidth;

    public MarkdownPreviewControl()
    {
        ReadOnly = true;
        BorderStyle = BorderStyle.None;
        DetectUrls = false;
        HideSelection = false;
        ScrollBars = RichTextBoxScrollBars.Vertical;
        BackColor = MarkdownRtfWriter.BackgroundOf(isDark: false);
    }

    /// <summary>Raised for a click on a link, with its target as written.</summary>
    public event EventHandler<string>? PageLinkClicked;

    /// <summary>The links laid out, for tests.</summary>
    internal IReadOnlyList<(int Start, int Length, string Target)> Links => _links;

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool IsDark
    {
        get => _isDark;
        set
        {
            _isDark = value;
            BackColor = MarkdownRtfWriter.BackgroundOf(value);
            LayOut();
        }
    }

    /// <summary>Shows a page, where the one before was scrolled to.</summary>
    public void ShowDocument(MarkdownDocumentModel document)
    {
        _document = document;
        LayOut();
    }

    /// <returns>Where the link under the point goes; null when there's none.</returns>
    internal string? LinkAt(Point point)
    {
        if (_links.Count == 0)
        {
            return null;
        }

        int index = GetCharIndexFromPosition(point);

        foreach ((int start, int length, string target) in _links)
        {
            if (index < start || index >= start + length)
            {
                continue;
            }

            // The nearest character can be past the end of the line, where nothing is
            Point left = GetPositionFromCharIndex(index);
            Point next = GetPositionFromCharIndex(index + 1);
            int right = next.Y == left.Y && next.X > left.X ? next.X : left.X + LogicalToDeviceUnits(12);

            return point.X >= left.X - 1 && point.X <= right && point.Y >= left.Y ? target : null;
        }

        return null;
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);

        // Tables and code boxes are as wide as the page was laid out
        if (ClientSize.Width != _laidOutWidth && ClientSize.Width > 0)
        {
            LayOut();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        Cursor cursor = e.Button == MouseButtons.None && LinkAt(e.Location) is not null ? Cursors.Hand : Cursors.IBeam;

        if (Cursor != cursor)
        {
            Cursor = cursor;
        }
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);

        // A click, not the end of selecting text
        if (mevent.Button == MouseButtons.Left && SelectionLength == 0 && LinkAt(mevent.Location) is string target)
        {
            PageLinkClicked?.Invoke(this, target);
        }
    }

    // The page as RTF, as wide as the box, then the marks taken out, kept as where the links are
    private void LayOut()
    {
        if (_document is null)
        {
            return;
        }

        _laidOutWidth = ClientSize.Width;

        // Some room on the right, as there is on the left
        int pixels = Math.Max(0, ClientSize.Width - LogicalToDeviceUnits(16));
        HelpRtfModel page = MarkdownRtfWriter.Write(_document, pixels * 1440 / DeviceDpi, _isDark);
        var scroll = default(POINT);
        _ = User32.SendMessage(Handle, EM_GETSCROLLPOS, 0, ref scroll);
        bool isDrawn = User32.IsWindowVisible(Handle);

        if (isDrawn)
        {
            _ = User32.SendMessage(Handle, User32.WM_SETREDRAW, 0, 0);
        }

        try
        {
            ReadOnly = false;
            Rtf = page.Rtf;
            TakeMarks(page.Marks);
            ReadOnly = true;
            Select(0, 0);
            _ = User32.SendMessage(Handle, EM_SETSCROLLPOS, 0, ref scroll);
        }
        finally
        {
            if (isDrawn)
            {
                _ = User32.SendMessage(Handle, User32.WM_SETREDRAW, 1, 0);
                Invalidate();
            }
        }
    }

    private void TakeMarks(IReadOnlyList<HelpRtfMarkModel> marks)
    {
        _links.Clear();
        string mark = MarkdownRtfWriter.Mark.ToString();
        int from = 0;

        foreach (HelpRtfMarkModel item in marks)
        {
            int position = Find(mark, from, RichTextBoxFinds.MatchCase | RichTextBoxFinds.NoHighlight);

            if (position < 0)
            {
                break;
            }

            Select(position, 1);
            SelectedText = string.Empty;
            from = position;

            if (item.Link is not null)
            {
                _links.Add((position, item.Length, item.Link));
            }
        }
    }
}
