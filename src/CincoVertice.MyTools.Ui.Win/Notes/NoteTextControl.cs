using System.Drawing.Imaging;
using CincoVertice.Common.Ui.Win.Controls.Rtf;
using CincoVertice.Common.Ui.Win.Controls.Rtf.Core;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.Utils.Highlighting;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Help.Services;
using CincoVertice.MyTools.Ui.Win.Notes.Services;

namespace CincoVertice.MyTools.Ui.Win.Notes;

/// <summary>
///     A note's text, wrapped, its markdown shown as it's typed (<see cref="SetStyles" />): larger headings, bold,
///     italic, code, links, the marks faint. As the code editor (<see cref="UndoableRichTextBox" />), the styles are no
///     step of undo, which it keeps itself, and it takes only plain text, so a paste brings no fonts of its own.
/// </summary>
public class NoteTextControl : UndoableRichTextBox
{
    private const int WM_VSCROLL = 0x0115;
    private const int WM_MOUSEWHEEL = 0x020A;

    private static readonly Palette Light = new(
        Back: SystemColors.Window,
        Text: SystemColors.WindowText,
        Heading: Color.FromArgb(31, 56, 100),
        Code: Color.FromArgb(160, 30, 30),
        CodeBack: Color.FromArgb(240, 240, 240),
        HighlightBack: Color.FromArgb(204, 240, 196),
        Link: Color.FromArgb(0, 102, 204),
        Quote: Color.FromArgb(100, 100, 100),
        Markup: Color.FromArgb(170, 170, 170),
        Match: Color.FromArgb(255, 238, 128),
        CurrentMatch: Color.FromArgb(255, 165, 60));

    private static readonly Palette Dark = new(
        Back: DarkColorTable.Box,
        Text: Color.FromArgb(220, 220, 220),
        Heading: Color.FromArgb(110, 170, 230),
        Code: Color.FromArgb(214, 157, 133),
        CodeBack: Color.FromArgb(45, 45, 45),
        HighlightBack: Color.FromArgb(40, 80, 45),
        Link: Color.FromArgb(90, 160, 230),
        Quote: Color.FromArgb(160, 160, 160),
        Markup: Color.FromArgb(105, 105, 105),
        Match: Color.FromArgb(90, 80, 30),
        CurrentMatch: Color.FromArgb(160, 105, 20));

    private readonly Dictionary<NoteSpanKind, Font> _fonts = [];
    private readonly RichTextEmojiPainter _emoji;
    private readonly NoteListNumberPainter _numbers;

    private IReadOnlyList<NoteSpanModel> _styled = [];
    private IReadOnlyList<NoteRangeModel> _matches = [];
    private int _styledLength;

    // How many rows the text had when last styled
    private int _rows;
    private Palette _palette = Light;

    // Where each line of the text starts, as \n splits it; null until asked for after a change
    private List<int>? _lineStarts;

    public NoteTextControl()
    {
        Multiline = true;
        WordWrap = true;
        ScrollBars = RichTextBoxScrollBars.Vertical;
        DetectUrls = false;
        HideSelection = false;
        AcceptsTab = true;
        BorderStyle = BorderStyle.None;
        _emoji = new RichTextEmojiPainter(this, () => RichTextEmojiPainter.InText(Text), PointsAt);
        _numbers = new NoteListNumberPainter(
            this, () => FontOf(NoteSpanKind.ListMarker), () => _palette.Link, IsOnSelectedLines);
    }

    /// <summary>Raised at each change the user makes, undo included; not for <see cref="SetNote" /> nor styles.</summary>
    public event EventHandler? NoteChanged;

    /// <summary>Raised for a Ctrl+click, with the character clicked, to open the link there if there's one.</summary>
    public event EventHandler<int>? LinkCtrlClicked;

    /// <summary>Raised when what's pasted is a picture, as a PNG file's bytes.</summary>
    public event EventHandler<byte[]>? ImagePasted;

    /// <summary>
    ///     Raised when what shows may have moved: scrolled, typed, styled (a heading is taller), wrapped again; for the line
    ///     numbers beside it.
    /// </summary>
    public event EventHandler? ViewChanged;

    /// <summary>
    ///     Raised for the wheel turned with Ctrl, with how far (120 a notch, away from the user above zero), for the
    ///     window to zoom: RichEdit's own zoom would leave the list numbers and emoji drawn over it at their size.
    /// </summary>
    public event EventHandler<int>? ZoomWheeled;

    /// <summary>Where each line starts, the first at 0: lines as the file has them, not as they wrap.</summary>
    public IReadOnlyList<int> LineStarts
    {
        get
        {
            if (_lineStarts is null)
            {
                string text = Text;
                _lineStarts = [0];

                for (int at = text.IndexOf('\n'); at >= 0; at = text.IndexOf('\n', at + 1))
                {
                    _lineStarts.Add(at + 1);
                }
            }

            return _lineStarts;
        }
    }

    /// <summary>The styles given last, for tests.</summary>
    internal IReadOnlyList<NoteSpanModel> Styles => _styled;

    /// <summary>The matches marked, for tests.</summary>
    internal IReadOnlyList<NoteRangeModel> Matches => _matches;

    /// <summary>Dark colors, or light; every style again in them.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool IsDark
    {
        get => ReferenceEquals(_palette, Dark);
        set
        {
            _palette = value ? Dark : Light;
            BackColor = _palette.Back;
            ForeColor = _palette.Text;
            StyleAgain();
        }
    }

    /// <summary>
    ///     Long lines wrapped at the edge, or kept whole with a bar to scroll sideways. RichTextBox makes its window again
    ///     for either, keeping its text and colors: that's no change of the note, and the caret stays where it was.
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool WrapsLines
    {
        get => WordWrap;
        set
        {
            if (value == WordWrap)
            {
                return;
            }

            int selectionStart = SelectionStart;
            int selectionLength = SelectionLength;

            WithoutRecording(() =>
            {
                WordWrap = value;
                ScrollBars = value ? RichTextBoxScrollBars.Vertical : RichTextBoxScrollBars.Both;
            });

            if (IsHandleCreated)
            {
                Select(selectionStart, selectionLength);
                ScrollToCaret();
            }

            ViewChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Marks where these are, the current one brighter and selected, scrolled to (none for -1); and no longer the
    ///     matches marked before.
    /// </summary>
    public void SetMatches(IReadOnlyList<NoteRangeModel> matches, int current)
    {
        bool selectsCurrent = current >= 0 && current < matches.Count;

        Recolor(
            () =>
            {
                foreach (NoteRangeModel old in _matches)
                {
                    Unmark(old);
                }

                for (int i = 0; i < matches.Count; i++)
                {
                    if (SelectWithin(matches[i]))
                    {
                        SelectionBackColor = i == current ? _palette.CurrentMatch : _palette.Match;
                    }
                }

                _matches = matches;

                if (selectsCurrent)
                {
                    Select(matches[current].Start, matches[current].Length);
                }
            },
            keepsView: !selectsCurrent);

        if (selectsCurrent)
        {
            ScrollToCaret();
        }

        ViewChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Makes a change to the text as typing would: a step of undo, and <see cref="NoteChanged" />.</summary>
    public void ApplyChange(NoteTextChangeModel change)
    {
        int start = Math.Clamp(change.Start, 0, TextLength);

        Select(start, Math.Clamp(change.Length, 0, TextLength - start));
        SelectedText = change.Text;
        int caret = Math.Clamp(change.Caret, 0, TextLength);

        Select(caret, Math.Clamp(change.SelectionLength, 0, TextLength - caret));
    }

    /// <summary>Enter: the next item of a list, or the list ended; false for a plain new line.</summary>
    public bool ContinueList()
    {
        if (SelectionLength > 0 || NoteLists.Enter(Text, SelectionStart) is not NoteTextChangeModel change)
        {
            return false;
        }

        ApplyChange(change);

        return true;
    }

    /// <summary>
    ///     Tab or Shift+Tab in a list: the item a level in or out, numbered again (<see cref="NoteListLevels" />); false
    ///     when it changes nothing, and Tab types a tab.
    /// </summary>
    public bool ShiftListLevel(bool isIndent)
    {
        NoteTextChangeModel? change = isIndent
            ? NoteListLevels.Indent(Text, SelectionStart, SelectionLength)
            : NoteListLevels.Outdent(Text, SelectionStart, SelectionLength);

        if (change is null)
        {
            return false;
        }

        ApplyChange(change);

        return true;
    }

    /// <summary>Ticks or unticks the task on the caret's line, as Ctrl+Enter does.</summary>
    public bool ToggleTask()
    {
        if (NoteTasks.Toggle(Text, SelectionStart, SelectionStart, onBox: false) is not NoteTextChangeModel change)
        {
            return false;
        }

        int selectionLength = SelectionLength;

        ApplyChange(change);
        SelectionLength = selectionLength;

        return true;
    }

    /// <summary>Shows a note's text, its caret there; its undo starts here.</summary>
    public void SetNote(string text, int caret)
    {
        StartText(text);
        _styled = [];
        _styledLength = TextLength;
        Select(Math.Clamp(caret, 0, TextLength), 0);
    }

    /// <summary>Styles the text as given, and the rest plain; only what changed since the styles given last.</summary>
    public void SetStyles(IReadOnlyList<NoteSpanModel> spans)
    {
        if (!IsHandleCreated)
        {
            _ = Handle;
        }

        string text = Text;
        Rectangle restyled = Rectangle.Empty;

        // Only the rows restyled are repainted, and the edited ones: a full repaint at every key blinked the list
        // numbers drawn over the text
        Recolor(
            () =>
            {
                restyled = ApplyStyles(spans, text);
                _styled = spans;
                _styledLength = TextLength;
            },
            repainted: () => restyled.IsEmpty ? EditedRows() : Rectangle.Union(restyled, EditedRows()));

        // Nested numbers as the preview shows them, drawn over the text
        _numbers.Numbers = NoteListNumbers.Find(text, spans);

        ViewChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The clipboard's text, as plain text; or its picture, saved beside the note (<see cref="ImagePasted" />).</summary>
    public override void PasteText()
    {
        if (ReadOnly)
        {
            return;
        }

        if (Clipboard.ContainsText())
        {
            base.PasteText();
        }
        else if (Clipboard.ContainsImage() && Clipboard.GetImage() is Image image)
        {
            using (image)
            {
                using var png = new MemoryStream();
                image.Save(png, System.Drawing.Imaging.ImageFormat.Png);
                ImagePasted?.Invoke(this, png.ToArray());
            }
        }
    }

    /// <summary>Text typed over the selection, the caret after it: an emoji from the toolbar.</summary>
    public void InsertText(string text) =>
        ApplyChange(new NoteTextChangeModel(SelectionStart, SelectionLength, text, SelectionStart + text.Length));

    /// <summary>A code block of a language around the selection, or at the caret (<see cref="NoteCodeBlocks" />).</summary>
    public void InsertCodeBlock(string language) =>
        ApplyChange(NoteCodeBlocks.Insert(Text, SelectionStart, SelectionLength, language));

    /// <summary>Puts a mark at both ends of the selection, as Ctrl+B does with **, keeping what it holds selected.</summary>
    public void WrapSelection(string mark)
    {
        int start = SelectionStart;
        int length = SelectionLength;

        SelectedText = mark + SelectedText + mark;
        Select(start + mark.Length, length);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.B:
                WrapSelection("**");
                return true;

            case Keys.Control | Keys.I:
                WrapSelection("*");
                return true;

            case Keys.Enter:
                return ContinueList();

            // A plain new line: RichEdit's own may be a soft break, which the file would keep as another character
            case Keys.Shift | Keys.Enter:
                SelectedText = "\n";
                return true;

            case Keys.Control | Keys.Enter:
                ToggleTask();
                return true;

            case Keys.Tab:
                return ShiftListLevel(isIndent: true);

            // Never a tab typed, as RichEdit would
            case Keys.Shift | Keys.Tab:
                ShiftListLevel(isIndent: false);
                return true;

            // RichTextBox's own shortcuts for underlining and line spacing: markdown has its own (the alignment ones are
            // turned off by UndoableRichTextBox)
            case Keys.Control | Keys.U:
            case Keys.Control | Keys.Shift | Keys.Oemplus:
            case Keys.Control | Keys.Oemplus:
                return true;

            // Line spacing too; the form, its parent, may want them (the notes window's tabs), but RichEdit never
            case Keys.Control | Keys.D1:
            case Keys.Control | Keys.D2:
            case Keys.Control | Keys.D5:
                _ = base.ProcessCmdKey(ref msg, keyData);
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }


    protected override void WndProc(ref Message m)
    {
        // Emoji in color over RichEdit's black and white ones, and nested list numbers as they show
        if (m.Msg == RichTextEmojiPainter.WM_PAINT)
        {
            PaintBuffered();

            return;
        }

        if (m.Msg == WM_MOUSEWHEEL && (ModifierKeys & Keys.Control) != 0)
        {
            ZoomWheeled?.Invoke(this, (short)((long)m.WParam >> 16));

            return;
        }

        base.WndProc(ref m);

        // Scrolling by the bar or the wheel moves the lines without changing the text or the caret
        if (m.Msg is WM_VSCROLL or WM_MOUSEWHEEL)
        {
            _numbers.Rebase();
            ViewChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // RichEdit, the color emoji and the list numbers drawn on a picture, shown at once: drawn on the window one after
    // the other, the screen showed the digits and the black and white emoji a moment before what covers them, a blink
    // whenever lines were repainted (Backspace joining lines, Enter, the caret going to another line)
    private void PaintBuffered()
    {
        nint window = User32.BeginPaint(Handle, out User32.PAINTSTRUCT paint);

        try
        {
            var painted = Rectangle.Intersect(
                Rectangle.FromLTRB(paint.Paint.Left, paint.Paint.Top, paint.Paint.Right, paint.Paint.Bottom),
                ClientRectangle);

            if (window == 0 || painted.Width <= 0 || painted.Height <= 0)
            {
                return;
            }

            using var canvas = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppRgb);

            using (Graphics graphics = Graphics.FromImage(canvas))
            {
                nint dc = graphics.GetHdc();

                try
                {
                    // Only what's repainted: RichEdit draws only the lines there
                    _ = GDI32.IntersectClipRect(dc, painted.Left, painted.Top, painted.Right, painted.Bottom);
                    _ = User32.SendMessage(
                        Handle, User32.WM_PRINTCLIENT, dc, User32.PRF_CLIENT | User32.PRF_ERASEBKGND);
                }
                finally
                {
                    graphics.ReleaseHdc(dc);
                }
            }

            _emoji.PaintOn(canvas, painted);
            _numbers.PaintOn(canvas, painted);

            using Graphics screen = Graphics.FromHdc(window);

            screen.DrawImage(canvas, painted, painted, GraphicsUnit.Pixel);
        }
        finally
        {
            _ = User32.EndPaint(Handle, in paint);
        }
    }

    protected override void OnVScroll(EventArgs e)
    {
        base.OnVScroll(e);
        _numbers.Rebase();
        ViewChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnSelectionChanged(EventArgs e)
    {
        base.OnSelectionChanged(e);

        // The caret moved by keys scrolls the box to it
        if (!IsRecoloring)
        {
            _emoji.InvalidateShown();
            _numbers.InvalidateShown();
            ViewChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        _numbers.Rebase();
        ViewChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);

        DisposeFonts();

        // RichTextBox sets the new font over all its text, as when WinForms rescales it on another monitor: all the
        // styles again, at the new size
        StyleAgain();
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);

        if (mevent.Button != MouseButtons.Left || TextLength == 0)
        {
            return;
        }

        int index = GetCharIndexFromPosition(mevent.Location);

        if (ModifierKeys == Keys.Control)
        {
            LinkCtrlClicked?.Invoke(this, index);
        }
        else if (ModifierKeys == Keys.None && SelectionLength == 0
            && NoteTasks.Toggle(Text, index, SelectionStart, onBox: true) is NoteTextChangeModel change
            && IsOnBox(change.Start - 1, mevent.X))
        {
            ApplyChange(change);
        }
    }

    // Whether a click at this x is on the task's box, [ ], not only nearest to it, as past the end of its line
    private bool IsOnBox(int box, int x)
    {
        int left = GetPositionFromCharIndex(box).X;
        int right = box + 3 < TextLength
            ? GetPositionFromCharIndex(box + 3).X
            : left + (3 * TextRenderer.MeasureText("x", Font).Width);

        return x >= left && x < Math.Max(right, left + 1);
    }

    /// <summary>All the styles given last, and the matches, on all the text, not only where they changed.</summary>
    private void StyleAgain()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        IReadOnlyList<NoteSpanModel> spans = _styled;
        IReadOnlyList<NoteRangeModel> matches = _matches;

        _styled = [];
        _matches = [];
        SetStyles(spans);

        if (matches.Count > 0)
        {
            int selectionStart = SelectionStart;
            int selectionLength = SelectionLength;

            SetMatches(matches, -1);
            Select(selectionStart, selectionLength);
        }
    }

    // A match's background back to what its styles give: the code's or the highlighter's, or none
    private void Unmark(NoteRangeModel match)
    {
        if (!SelectWithin(match))
        {
            return;
        }

        SelectionBackColor = BackColor;

        foreach (NoteSpanModel span in _styled.Where(span => BackOf(span.Kind) != BackColor
            && span.Start < match.Start + match.Length && match.Start < span.Start + span.Length))
        {
            int start = Math.Max(span.Start, match.Start);

            if (SelectWithin(new NoteRangeModel(start, Math.Min(span.Start + span.Length, match.Start + match.Length) - start)))
            {
                SelectionBackColor = BackOf(span.Kind);
            }
        }
    }

    // Selects the part of the range inside the text; false when none is
    private bool SelectWithin(NoteRangeModel range)
    {
        int start = Math.Clamp(range.Start, 0, TextLength);
        int length = Math.Clamp(range.Length, 0, TextLength - start);

        if (length == 0)
        {
            return false;
        }

        Select(start, length);

        return true;
    }

    protected override void OnTextChanged(EventArgs e)
    {
        _emoji.Forget();

        if (IsRecoloring)
        {
            return;
        }

        _lineStarts = null;

        // Recorded for undo there, unless it's undo or no edit
        base.OnTextChanged(e);
        ViewChanged?.Invoke(this, EventArgs.Empty);
        _emoji.InvalidateShown();

        if (!IsUnrecorded)
        {
            NoteChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DisposeFonts();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    ///     Styles only between the spans that are the same as last time at the start and, moved by the edit, at the
    ///     end: styling takes a while per span, and typing usually changes one or two.
    /// </summary>
    /// <returns>The rows restyled, and those below when they moved: what to repaint.</returns>
    private Rectangle ApplyStyles(IReadOnlyList<NoteSpanModel> spans, string text)
    {
        int shift = TextLength - _styledLength;
        (int prefix, int suffix) = SpanChanges.Of(_styled, spans, span => span with { Start = span.Start + shift });

        int start = prefix == 0 ? 0 : spans[prefix - 1].Start + spans[prefix - 1].Length;
        int end = suffix == 0 ? TextLength : spans[spans.Count - suffix].Start;

        start = Math.Clamp(start, 0, TextLength);
        end = Math.Clamp(end, 0, TextLength);

        if (end <= start && prefix + suffix >= spans.Count)
        {
            return Rectangle.Empty;
        }

        // The row after the last character restyled; the next line's indent, plain, before its unchanged mark, isn't
        int last = Math.Max(start, end - 1);
        int lineBreak = end > start ? text.LastIndexOf('\n', end - 1, end - start) : -1;

        if (lineBreak >= start && text.AsSpan(lineBreak + 1, end - lineBreak - 1).Trim(" \t").IsEmpty)
        {
            last = Math.Max(start, lineBreak);
        }

        int rowAfter = GetFirstCharIndexFromLine(GetLineFromCharIndex(last) + 1);
        int belowBefore = rowAfter > 0 ? GetPositionFromCharIndex(rowAfter).Y : -1;

        Plain(start, end);

        for (int i = prefix; i < spans.Count - suffix; i++)
        {
            int spanStart = Math.Clamp(spans[i].Start, 0, TextLength);

            Select(spanStart, Math.Clamp(spans[i].Length, 0, TextLength - spanStart));
            SelectionFont = FontOf(spans[i].Kind);
            SelectionColor = ColorOf(spans[i].Kind);
            SelectionBackColor = BackOf(spans[i].Kind);
        }

        int top = GetPositionFromCharIndex(GetFirstCharIndexFromLine(GetLineFromCharIndex(start))).Y;
        int below = rowAfter > 0 ? GetPositionFromCharIndex(rowAfter).Y : -1;
        int bottom = below >= 0 && below == belowBefore ? below : ClientSize.Height;

        return Rectangle.FromLTRB(0, Math.Max(0, top), ClientSize.Width, Math.Max(top, bottom));
    }

    private void Plain(int start, int end)
    {
        if (end <= start)
        {
            return;
        }

        Select(start, end - start);
        SelectionFont = Font;
        SelectionColor = ForeColor;
        SelectionBackColor = BackColor;
    }

    private Font FontOf(NoteSpanKind kind)
    {
        if (!_fonts.TryGetValue(kind, out Font? font))
        {
            font = kind switch
            {
                NoteSpanKind.Heading1 => new Font(Font.FontFamily, Font.Size * 1.6f, FontStyle.Bold, Font.Unit),
                NoteSpanKind.Heading2 => new Font(Font.FontFamily, Font.Size * 1.35f, FontStyle.Bold, Font.Unit),
                NoteSpanKind.Heading3 => new Font(Font.FontFamily, Font.Size * 1.15f, FontStyle.Bold, Font.Unit),
                NoteSpanKind.Bold or NoteSpanKind.ListMarker => new Font(Font, FontStyle.Bold),
                NoteSpanKind.Italic or NoteSpanKind.Quote => new Font(Font, FontStyle.Italic),
                NoteSpanKind.Link => new Font(Font, FontStyle.Underline),
                NoteSpanKind.Strikethrough => new Font(Font, FontStyle.Strikeout),
                _ when IsCode(kind) => new Font("Consolas", Font.Size * 0.95f, FontStyle.Regular, Font.Unit),
                _ => new Font(Font, Font.Style),
            };
            _fonts[kind] = font;
        }

        return font;
    }

    // The caret's row, and all below it when the rows changed: RichEdit doesn't draw an edit itself once drawing was
    // stopped for the styles in the middle of it, and deleted text and carets stayed on the screen
    private Rectangle EditedRows()
    {
        int rows = GetLineFromCharIndex(TextLength) + 1;
        int caretRow = GetLineFromCharIndex(SelectionStart);
        int top = Math.Max(0, GetPositionFromCharIndex(GetFirstCharIndexFromLine(caretRow)).Y);
        int next = GetFirstCharIndexFromLine(caretRow + 1);
        int bottom = rows != _rows || next < 0 ? ClientSize.Height : GetPositionFromCharIndex(next).Y;

        _rows = rows;

        return Rectangle.FromLTRB(0, top, ClientSize.Width, Math.Max(top, bottom));
    }

    // Whether the character is on a line the caret or the selection is on: its list number shows as written there
    private bool IsOnSelectedLines(int index)
    {
        IReadOnlyList<int> starts = LineStarts;
        int line = LineOf(starts, index);

        return line >= LineOf(starts, SelectionStart) && line <= LineOf(starts, SelectionStart + SelectionLength);
    }

    private static int LineOf(IReadOnlyList<int> starts, int index)
    {
        int low = 0;
        int high = starts.Count - 1;

        while (low < high)
        {
            int middle = (low + high + 1) / 2;

            if (starts[middle] <= index)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low;
    }

    // The size of the character there, in points, as its style makes it
    private float PointsAt(int index)
    {
        int low = 0;
        int high = _styled.Count - 1;

        while (low <= high)
        {
            int middle = (low + high) / 2;
            NoteSpanModel span = _styled[middle];

            if (index < span.Start)
            {
                high = middle - 1;
            }
            else if (index >= span.Start + span.Length)
            {
                low = middle + 1;
            }
            else
            {
                return FontOf(span.Kind).SizeInPoints;
            }
        }

        return Font.SizeInPoints;
    }

    private Color ColorOf(NoteSpanKind kind) => kind switch
    {
        NoteSpanKind.Heading1 or NoteSpanKind.Heading2 or NoteSpanKind.Heading3 => _palette.Heading,
        NoteSpanKind.Code => _palette.Code,
        NoteSpanKind.CodeComment => CodeColors.Of(CodeSpanKind.Comment, IsDark),
        NoteSpanKind.CodeKeyword => CodeColors.Of(CodeSpanKind.Keyword, IsDark),
        NoteSpanKind.CodeString => CodeColors.Of(CodeSpanKind.Text, IsDark),
        NoteSpanKind.CodeNumber => CodeColors.Of(CodeSpanKind.Number, IsDark),
        NoteSpanKind.CodeFunction => CodeColors.Of(CodeSpanKind.Function, IsDark),
        NoteSpanKind.CodeKey => CodeColors.Of(CodeSpanKind.Key, IsDark),
        NoteSpanKind.Link or NoteSpanKind.ListMarker => _palette.Link,
        NoteSpanKind.Quote => _palette.Quote,
        NoteSpanKind.Markup => _palette.Markup,
        _ => ForeColor,
    };

    private Color BackOf(NoteSpanKind kind) => kind switch
    {
        _ when IsCode(kind) => _palette.CodeBack,
        NoteSpanKind.Highlight => _palette.HighlightBack,
        _ => BackColor,
    };

    // Code, plain or in its language's colors: its font and background
    private static bool IsCode(NoteSpanKind kind) => kind is NoteSpanKind.Code or NoteSpanKind.CodePlain
        or NoteSpanKind.CodeComment or NoteSpanKind.CodeKeyword or NoteSpanKind.CodeString or NoteSpanKind.CodeNumber
        or NoteSpanKind.CodeFunction or NoteSpanKind.CodeKey;

    private void DisposeFonts()
    {
        foreach (Font font in _fonts.Values)
        {
            font.Dispose();
        }

        _fonts.Clear();
    }


    private sealed record Palette(
        Color Back,
        Color Text,
        Color Heading,
        Color Code,
        Color CodeBack,
        Color HighlightBack,
        Color Link,
        Color Quote,
        Color Markup,
        Color Match,
        Color CurrentMatch);
}
