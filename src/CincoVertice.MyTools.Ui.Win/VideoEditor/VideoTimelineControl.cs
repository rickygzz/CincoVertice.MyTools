using System.ComponentModel;
using System.Drawing.Drawing2D;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

/// <summary>
///     The parts kept, one after the other, across the whole width: each a strip of the file's pictures, with a ruler
///     above and the playhead over them. A click moves the playhead (and selects the part under it), a drag scrubs,
///     and a drag on a part's edge trims it. Only draws and reports: the presenter decides.
/// </summary>
public sealed class VideoTimelineControl : Control
{
    // How near an edge the pointer is to drag it, in pixels at 96 DPI
    private const int EdgeReach = 6;

    private IReadOnlyList<VideoSegmentModel> _segments = [];
    private IReadOnlyList<(TimeSpan Time, Image Image)> _thumbnails = [];
    private int? _selected;
    private TimeSpan _playhead;
    private float _aspect = 16f / 9;

    // An edge being dragged: which, where it was in the file and where the mouse went down
    private (int Index, bool IsStart, TimeSpan Source, int X, double TicksPerPixel)? _trim;
    private bool _isScrubbing;

    public VideoTimelineControl()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
            true);
        BackColor = Color.FromArgb(32, 32, 32);
        ForeColor = Color.Gainsboro;
    }

    /// <summary>Raised with the time the playhead is put at.</summary>
    public event EventHandler<TimeSpan>? PlayheadMoved;

    /// <summary>Raised with the part clicked, or null for a click outside every part.</summary>
    public event EventHandler<int?>? SegmentSelected;

    public event EventHandler<VideoTrimModel>? TrimRequested;

    private TimeSpan Length => VideoCuts.LengthOf(_segments);

    // Where the ruler, the strip of parts and the playhead go
    private Rectangle Ruler => new(
        LogicalToDeviceUnits(12),
        0,
        Math.Max(1, ClientSize.Width - LogicalToDeviceUnits(24)),
        LogicalToDeviceUnits(22));

    private Rectangle Strip
    {
        get
        {
            Rectangle ruler = Ruler;
            int top = ruler.Bottom + LogicalToDeviceUnits(4);

            return new Rectangle(ruler.Left, top, ruler.Width, Math.Max(1, ClientSize.Height - top - LogicalToDeviceUnits(8)));
        }
    }

    /// <summary>The pictures' width over height, for their tiles.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float Aspect
    {
        get => _aspect;
        set
        {
            _aspect = value > 0 ? value : 16f / 9;
            Invalidate();
        }
    }

    public void ShowSegments(IReadOnlyList<VideoSegmentModel> segments, int? selected)
    {
        _segments = segments;
        _selected = selected;
        Invalidate();
    }

    public void ShowPlayhead(TimeSpan time)
    {
        if (time == _playhead)
        {
            return;
        }

        // Only the strips under the old and the new playhead
        InvalidatePlayhead();
        _playhead = time;
        InvalidatePlayhead();
    }

    /// <summary>The pictures, by their time in the file; this control disposes them.</summary>
    public void ShowThumbnails(IReadOnlyList<(TimeSpan Time, Image Image)> thumbnails)
    {
        foreach ((TimeSpan _, Image image) in _thumbnails)
        {
            if (!thumbnails.Any(thumbnail => ReferenceEquals(thumbnail.Image, image)))
            {
                image.Dispose();
            }
        }

        _thumbnails = thumbnails;
        Invalidate();
    }

    /// <summary>Where a time is drawn.</summary>
    internal float XOf(TimeSpan time)
    {
        Rectangle strip = Strip;
        double length = Math.Max(1, Length.Ticks);

        return strip.Left + (float)(strip.Width * time.Ticks / length);
    }

    /// <summary>The time drawn at this x, brought inside the timeline.</summary>
    internal TimeSpan TimeAt(int x)
    {
        Rectangle strip = Strip;
        double part = Math.Clamp((x - strip.Left) / (double)Math.Max(1, strip.Width), 0, 1);

        return TimeSpan.FromTicks((long)(Length.Ticks * part));
    }

    /// <summary>The edge near this x, if any: the start of a part, or the end of the last.</summary>
    internal (int Index, bool IsStart)? EdgeAt(int x)
    {
        int reach = LogicalToDeviceUnits(EdgeReach);

        for (int index = 0; index < _segments.Count; index++)
        {
            float start = XOf(VideoCuts.StartOf(_segments, index));
            float end = XOf(VideoCuts.StartOf(_segments, index) + _segments[index].Duration);

            // Between two parts the one on the side of the pointer: the end of the left, the start of the right
            if (Math.Abs(x - start) <= reach && (x >= start || index == 0))
            {
                return (index, true);
            }

            if (Math.Abs(x - end) <= reach && (x < end || index == _segments.Count - 1))
            {
                return (index, false);
            }
        }

        return null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ShowThumbnails([]);
        }

        base.Dispose(disposing);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        if (e.Button != MouseButtons.Left || _segments.Count == 0)
        {
            return;
        }

        if (e.Y >= Strip.Top && EdgeAt(e.X) is (int index, bool isStart))
        {
            VideoSegmentModel segment = _segments[index];
            double ticksPerPixel = Length.Ticks / (double)Math.Max(1, Strip.Width);
            _trim = (index, isStart, isStart ? segment.Start : segment.End, e.X, ticksPerPixel);
            Capture = true;

            return;
        }

        _isScrubbing = true;
        Capture = true;
        TimeSpan time = TimeAt(e.X);
        SegmentSelected?.Invoke(this, e.Y >= Strip.Top ? VideoCuts.At(_segments, time).Index : null);
        PlayheadMoved?.Invoke(this, time);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_trim is { } trim)
        {
            TrimRequested?.Invoke(this, TrimOf(trim, e.X, isDone: false));

            return;
        }

        if (_isScrubbing)
        {
            PlayheadMoved?.Invoke(this, TimeAt(e.X));

            return;
        }

        Cursor = e.Y >= Strip.Top && EdgeAt(e.X) is not null ? Cursors.SizeWE : Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (_trim is { } trim)
        {
            _trim = null;
            TrimRequested?.Invoke(this, TrimOf(trim, e.X, isDone: true));
        }

        _isScrubbing = false;
        Capture = false;
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);

        // Lost to another window mid-drag: the drag ends where it got to
        if (!Capture && _trim is { } trim)
        {
            _trim = null;
            TrimRequested?.Invoke(this, TrimOf(trim, PointToClient(MousePosition).X, isDone: true));
        }

        _isScrubbing = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics graphics = e.Graphics;
        graphics.Clear(BackColor);

        if (_segments.Count == 0 || Length <= TimeSpan.Zero)
        {
            return;
        }

        DrawRuler(graphics);

        for (int index = 0; index < _segments.Count; index++)
        {
            DrawSegment(graphics, index);
        }

        DrawPlayhead(graphics);
    }

    private static VideoTrimModel TrimOf(
        (int Index, bool IsStart, TimeSpan Source, int X, double TicksPerPixel) trim,
        int x,
        bool isDone)
    {
        // At the timeline's scale when the drag started: it changes as the part grows or shrinks
        TimeSpan source = trim.Source + TimeSpan.FromTicks((long)((x - trim.X) * trim.TicksPerPixel));

        return new VideoTrimModel(trim.Index, trim.IsStart, source, isDone);
    }

    private void DrawRuler(Graphics graphics)
    {
        Rectangle ruler = Ruler;
        double seconds = Length.TotalSeconds;

        // A mark every 1, 2, 5, 10... seconds, at least 70 pixels apart, with its time
        double[] steps = [0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 1800, 3600];
        double minimum = seconds * LogicalToDeviceUnits(70) / Math.Max(1, ruler.Width);
        double step = steps.FirstOrDefault(candidate => candidate >= minimum, steps[^1]);
        using var pen = new Pen(Color.FromArgb(110, 110, 110));
        using var brush = new SolidBrush(ForeColor);

        for (double time = 0; time <= seconds; time += step)
        {
            float x = XOf(TimeSpan.FromSeconds(time));
            graphics.DrawLine(pen, x, ruler.Bottom - LogicalToDeviceUnits(6), x, ruler.Bottom);
            string text = VideoCuts.Format(TimeSpan.FromSeconds(time));

            // Tenths only for steps under a second
            text = step < 1 ? text : text[..^2];
            graphics.DrawString(text, Font, brush, x + LogicalToDeviceUnits(2), ruler.Top + LogicalToDeviceUnits(2));
        }
    }

    private void DrawSegment(Graphics graphics, int index)
    {
        Rectangle strip = Strip;
        VideoSegmentModel segment = _segments[index];
        TimeSpan start = VideoCuts.StartOf(_segments, index);
        float left = XOf(start);
        float right = XOf(start + segment.Duration);
        var box = RectangleF.FromLTRB(left, strip.Top, right, strip.Bottom);

        using (var fill = new SolidBrush(Color.FromArgb(58, 58, 58)))
        {
            graphics.FillRectangle(fill, box);
        }

        // Tiles of the pictures: each tile shows the picture nearest the time of the file at its middle
        float tile = Math.Max(LogicalToDeviceUnits(16), strip.Height * _aspect);
        GraphicsState state = graphics.Save();
        graphics.SetClip(box);
        graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;

        if (_thumbnails.Count > 0)
        {
            for (float x = left; x < right; x += tile)
            {
                float middle = Math.Min(x + tile / 2, right);
                TimeSpan source = segment.Start + TimeSpan.FromTicks(
                    (long)(segment.Duration.Ticks * (middle - left) / Math.Max(1, right - left)));
                Image image = Nearest(source);
                graphics.DrawImage(image, new RectangleF(x, strip.Top, tile, strip.Height));
            }
        }

        graphics.Restore(state);

        // The parts apart, and the one selected in the accent color
        bool isSelected = _selected == index;
        using var border = new Pen(isSelected ? Color.FromArgb(255, 196, 0) : Color.FromArgb(20, 20, 20),
            LogicalToDeviceUnits(isSelected ? 3 : 2));
        border.Alignment = PenAlignment.Inset;
        graphics.DrawRectangle(border, box.X, box.Y, Math.Max(1, box.Width - 1), box.Height - 1);

        // Grips on the edges, which drag
        using var grip = new SolidBrush(isSelected ? Color.FromArgb(255, 196, 0) : Color.FromArgb(200, 200, 200));
        int gripWidth = LogicalToDeviceUnits(3);
        int gripHeight = Math.Min(LogicalToDeviceUnits(24), strip.Height / 2);
        float gripTop = strip.Top + (strip.Height - gripHeight) / 2f;
        graphics.FillRectangle(grip, left + LogicalToDeviceUnits(2), gripTop, gripWidth, gripHeight);
        graphics.FillRectangle(grip, right - LogicalToDeviceUnits(2) - gripWidth, gripTop, gripWidth, gripHeight);
    }

    private void DrawPlayhead(Graphics graphics)
    {
        float x = XOf(_playhead);
        Rectangle strip = Strip;
        using var pen = new Pen(Color.FromArgb(235, 64, 52), LogicalToDeviceUnits(2));
        graphics.DrawLine(pen, x, Ruler.Top, x, strip.Bottom + LogicalToDeviceUnits(4));

        // A handle on the ruler
        int half = LogicalToDeviceUnits(6);
        using var brush = new SolidBrush(pen.Color);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.FillPolygon(brush, [new PointF(x - half, 0), new PointF(x + half, 0), new PointF(x, half * 1.5f)]);
        graphics.SmoothingMode = SmoothingMode.Default;
    }

    private void InvalidatePlayhead()
    {
        if (_segments.Count == 0)
        {
            return;
        }

        int x = (int)XOf(_playhead);
        int half = LogicalToDeviceUnits(8);
        Invalidate(new Rectangle(x - half, 0, half * 2, ClientSize.Height));
    }

    private Image Nearest(TimeSpan source)
    {
        // The list is in time order, so a binary search finds the two around it
        int low = 0;
        int high = _thumbnails.Count - 1;

        while (low < high)
        {
            int middle = (low + high) / 2;

            if (_thumbnails[middle].Time < source)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        if (low > 0 && (source - _thumbnails[low - 1].Time).Duration() < (_thumbnails[low].Time - source).Duration())
        {
            low--;
        }

        return _thumbnails[low].Image;
    }
}
