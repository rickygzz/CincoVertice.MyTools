using CincoVertice.Common.Ui.Win.Controls.Rtf.Core;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Structs;
using CincoVertice.MyTools.Ui.Notes.Models;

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
    private const uint EM_SETUNDOLIMIT = 0x0452;
    private const uint EM_GETSCROLLPOS = 0x04DD;
    private const uint EM_SETSCROLLPOS = 0x04DE;

    private static readonly Color HeadingColor = Color.FromArgb(31, 56, 100);
    private static readonly Color CodeColor = Color.FromArgb(160, 30, 30);
    private static readonly Color CodeBack = Color.FromArgb(240, 240, 240);
    private static readonly Color LinkColor = Color.FromArgb(0, 102, 204);
    private static readonly Color QuoteColor = Color.FromArgb(100, 100, 100);
    private static readonly Color MarkupColor = Color.FromArgb(170, 170, 170);

    private readonly CodeUndoHistory _history = new();
    private readonly Dictionary<NoteSpanKind, Font> _fonts = [];

    private IReadOnlyList<NoteSpanModel> _styled = [];
    private int _styledLength;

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

    /// <summary>The styles given last, for tests.</summary>
    internal IReadOnlyList<NoteSpanModel> Styles => _styled;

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
        if (!ReadOnly && Clipboard.ContainsText())
        {
            SelectedText = Clipboard.GetText().Replace("\r\n", "\n").Replace('\r', '\n');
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

            // RichTextBox's own shortcuts to align the text, and for line spacing: markdown has its own
            case Keys.Control | Keys.L:
            case Keys.Control | Keys.R:
            case Keys.Control | Keys.E:
            case Keys.Control | Keys.J:
            case Keys.Control | Keys.U:
            case Keys.Control | Keys.D1:
            case Keys.Control | Keys.D2:
            case Keys.Control | Keys.D5:
            case Keys.Control | Keys.Shift | Keys.Oemplus:
            case Keys.Control | Keys.Oemplus:
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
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
        if (IsHandleCreated)
        {
            IReadOnlyList<NoteSpanModel> spans = _styled;

            _styled = [];
            SetStyles(spans);
        }
    }

    protected override void OnTextChanged(EventArgs e)
    {
        if (_isStyling)
        {
            return;
        }

        base.OnTextChanged(e);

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
            SelectionBackColor = spans[i].Kind == NoteSpanKind.Code ? CodeBack : BackColor;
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
                NoteSpanKind.Code => new Font("Consolas", Font.Size * 0.95f, FontStyle.Regular, Font.Unit),
                _ => new Font(Font, Font.Style),
            };
            _fonts[kind] = font;
        }

        return font;
    }

    private Color ColorOf(NoteSpanKind kind) => kind switch
    {
        NoteSpanKind.Heading1 or NoteSpanKind.Heading2 or NoteSpanKind.Heading3 => HeadingColor,
        NoteSpanKind.Code => CodeColor,
        NoteSpanKind.Link or NoteSpanKind.ListMarker => LinkColor,
        NoteSpanKind.Quote => QuoteColor,
        NoteSpanKind.Markup => MarkupColor,
        _ => ForeColor,
    };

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
}
