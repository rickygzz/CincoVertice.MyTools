using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Structs;
using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;
using CincoVertice.MyTools.Ui.Win.Help.Models;
using CincoVertice.MyTools.Ui.Win.Help.Services;

namespace CincoVertice.MyTools.Ui.Win.Help;

/// <summary>
///     A Markdown page shown formatted (<see cref="MarkdownRtfWriter" />), read only: the help window's page and the
///     notes' preview. Laid out again as wide as it is when its width changes (or when its owner says, with
///     <see cref="LaysOutWhenResized" /> off), kept where it's scrolled to when the page changes, its links clicked
///     with the hand over them, and its headings' places kept for going to them.
/// </summary>
public class MarkdownPreviewControl : RichTextBox
{
    private const int WM_MOUSEWHEEL = 0x020A;
    private const int MK_CONTROL = 0x0008;
    private const int WheelNotch = 120;

    // Where each link is in the text, once the marks are taken out, and each heading
    private readonly List<(int Start, int Length, string Target)> _links = [];
    private readonly Dictionary<string, int> _anchors = [];

    // The emoji, in the box's positions, and each one's size in points by where it starts, read once laid out
    private readonly List<RichTextEmojiModel> _emojiFound = [];
    private readonly Dictionary<int, float> _emojiPoints = [];
    private readonly RichTextEmojiPainter _emoji;

    private MarkdownDocumentModel? _document;
    private bool _isDark;
    private int _laidOutWidth;
    private bool _isLayingOut;
    private float _zoom = 1;

    // The wheel turned with Ctrl, not a whole notch yet
    private int _wheel;

    public MarkdownPreviewControl()
    {
        ReadOnly = true;
        BorderStyle = BorderStyle.None;
        DetectUrls = false;
        HideSelection = false;
        ScrollBars = RichTextBoxScrollBars.Vertical;
        BackColor = MarkdownRtfWriter.BackgroundOf(isDark: false);
        _emoji = new RichTextEmojiPainter(this, () => _emojiFound, EmojiPointsAt);
    }

    /// <summary>Raised for a click on a link, with its target as written.</summary>
    public event EventHandler<string>? PageLinkClicked;

    /// <summary>
    ///     Raised for the wheel turned with Ctrl, with how far (120 a notch, away from the user above zero), when
    ///     its owner zooms the page; without one, the page zooms itself, a step a notch.
    /// </summary>
    public event EventHandler<int>? ZoomWheeled;

    /// <summary>Where each link of the page starts in the text, how long it is, and where it goes.</summary>
    [System.ComponentModel.Browsable(false)]
    public IReadOnlyList<(int Start, int Length, string Target)> Links => _links;

    /// <summary>
    ///     Whether a change of width lays the page out again at once; off, its owner calls <see cref="LayOutAgain" />
    ///     when it chooses (the help window, once a resize stops).
    /// </summary>
    [System.ComponentModel.DefaultValue(true)]
    public bool LaysOutWhenResized { get; set; } = true;

    /// <summary>
    ///     How large the page shows, 1 as written: RichEdit's zoom, the page laid out again as wide as the box then is,
    ///     and its emoji as large.
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public float Zoom
    {
        get => _zoom;
        set
        {
            if (value != _zoom)
            {
                _zoom = value;
                LayOutAgain();
            }
        }
    }

    /// <summary>Whether the page was laid out as wide as the box is now.</summary>
    [System.ComponentModel.Browsable(false)]
    public bool IsLaidOutAtWidth => ClientSize.Width == _laidOutWidth;

    /// <summary>The first character at the top of the box.</summary>
    [System.ComponentModel.Browsable(false)]
    public int TopPosition => GetCharIndexFromPosition(new Point(1, 1));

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

    /// <summary>The page laid out again, as wide as the box, the same text at the top.</summary>
    public void LayOutAgain()
    {
        if (_document is null)
        {
            return;
        }

        int top = TopPosition;
        LayOut();
        ScrollToPosition(top);
    }

    /// <returns>Where the heading starts in the text; null when the page has no such heading.</returns>
    public int? PositionOf(string anchor) => _anchors.TryGetValue(anchor, out int position) ? position : null;

    /// <summary>The caret at a position, its line at the top of the box, with some lines above it.</summary>
    public void ScrollToPosition(int position, int linesAbove = 0)
    {
        Select(position, 0);
        ScrollLineToTop(position, linesAbove);
    }

    /// <summary>A position's line at the top of the box, with some lines above it; the selection stays.</summary>
    public void ScrollLineToTop(int position, int linesAbove)
    {
        int line = Math.Max(0, GetLineFromCharIndex(position) - linesAbove);
        int top = (int)User32.SendMessage(Handle, User32.EM_GETFIRSTVISIBLELINE, 0, 0);
        User32.SendMessage(Handle, User32.EM_LINESCROLL, 0, line - top);
    }

    /// <returns>Where the link under the point goes; null when there's none.</returns>
    public string? LinkAt(Point point)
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

    /// <returns>Where the link the caret is in goes; null when it's in none.</returns>
    public string? LinkAtCaret()
    {
        int caret = SelectionStart;

        foreach ((int start, int length, string target) in _links)
        {
            if (caret >= start && caret < start + length)
            {
                return target;
            }
        }

        return null;
    }

    /// <summary>Selects the next link after the selection, or the one before it, round to the other end.</summary>
    public void SelectLink(bool forward)
    {
        if (_links.Count == 0)
        {
            return;
        }

        // Past what's selected; with nothing selected, from the caret, so a page that starts with a link starts at it
        int caret = SelectionStart;
        int end = caret + SelectionLength;
        int index = forward
            ? _links.FindIndex(link => link.Start >= end)
            : _links.FindLastIndex(link => link.Start < caret);

        if (index < 0)
        {
            index = forward ? 0 : _links.Count - 1;
        }

        Select(_links[index].Start, _links[index].Length);
        ScrollToCaret();
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);

        // Tables and code boxes are as wide as the page was laid out. Not while laying out, whose texts show and hide the
        // scroll bar: one inside another left the box read only, and the outer one looked for its marks forever
        if (!_isLayingOut && LaysOutWhenResized && !IsLaidOutAtWidth && ClientSize.Width > 0)
        {
            LayOut();
        }
    }

    protected override void OnSelectionChanged(EventArgs e)
    {
        base.OnSelectionChanged(e);

        // RichEdit draws a selection itself, its emoji in black and white
        _emoji.InvalidateShown();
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

    // The page as RTF, as wide as the box, then the marks taken out, kept as where the links and headings are
    private void LayOut()
    {
        if (_document is null || _isLayingOut)
        {
            return;
        }

        _isLayingOut = true;

        var scroll = default(POINT);
        _ = User32.SendMessage(Handle, User32.EM_GETSCROLLPOS, 0, ref scroll);

        // Drawn once, when it's all there; never turned on while hidden, which would show the window behind WinForms'
        // back
        bool isDrawn = User32.IsWindowVisible(Handle);

        if (isDrawn)
        {
            _ = User32.SendMessage(Handle, User32.WM_SETREDRAW, 0, 0);
        }

        try
        {
            ReadOnly = false;

            // Again when the page showed or hid the scroll bar, so it's as wide as the box then is. At most three times:
            // where only the narrower page needs no scroll bar, it goes back and forth, and the third is that one
            for (int pass = 0; pass < 3 && (pass == 0 || !IsLaidOutAtWidth); pass++)
            {
                WritePage(_document);
            }

            _laidOutWidth = ClientSize.Width;
            ReadOnly = true;
            Select(0, 0);
            _ = User32.SendMessage(Handle, User32.EM_SETSCROLLPOS, 0, ref scroll);
        }
        finally
        {
            _isLayingOut = false;

            if (isDrawn)
            {
                _ = User32.SendMessage(Handle, User32.WM_SETREDRAW, 1, 0);
                Invalidate();
            }
        }
    }

    private void WritePage(MarkdownDocumentModel document)
    {
        _laidOutWidth = ClientSize.Width;

        // Some room on the right, as there is on the left
        int pixels = Math.Max(0, _laidOutWidth - LogicalToDeviceUnits(16));
        HelpRtfModel page = MarkdownRtfWriter.Write(document, (int)(pixels * 1440 / PixelsPerInch()), _isDark);
        Rtf = page.Rtf;

        ApplyZoom();

        TakeMarks(page.Marks);
        ReadEmoji();
    }

    // Read first: RichEdit may have put it back to 1 with the new text, and WinForms sets only a change
    private void ApplyZoom()
    {
        if (ZoomFactor != _zoom)
        {
            ZoomFactor = _zoom;
        }
    }

    /// <summary>The scaling WinForms says the box is at, which RichEdit may not draw at; a test gives another.</summary>
    protected virtual int ExpectedDpi => DeviceDpi;

    /// <summary>
    ///     How many pixels RichEdit draws an inch of the page at, zoom included, read from where it puts text two
    ///     inches in: beside a monitor with other scaling, it may draw at another than <see cref="Control.DeviceDpi" />,
    ///     and tables then ran out of the box. It replaces the text, so only while laying out.
    /// </summary>
    private float PixelsPerInch()
    {
        const int inches = 2;
        float expected = ExpectedDpi * _zoom;

        Rtf = @"{\rtf1\pard\li0 a\par\pard\li" + (inches * 1440) + " b}";
        ApplyZoom();

        float measured = (GetPositionFromCharIndex(2).X - GetPositionFromCharIndex(0).X) / (float)inches;

        // As expected but for rounding, or nothing sensible, as in a box narrower than that
        return measured < expected / 3 || Math.Abs((measured / expected) - 1) < 0.02f ? expected : measured;
    }

    protected override void WndProc(ref Message m)
    {
        // Emoji in color over RichEdit's black and white ones
        if (m.Msg == RichTextEmojiPainter.WM_PAINT)
        {
            Message message = m;
            _emoji.Paint(() => base.WndProc(ref message));
            m = message;

            return;
        }

        // Never RichEdit's own zoom, which leaves tables and code boxes as wide as they were, out of the box
        if (m.Msg == WM_MOUSEWHEEL && (((long)m.WParam & MK_CONTROL) != 0 || (ModifierKeys & Keys.Control) != 0))
        {
            int delta = (short)((long)m.WParam >> 16);

            if (ZoomWheeled is not null)
            {
                ZoomWheeled(this, delta);
            }
            else
            {
                ZoomByWheel(delta);
            }

            return;
        }

        base.WndProc(ref m);
    }

    // A step a notch; a touchpad sends a notch in small parts
    private void ZoomByWheel(int delta)
    {
        _wheel += delta;

        while (Math.Abs(_wheel) >= WheelNotch)
        {
            NoteZoomStep step = _wheel > 0 ? NoteZoomStep.In : NoteZoomStep.Out;
            Zoom = NoteZoom.Of((int)Math.Round(_zoom * 100), step) / 100f;
            _wheel -= Math.Sign(_wheel) * WheelNotch;
        }
    }

    private float EmojiPointsAt(int index) =>
        (_emojiPoints.TryGetValue(index, out float points) ? points : Font.SizeInPoints) * _zoom;

    // Where each emoji is, found by RichEdit (tables make its positions differ from Text's indexes), and its size,
    // which the page's RTF gave it: read by selecting it, so only while laying out
    private void ReadEmoji()
    {
        _emojiFound.Clear();
        _emojiPoints.Clear();

        string text = Text;
        int from = 0;

        foreach (EmojiRangeModel emoji in EmojiText.Find(text))
        {
            string value = text.Substring(emoji.Start, emoji.Length);
            int at = Find(value, from, RichTextBoxFinds.MatchCase | RichTextBoxFinds.NoHighlight);

            if (at < 0)
            {
                continue;
            }

            Select(at, emoji.Length);
            _emojiFound.Add(new RichTextEmojiModel(at, emoji.Length, value));

            // RichTextBox makes a font each time it's asked
            using Font? font = SelectionFont;
            _emojiPoints[at] = font?.SizeInPoints ?? Font.SizeInPoints;
            from = at + emoji.Length;
        }

        _emoji.Forget();
    }

    private void TakeMarks(IReadOnlyList<HelpRtfMarkModel> marks)
    {
        _links.Clear();
        _anchors.Clear();

        foreach ((HelpRtfMarkModel item, int position) in marks.Zip(MarkdownRtfWriter.TakeMarks(this)))
        {
            if (item.Link is not null)
            {
                _links.Add((position, item.Length, item.Link));
            }
            else if (item.Anchor is not null)
            {
                _anchors.TryAdd(item.Anchor, position);
            }
        }
    }
}
