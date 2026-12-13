using CincoVertice.Common.Ui.Win.Controls.Rtf.Core;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Structs;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;

namespace CincoVertice.MyTools.Ui.Win.Notes;

/// <summary>
///     A note's text, wrapped, its markdown shown as it's typed (<see cref="SetStyles" />): larger headings, bold,
///     italic, code, links, the marks faint. The styles are no step of undo, which it keeps itself
///     (<see cref="CodeUndoHistory" />), as the code editor does, and it only takes plain text, so a paste brings no
///     fonts of its own.
/// </summary>
public class NoteTextControl : RichTextBox
{
    private const uint WM_SETREDRAW = 0x000B;
    private const int WM_VSCROLL = 0x0115;
    private const int WM_MOUSEWHEEL = 0x020A;
    private const uint EM_SETUNDOLIMIT = 0x0452;
    private const uint EM_GETSCROLLPOS = 0x04DD;
    private const uint EM_SETSCROLLPOS = 0x04DE;

    private static readonly Palette Light = new(
        Back: SystemColors.Window,
        Text: SystemColors.WindowText,
        Heading: Color.FromArgb(31, 56, 100),
        Code: Color.FromArgb(160, 30, 30),
        CodeBack: Color.FromArgb(240, 240, 240),
        HighlightBack: Color.FromArgb(204, 240, 196),
        CodeComment: Color.FromArgb(0, 128, 0),
        CodeKeyword: Color.FromArgb(0, 0, 255),
        CodeString: Color.FromArgb(163, 21, 21),
        CodeNumber: Color.FromArgb(9, 134, 88),
        CodeFunction: Color.FromArgb(116, 83, 31),
        CodeKey: Color.FromArgb(4, 81, 165),
        Link: Color.FromArgb(0, 102, 204),
        Quote: Color.FromArgb(100, 100, 100),
        Markup: Color.FromArgb(170, 170, 170),
        Match: Color.FromArgb(255, 238, 128),
        CurrentMatch: Color.FromArgb(255, 165, 60));

    private static readonly Palette Dark = new(
        Back: Color.FromArgb(30, 30, 30),
        Text: Color.FromArgb(220, 220, 220),
        Heading: Color.FromArgb(110, 170, 230),
        Code: Color.FromArgb(214, 157, 133),
        CodeBack: Color.FromArgb(45, 45, 45),
        HighlightBack: Color.FromArgb(40, 80, 45),
        CodeComment: Color.FromArgb(106, 153, 85),
        CodeKeyword: Color.FromArgb(86, 156, 214),
        CodeString: Color.FromArgb(206, 145, 120),
        CodeNumber: Color.FromArgb(181, 206, 168),
        CodeFunction: Color.FromArgb(220, 220, 170),
        CodeKey: Color.FromArgb(156, 220, 254),
        Link: Color.FromArgb(90, 160, 230),
        Quote: Color.FromArgb(160, 160, 160),
        Markup: Color.FromArgb(105, 105, 105),
        Match: Color.FromArgb(90, 80, 30),
        CurrentMatch: Color.FromArgb(160, 105, 20));

    private readonly CodeUndoHistory _history = new();
    private readonly Dictionary<NoteSpanKind, Font> _fonts = [];

    private IReadOnlyList<NoteSpanModel> _styled = [];
    private IReadOnlyList<NoteRangeModel> _matches = [];
    private int _styledLength;
    private Palette _palette = Light;

    // Where each line of the text starts, as \n splits it; null until asked for after a change
    private List<int>? _lineStarts;

    // While styles are applied, which selects text; while a text is put here, not typed; and while undo puts one back
    private bool _isStyling;
    private bool _isSetting;
    private bool _isRestoring;

    public NoteTextControl()
    {
        Multiline = true;
        WordWrap = true;
        ScrollBars = RichTextBoxScrollBars.Vertical;
        DetectUrls = false;
        HideSelection = false;
        AcceptsTab = true;
        BorderStyle = BorderStyle.None;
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
            _isSetting = true;

            try
            {
                WordWrap = value;
                ScrollBars = value ? RichTextBoxScrollBars.Vertical : RichTextBoxScrollBars.Both;
            }
            finally
            {
                _isSetting = false;
            }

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
        int selectionStart = SelectionStart;
        int selectionLength = SelectionLength;
        var scroll = default(POINT);

        _ = User32.SendMessage(Handle, EM_GETSCROLLPOS, 0, ref scroll);
        bool isDrawn = StopDrawing();
        _isStyling = true;

        try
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

            if (current >= 0 && current < matches.Count)
            {
                Select(matches[current].Start, matches[current].Length);
            }
            else
            {
                Select(selectionStart, selectionLength);
                _ = User32.SendMessage(Handle, EM_SETSCROLLPOS, 0, ref scroll);
            }
        }
        finally
        {
            _isStyling = false;
            DrawAgain(isDrawn);
            Invalidate();
        }

        if (current >= 0 && current < matches.Count)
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
        Select(Math.Clamp(change.Caret, 0, TextLength), 0);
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
        _isSetting = true;

        try
        {
            Text = text;
        }
        finally
        {
            _isSetting = false;
        }

        _styled = [];
        _styledLength = TextLength;
        _history.Reset(Text);
        Select(Math.Clamp(caret, 0, TextLength), 0);
    }

    /// <summary>Styles the text as given, and the rest plain; only what changed since the styles given last.</summary>
    public void SetStyles(IReadOnlyList<NoteSpanModel> spans)
    {
        if (!IsHandleCreated)
        {
            _ = Handle;
        }

        int selectionStart = SelectionStart;
        int selectionLength = SelectionLength;
        var scroll = default(POINT);

        _ = User32.SendMessage(Handle, EM_GETSCROLLPOS, 0, ref scroll);
        bool isDrawn = StopDrawing();
        _isStyling = true;

        try
        {
            ApplyStyles(spans);
            _styled = spans;
            _styledLength = TextLength;

            Select(selectionStart, selectionLength);
            _ = User32.SendMessage(Handle, EM_SETSCROLLPOS, 0, ref scroll);
        }
        finally
        {
            _isStyling = false;
            DrawAgain(isDrawn);
            Invalidate();
        }

        ViewChanged?.Invoke(this, EventArgs.Empty);
    }

    public void UndoEdit()
    {
        if (_history.Undo() is CodeTextState state)
        {
            Restore(state);
        }
    }

    public void RedoEdit()
    {
        if (_history.Redo() is CodeTextState state)
        {
            Restore(state);
        }
    }

    public void PasteText()
    {
        if (ReadOnly)
        {
            return;
        }

        if (Clipboard.ContainsText())
        {
            SelectedText = Clipboard.GetText().Replace("\r\n", "\n").Replace('\r', '\n');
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
            case Keys.Control | Keys.Z:
                UndoEdit();
                return true;

            case Keys.Control | Keys.Y:
            case Keys.Control | Keys.Shift | Keys.Z:
                RedoEdit();
                return true;

            case Keys.Control | Keys.V:
            case Keys.Shift | Keys.Insert:
                PasteText();
                return true;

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

            // RichTextBox's own shortcuts to align the text, and for line spacing: markdown has its own
            case Keys.Control | Keys.L:
            case Keys.Control | Keys.R:
            case Keys.Control | Keys.E:
            case Keys.Control | Keys.J:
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
        base.WndProc(ref m);

        // Scrolling by the bar or the wheel moves the lines without changing the text or the caret
        if (m.Msg is WM_VSCROLL or WM_MOUSEWHEEL)
        {
            ViewChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnVScroll(EventArgs e)
    {
        base.OnVScroll(e);
        ViewChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnSelectionChanged(EventArgs e)
    {
        base.OnSelectionChanged(e);

        // The caret moved by keys scrolls the box to it
        if (!_isStyling)
        {
            ViewChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        ViewChanged?.Invoke(this, EventArgs.Empty);
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        // Each style would be a step of its undo, so there's none: CodeUndoHistory does it
        _ = User32.SendMessage(Handle, EM_SETUNDOLIMIT, 0, 0);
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
        if (_isStyling)
        {
            return;
        }

        _lineStarts = null;
        base.OnTextChanged(e);
        ViewChanged?.Invoke(this, EventArgs.Empty);

        if (_isSetting)
        {
            return;
        }

        if (!_isRestoring)
        {
            _history.Record(Text, SelectionStart);
        }

        NoteChanged?.Invoke(this, EventArgs.Empty);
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
    private void ApplyStyles(IReadOnlyList<NoteSpanModel> spans)
    {
        int shift = TextLength - _styledLength;
        int maxSame = Math.Min(_styled.Count, spans.Count);
        int prefix = 0;

        while (prefix < maxSame && _styled[prefix] == spans[prefix])
        {
            prefix++;
        }

        int suffix = 0;

        while (suffix < maxSame - prefix
            && _styled[_styled.Count - suffix - 1] with { Start = _styled[_styled.Count - suffix - 1].Start + shift }
                == spans[spans.Count - suffix - 1])
        {
            suffix++;
        }

        int start = prefix == 0 ? 0 : spans[prefix - 1].Start + spans[prefix - 1].Length;
        int end = suffix == 0 ? TextLength : spans[spans.Count - suffix].Start;

        Plain(Math.Clamp(start, 0, TextLength), Math.Clamp(end, 0, TextLength));

        for (int i = prefix; i < spans.Count - suffix; i++)
        {
            int spanStart = Math.Clamp(spans[i].Start, 0, TextLength);

            Select(spanStart, Math.Clamp(spans[i].Length, 0, TextLength - spanStart));
            SelectionFont = FontOf(spans[i].Kind);
            SelectionColor = ColorOf(spans[i].Kind);
            SelectionBackColor = BackOf(spans[i].Kind);
        }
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

    private Color ColorOf(NoteSpanKind kind) => kind switch
    {
        NoteSpanKind.Heading1 or NoteSpanKind.Heading2 or NoteSpanKind.Heading3 => _palette.Heading,
        NoteSpanKind.Code => _palette.Code,
        NoteSpanKind.CodeComment => _palette.CodeComment,
        NoteSpanKind.CodeKeyword => _palette.CodeKeyword,
        NoteSpanKind.CodeString => _palette.CodeString,
        NoteSpanKind.CodeNumber => _palette.CodeNumber,
        NoteSpanKind.CodeFunction => _palette.CodeFunction,
        NoteSpanKind.CodeKey => _palette.CodeKey,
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

    /// <summary>Stops drawing while styled, only when shown: drawing on again would show a hidden window.</summary>
    private bool StopDrawing()
    {
        bool isDrawn = User32.IsWindowVisible(Handle);

        if (isDrawn)
        {
            _ = User32.SendMessage(Handle, WM_SETREDRAW, 0, 0);
        }

        return isDrawn;
    }

    private void DrawAgain(bool isDrawn)
    {
        if (isDrawn)
        {
            _ = User32.SendMessage(Handle, WM_SETREDRAW, 1, 0);
        }
    }

    /// <summary>Puts back a text, replacing only what differs, so the styles of the rest stay.</summary>
    private void Restore(CodeTextState state)
    {
        string text = Text;
        int prefix = 0;
        int maxPrefix = Math.Min(text.Length, state.Text.Length);

        while (prefix < maxPrefix && text[prefix] == state.Text[prefix])
        {
            prefix++;
        }

        int suffix = 0;
        int maxSuffix = maxPrefix - prefix;

        while (suffix < maxSuffix && text[^(suffix + 1)] == state.Text[^(suffix + 1)])
        {
            suffix++;
        }

        string replacement = state.Text[prefix..^suffix];

        _isRestoring = true;

        try
        {
            Select(prefix, text.Length - prefix - suffix);
            SelectedText = replacement;
        }
        finally
        {
            _isRestoring = false;
        }

        Select(prefix + replacement.Length, 0);
        ScrollToCaret();
    }

    private sealed record Palette(
        Color Back,
        Color Text,
        Color Heading,
        Color Code,
        Color CodeBack,
        Color HighlightBack,
        Color CodeComment,
        Color CodeKeyword,
        Color CodeString,
        Color CodeNumber,
        Color CodeFunction,
        Color CodeKey,
        Color Link,
        Color Quote,
        Color Markup,
        Color Match,
        Color CurrentMatch);
}
