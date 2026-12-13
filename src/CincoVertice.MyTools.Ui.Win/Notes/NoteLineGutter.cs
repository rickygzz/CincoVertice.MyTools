using System.ComponentModel;

namespace CincoVertice.MyTools.Ui.Win.Notes;

/// <summary>
///     The line numbers beside a note: one per line as the file has them, beside the first row of a line that wraps,
///     on the line's baseline, so a heading's number is level with its text. It follows the box given
///     (<see cref="Editor" />) through its <see cref="NoteTextControl.ViewChanged" />, and grows with the numbers.
/// </summary>
public class NoteLineGutter : Control
{
    private const int MinDigits = 2;

    private NoteTextControl? _editor;
    private int _digits;

    public NoteLineGutter()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.Selectable, false);
        Width = WidthFor(MinDigits);
    }

    /// <summary>The note whose lines are numbered; null for none.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public NoteTextControl? Editor
    {
        get => _editor;
        set
        {
            if (_editor is not null)
            {
                _editor.ViewChanged -= Editor_ViewChanged;
            }

            _editor = value;

            if (_editor is not null)
            {
                _editor.ViewChanged += Editor_ViewChanged;
            }

            FitWidth();
            Invalidate();
        }
    }

    /// <summary>The numbers' color; the background is BackColor.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color NumberColor { get; set; } = Color.FromArgb(150, 150, 150);

    /// <summary>
    ///     The numbers to show, top to bottom: each line's number, the top of its first row in the box, and where its
    ///     number goes, level with that row's text.
    /// </summary>
    internal IReadOnlyList<(int Number, int Top, int Y)> Numbers()
    {
        List<(int Number, int Top, int Y)> numbers = [];

        if (_editor is null || !_editor.IsHandleCreated)
        {
            return numbers;
        }

        IReadOnlyList<int> starts = _editor.LineStarts;
        int textLength = _editor.TextLength;
        int first = LineOf(starts, _editor.GetCharIndexFromPosition(new Point(1, 1)));
        int height = _editor.ClientSize.Height;
        int numberHeight = NumberHeight;
        int previousTop = int.MinValue;

        for (int line = first; line < starts.Count; line++)
        {
            int start = starts[line];
            int top = TopOf(start, textLength);

            if (top > height)
            {
                break;
            }

            // Where RichEdit gives no place, as at the end of the text in some versions
            if (top <= previousTop)
            {
                continue;
            }

            previousTop = top;

            // Level with the line's own first row, which a heading makes taller: on its baseline, near enough
            int rowHeight = RowHeightOf(start, top, textLength, numberHeight);
            numbers.Add((line + 1, top, top + rowHeight - numberHeight - Math.Max(0, (rowHeight - numberHeight) / 6)));
        }

        return numbers;
    }

    private int NumberHeight => TextRenderer.MeasureText("0", Font).Height;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        int numberHeight = NumberHeight;
        var flags = TextFormatFlags.Right | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;

        foreach ((int number, _, int y) in Numbers())
        {
            var area = new Rectangle(0, y, Width - LogicalToDeviceUnits(8), numberHeight);

            TextRenderer.DrawText(e.Graphics, number.ToString(), Font, area, NumberColor, flags);
        }
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        _digits = 0;
        FitWidth();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _editor is not null)
        {
            _editor.ViewChanged -= Editor_ViewChanged;
        }

        base.Dispose(disposing);
    }

    // The line a character is on, by the lines' starts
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

    private int TopOf(int index, int textLength)
    {
        // RichEdit places the end of the text too, an empty last line included
        return _editor!.GetPositionFromCharIndex(Math.Min(index, textLength)).Y;
    }

    // How tall a line's first row is, to the next row's top, wrapped or not; the number's height when there's no next
    // row, as for the last one
    private int RowHeightOf(int start, int top, int textLength, int numberHeight)
    {
        int nextRow = _editor!.GetFirstCharIndexFromLine(_editor.GetLineFromCharIndex(start) + 1);

        if (nextRow <= start || nextRow >= textLength)
        {
            return numberHeight;
        }

        int y = _editor.GetPositionFromCharIndex(nextRow).Y;

        return y > top ? y - top : numberHeight;
    }

    private void Editor_ViewChanged(object? sender, EventArgs e)
    {
        FitWidth();
        Invalidate();
    }

    // Wide enough for the last line's number, two digits at least
    private void FitWidth()
    {
        int digits = Math.Max(MinDigits, (_editor?.LineStarts.Count ?? 1).ToString().Length);

        if (digits != _digits)
        {
            _digits = digits;
            Width = WidthFor(digits);
        }
    }

    private int WidthFor(int digits) =>
        TextRenderer.MeasureText(new string('0', digits), Font).Width + LogicalToDeviceUnits(16);
}
