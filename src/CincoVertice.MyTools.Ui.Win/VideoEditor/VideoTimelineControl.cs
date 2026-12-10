using System.ComponentModel;
using System.Drawing.Drawing2D;
using CincoVertice.MyTools.Ui.Snipping.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

/// <summary>
///     The parts kept, one after the other, across the whole width: each a strip of its file's pictures, with a ruler
///     above, the second track between them (parts placed freely, which cover the first), the drawings and the sounds
///     in rows below, and the playhead over them. A click moves the playhead (and selects the part under it), a drag
///     scrubs, and a drag on a part's edge trims it. A part of the second track is dragged along it or down to the
///     first; one of the first is dragged up to the second, which leaves a blank. A drawing is selected by a
///     click, moved by a drag, its ends dragged to change when it shows, and double-clicked to change it; a sound, in
///     the row under them, the same but for the double-click. The start and end markers are dragged
///     by their tabs on the ruler (or their lines, once moved in), and what's outside them is shaded. A right-click on a
///     marker or a part gives its menu. Only draws and reports: the presenter decides.
/// </summary>
public sealed class VideoTimelineControl : Control
{
    // How near an edge the pointer is to drag it, in pixels at 96 DPI
    private const int EdgeReach = 6;

    // How high the sounds' row is, in pixels at 96 DPI
    private const int SoundRowHeight = 26;

    // How high the drawings' row is, in pixels at 96 DPI
    private const int DrawingRowHeight = 26;

    // How high the second track is, in pixels at 96 DPI
    private const int SecondTrackHeight = 44;

    private IReadOnlyList<VideoSegmentModel> _segments = [];
    private IReadOnlyList<VideoSoundModel> _sounds = [];
    private IReadOnlyList<int> _soundRows = [];
    private int? _selectedSound;
    private IReadOnlyList<VideoDrawingModel> _drawings = [];
    private IReadOnlyList<int> _drawingRows = [];
    private int? _selectedDrawing;
    private IReadOnlyList<(string? File, TimeSpan Time, Image Image)> _thumbnails = [];

    // The same pictures by file ("" for the video opened), each list in time order
    private Dictionary<string, List<(TimeSpan Time, Image Image)>> _thumbnailsByFile = [];
    private int? _selected;
    private IReadOnlyList<VideoGapModel> _gaps = [];
    private IReadOnlyList<VideoOverlayModel> _overlays = [];
    private int? _selectedOverlay;
    private TimeSpan _playhead;
    private float _aspect = 16f / 9;

    // An edge being dragged: which, of which track, where it was in the file and where the mouse went down
    private (int Index, bool IsStart, TimeSpan Source, int X, double TicksPerPixel, bool OnSecondTrack)? _trim;
    private bool _isScrubbing;

    // A part pressed, which a drag moves: from which track, which, where it started, where the mouse went down, and
    // whether it's moving yet (a part of the first track only once the pointer goes up out of it); then where it is
    private (bool FromSecondTrack, int Index, TimeSpan Start, Point Down, double TicksPerPixel, bool IsMoving)? _move;
    private Point _movePoint;

    // A sound being dragged: which, how, as it was and where the mouse went down
    private (int Index, VideoTextEdge Edge, VideoSoundModel Sound, int X, double TicksPerPixel)? _soundDrag;

    // A drawing being dragged: which, how, as it was and where the mouse went down
    private (int Index, VideoTextEdge Edge, VideoDrawingModel Drawing, int X, double TicksPerPixel)? _drawingDrag;

    // The start and end markers, and the one being dragged (true for the start)
    private VideoMarkersModel? _markers;
    private bool? _markerDrag;

    // A press on the pictures: where, and whether it has moved far enough to be a section dragged
    private (int X, TimeSpan From, bool IsDragging)? _section;

    // What a right-click was on, for its menu's commands
    private readonly ContextMenuStrip _markerMenu = new();
    private readonly ToolStripMenuItem _splitAtMarkerItem = new("&Split here");
    private readonly ToolStripMenuItem _cutShadedItem = new("&Cut the shaded parts");
    private readonly ToolStripMenuItem _resetMarkersItem = new("&Put the markers back at the ends");
    private readonly ContextMenuStrip _segmentMenu = new();
    private readonly ToolStripMenuItem _deleteSegmentItem = new("&Delete this part") { ShortcutKeyDisplayString = "Del" };
    private readonly ToolStripMenuItem _splitSectionItem = new("Split at &both ends of the selection");
    private readonly ToolStripMenuItem _markerSplitSectionItem = new("Split at &both markers");
    private readonly ToolStripMenuItem _moveUpItem = new("&Move to the second track");
    private readonly ContextMenuStrip _overlayMenu = new();
    private readonly ToolStripMenuItem _moveDownItem = new("&Move to the first track");
    private readonly ToolStripMenuItem _deleteOverlayItem = new("&Delete this part") { ShortcutKeyDisplayString = "Del" };
    private bool _menuMarkerIsStart;
    private int _menuIndex;

    public VideoTimelineControl()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
            true);
        BackColor = Color.FromArgb(32, 32, 32);
        ForeColor = Color.Gainsboro;

        // The control's own menus, so their handlers are wired here
        _markerMenu.Items.AddRange(
            [_splitAtMarkerItem, _markerSplitSectionItem, _cutShadedItem, new ToolStripSeparator(), _resetMarkersItem]);
        _splitAtMarkerItem.Click += (_, _) => SplitAtMarkerRequested?.Invoke(this, _menuMarkerIsStart);
        _markerSplitSectionItem.Click += (_, _) => SplitSectionRequested?.Invoke(this, EventArgs.Empty);
        _splitSectionItem.Click += (_, _) => SplitSectionRequested?.Invoke(this, EventArgs.Empty);
        _cutShadedItem.Click += (_, _) => CutShadedRequested?.Invoke(this, EventArgs.Empty);
        _resetMarkersItem.Click += (_, _) => MarkersReset?.Invoke(this, EventArgs.Empty);
        _segmentMenu.Items.AddRange([_splitSectionItem, _moveUpItem, _deleteSegmentItem]);
        _deleteSegmentItem.Click += (_, _) => SegmentDeleteRequested?.Invoke(this, EventArgs.Empty);
        _moveUpItem.Click += (_, _) => MoveFromMenu(fromSecondTrack: false);
        _overlayMenu.Items.AddRange([_moveDownItem, _deleteOverlayItem]);
        _moveDownItem.Click += (_, _) => MoveFromMenu(fromSecondTrack: true);
        _deleteOverlayItem.Click += (_, _) => SegmentDeleteRequested?.Invoke(this, EventArgs.Empty);
    }

    // The part a menu was opened on, to the other track where it plays now
    private void MoveFromMenu(bool fromSecondTrack)
    {
        if (fromSecondTrack && _menuIndex < _overlays.Count)
        {
            PartMoved?.Invoke(this, new VideoPartMoveModel(true, _menuIndex, false, _overlays[_menuIndex].At));
        }
        else if (!fromSecondTrack && _menuIndex < _segments.Count)
        {
            PartMoved?.Invoke(this, new VideoPartMoveModel(false, _menuIndex, true, VideoCuts.StartOf(_segments, _menuIndex)));
        }
    }

    /// <summary>Raised while the start or end marker is dragged, and once more when it's let go.</summary>
    public event EventHandler<VideoMarkerDragModel>? MarkerMoved;

    /// <summary>Raised from a marker's menu, with true for the start marker.</summary>
    public event EventHandler<bool>? SplitAtMarkerRequested;

    public event EventHandler? CutShadedRequested;

    public event EventHandler? MarkersReset;

    /// <summary>Raised while a section is dragged across the pictures, and once more when it's let go.</summary>
    public event EventHandler<VideoSectionDragModel>? SectionDragged;

    /// <summary>Raised from a menu, to split at both markers.</summary>
    public event EventHandler? SplitSectionRequested;

    /// <summary>Raised from a part's menu, after <see cref="SegmentSelected"/> selected it.</summary>
    public event EventHandler? SegmentDeleteRequested;

    /// <summary>Raised with the time the playhead is put at.</summary>
    public event EventHandler<TimeSpan>? PlayheadMoved;

    /// <summary>Raised with the part clicked, or null for a click outside every part.</summary>
    public event EventHandler<int?>? SegmentSelected;

    public event EventHandler<VideoTrimModel>? TrimRequested;

    /// <summary>Raised with the sound clicked, or null for a click in the sounds' row outside every sound.</summary>
    public event EventHandler<int?>? SoundSelected;

    public event EventHandler<VideoSoundDragModel>? SoundDragged;

    /// <summary>Raised with the drawing clicked, or null for a click in the drawings' row outside every drawing.</summary>
    public event EventHandler<int?>? DrawingSelected;

    public event EventHandler<int>? DrawingEditRequested;

    public event EventHandler<VideoDrawingDragModel>? DrawingDragged;

    /// <summary>Raised with the part of the second track clicked, or null for a click there outside every part.</summary>
    public event EventHandler<int?>? OverlaySelected;

    /// <summary>Raised when a part dragged to a track is let go, or moved from its menu.</summary>
    public event EventHandler<VideoPartMoveModel>? PartMoved;

    private TimeSpan Length => VideoTracks.LengthOf(_segments, _overlays);

    // Where the ruler, the strip of parts and the playhead go
    private Rectangle Ruler => new(
        LogicalToDeviceUnits(12),
        0,
        Math.Max(1, ClientSize.Width - LogicalToDeviceUnits(24)),
        LogicalToDeviceUnits(22));

    // The second track, between the ruler and the first
    internal Rectangle SecondTrack
    {
        get
        {
            Rectangle ruler = Ruler;

            return new Rectangle(ruler.Left, ruler.Bottom + LogicalToDeviceUnits(4), ruler.Width, LogicalToDeviceUnits(SecondTrackHeight));
        }
    }

    // The first track
    internal Rectangle Strip
    {
        get
        {
            Rectangle ruler = Ruler;
            int top = SecondTrack.Bottom + LogicalToDeviceUnits(4);

            int bottom = ClientSize.Height - LogicalToDeviceUnits(DrawingRowHeight + SoundRowHeight + 14);

            return new Rectangle(ruler.Left, top, ruler.Width, Math.Max(1, bottom - top));
        }
    }

    // The drawings' row, under the parts
    private Rectangle DrawingRow
    {
        get
        {
            Rectangle strip = Strip;

            return new Rectangle(strip.Left, strip.Bottom + LogicalToDeviceUnits(4), strip.Width, LogicalToDeviceUnits(DrawingRowHeight));
        }
    }

    // The sounds' row, under the drawings
    private Rectangle SoundRow
    {
        get
        {
            Rectangle drawings = DrawingRow;

            return new Rectangle(drawings.Left, drawings.Bottom + LogicalToDeviceUnits(4), drawings.Width, LogicalToDeviceUnits(SoundRowHeight));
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

    public void ShowOverlays(IReadOnlyList<VideoOverlayModel> overlays, int? selected)
    {
        _overlays = overlays;
        _selectedOverlay = selected;
        Invalidate();
    }

    /// <summary>Where a part of the second track is drawn.</summary>
    internal RectangleF OverlayBoxOf(int index)
    {
        Rectangle row = SecondTrack;
        VideoOverlayModel overlay = _overlays[index];
        float left = XOf(overlay.At);

        return new RectangleF(left, row.Top, Math.Max(LogicalToDeviceUnits(4), XOf(overlay.End) - left), row.Height);
    }

    /// <summary>The part of the second track at this point, if any, and which end of it is near, if one.</summary>
    internal (int Index, VideoTextEdge Edge)? OverlayAt(Point point) =>
        ItemAt(point, _overlays.Count, OverlayBoxOf);

    public void ShowGaps(IReadOnlyList<VideoGapModel> gaps)
    {
        _gaps = gaps;
        Invalidate();
    }

    public void ShowSounds(IReadOnlyList<VideoSoundModel> sounds, int? selected)
    {
        _sounds = sounds;
        _soundRows = VideoSounds.Rows(sounds);
        _selectedSound = selected;
        Invalidate();
    }

    /// <summary>Where a sound is drawn in the sounds' row.</summary>
    internal RectangleF SoundBoxOf(int index)
    {
        Rectangle row = SoundRow;
        int rows = _soundRows.Count == 0 ? 1 : _soundRows.Max() + 1;
        float height = row.Height / (float)rows;
        VideoSoundModel sound = _sounds[index];
        float left = XOf(sound.Start);
        float right = Math.Max(left + LogicalToDeviceUnits(4), XOf(sound.End < Length ? sound.End : Length));

        return new RectangleF(left, row.Top + _soundRows[index] * height, right - left, height);
    }

    public void ShowDrawings(IReadOnlyList<VideoDrawingModel> drawings, int? selected)
    {
        _drawings = drawings;
        _drawingRows = VideoDrawings.Rows(drawings);
        _selectedDrawing = selected;
        Invalidate();
    }

    /// <summary>Where a drawing is drawn in the drawings' row.</summary>
    internal RectangleF DrawingBoxOf(int index)
    {
        Rectangle row = DrawingRow;
        int rows = _drawingRows.Count == 0 ? 1 : _drawingRows.Max() + 1;
        float height = row.Height / (float)rows;
        VideoDrawingModel drawing = _drawings[index];
        float left = XOf(drawing.Start);
        float right = Math.Max(left + LogicalToDeviceUnits(4), XOf(drawing.End < Length ? drawing.End : Length));

        return new RectangleF(left, row.Top + _drawingRows[index] * height, right - left, height);
    }

    /// <summary>The drawing at this point of the drawings' row, if any, and which end of it is near, if one.</summary>
    internal (int Index, VideoTextEdge Edge)? DrawingAt(Point point) =>
        ItemAt(point, _drawings.Count, DrawingBoxOf);

    /// <summary>The sound at this point of the sounds' row, if any, and which end of it is near, if one.</summary>
    internal (int Index, VideoTextEdge Edge)? SoundAt(Point point) =>
        ItemAt(point, _sounds.Count, SoundBoxOf);

    public void ShowMarkers(VideoMarkersModel markers)
    {
        if (markers == _markers)
        {
            return;
        }

        _markers = markers;
        Invalidate();
    }

    /// <summary>
    ///     The marker at this point, true for the start: near its line on the ruler, or on the first track once it's
    ///     moved in (at an end, the strip's edge there trims the part, as before). Never on the second track, whose
    ///     parts' edges drag.
    /// </summary>
    internal bool? MarkerAt(Point point)
    {
        if (_markers is not { } markers || _segments.Count == 0 || point.Y >= Strip.Bottom
            || (point.Y >= Ruler.Bottom && point.Y < Strip.Top))
        {
            return null;
        }

        int reach = LogicalToDeviceUnits(EdgeReach);
        bool onRuler = point.Y < Ruler.Bottom;
        float start = XOf(markers.Start);
        float end = XOf(markers.End);
        bool nearStart = Math.Abs(point.X - start) <= reach && (onRuler || markers.Start > TimeSpan.Zero);
        bool nearEnd = Math.Abs(point.X - end) <= reach && (onRuler || markers.End < Length);

        // Both near: the one on the pointer's side
        return nearStart && nearEnd ? point.X <= (start + end) / 2
            : nearStart ? true
            : nearEnd ? false
            : null;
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

    /// <summary>The pictures, by their file (null for the video opened) and time in it; this control disposes them.</summary>
    public void ShowThumbnails(IReadOnlyList<(string? File, TimeSpan Time, Image Image)> thumbnails)
    {
        foreach ((string? _, TimeSpan _, Image image) in _thumbnails)
        {
            if (!thumbnails.Any(thumbnail => ReferenceEquals(thumbnail.Image, image)))
            {
                image.Dispose();
            }
        }

        _thumbnails = thumbnails;
        _thumbnailsByFile = thumbnails
            .GroupBy(thumbnail => thumbnail.File ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.Select(thumbnail => (thumbnail.Time, thumbnail.Image)).OrderBy(thumbnail => thumbnail.Time).ToList(),
                StringComparer.OrdinalIgnoreCase);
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

    // The drawing or the sound under a point, of a row with this many, and which end of it is near, if one
    private (int Index, VideoTextEdge Edge)? ItemAt(Point point, int count, Func<int, RectangleF> boxOf)
    {
        int reach = LogicalToDeviceUnits(EdgeReach);

        // The last drawn first, as it's on top
        for (int index = count - 1; index >= 0; index--)
        {
            RectangleF box = boxOf(index);

            if (point.Y < box.Top || point.Y >= box.Bottom || point.X < box.Left - reach || point.X > box.Right + reach)
            {
                continue;
            }

            // A short one is moved in its middle third, whatever its ends' reach
            float edgeReach = Math.Min(reach, box.Width / 3);

            return (index, point.X <= box.Left + edgeReach ? VideoTextEdge.Start
                : point.X >= box.Right - edgeReach ? VideoTextEdge.End
                : VideoTextEdge.None);
        }

        return null;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (DrawingAt(e.Location) is (int drawing, _))
        {
            DrawingEditRequested?.Invoke(this, drawing);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ShowThumbnails([]);
            _markerMenu.Dispose();
            _segmentMenu.Dispose();
            _overlayMenu.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        if (e.Button == MouseButtons.Right && _segments.Count > 0)
        {
            MenuAt(e.Location)?.Show(this, e.Location);

            return;
        }

        if (e.Button != MouseButtons.Left || _segments.Count == 0)
        {
            return;
        }

        if (e.Y >= SoundRow.Top)
        {
            if (SoundAt(e.Location) is (int sound, VideoTextEdge soundEdge))
            {
                SoundSelected?.Invoke(this, sound);
                _soundDrag = (sound, soundEdge, _sounds[sound], e.X, Length.Ticks / (double)Math.Max(1, Strip.Width));
                Capture = true;
            }
            else
            {
                SoundSelected?.Invoke(this, null);
                PlayheadMoved?.Invoke(this, TimeAt(e.X));
            }

            return;
        }

        if (e.Y >= DrawingRow.Top)
        {
            if (DrawingAt(e.Location) is (int drawing, VideoTextEdge drawingEdge))
            {
                DrawingSelected?.Invoke(this, drawing);

                // Clicked inside, the playhead goes there, so the picture shows the drawing
                if (drawingEdge == VideoTextEdge.None)
                {
                    PlayheadMoved?.Invoke(this, TimeAt(e.X));
                }

                _drawingDrag = (drawing, drawingEdge, _drawings[drawing], e.X, Length.Ticks / (double)Math.Max(1, Strip.Width));
                Capture = true;
            }
            else
            {
                DrawingSelected?.Invoke(this, null);
                PlayheadMoved?.Invoke(this, TimeAt(e.X));
            }

            return;
        }

        if (MarkerAt(e.Location) is bool marker)
        {
            _markerDrag = marker;
            Capture = true;
            MarkerMoved?.Invoke(this, new VideoMarkerDragModel(marker, TimeAt(e.X), IsDone: false));

            return;
        }

        double pixelTicks = Length.Ticks / (double)Math.Max(1, Strip.Width);

        if (e.Y >= Ruler.Bottom && e.Y < Strip.Top)
        {
            PressSecondTrack(e.Location, pixelTicks);

            return;
        }

        if (e.Y >= Strip.Top && EdgeAt(e.X) is (int index, bool isStart))
        {
            VideoSegmentModel segment = _segments[index];
            // A pixel is time played: more of the file for a faster part
            _trim = (index, isStart, isStart ? segment.Start : segment.End, e.X, pixelTicks * segment.Speed, false);
            Capture = true;

            return;
        }

        // On the ruler a drag scrubs; on the pictures it selects a section, once it moves past a click, or moves the
        // part up to the second track, once it goes up there
        Capture = true;
        TimeSpan time = TimeAt(e.X);

        int? pressed = e.Y >= Strip.Top ? SegmentAt(time) : null;

        if (e.Y >= Strip.Top)
        {
            _section = (e.X, time, false);

            if (pressed is int part && !_segments[part].IsBlank)
            {
                _move = (false, part, VideoCuts.StartOf(_segments, part), e.Location, pixelTicks, false);
            }
        }
        else
        {
            _isScrubbing = true;
        }

        SegmentSelected?.Invoke(this, pressed);
        PlayheadMoved?.Invoke(this, time);
    }

    // The part of the first track playing at this time; none past its end, where only the second track plays
    private int? SegmentAt(TimeSpan time) =>
        time < VideoCuts.LengthOf(_segments) && VideoCuts.At(_segments, time).Index is int index and >= 0 ? index : null;

    // A press on the second track: an edge trims, the inside selects and moves the part, elsewhere the playhead goes
    private void PressSecondTrack(Point point, double pixelTicks)
    {
        if (OverlayAt(point) is not (int index, VideoTextEdge edge))
        {
            OverlaySelected?.Invoke(this, null);
            PlayheadMoved?.Invoke(this, TimeAt(point.X));

            return;
        }

        VideoOverlayModel overlay = _overlays[index];
        OverlaySelected?.Invoke(this, index);
        Capture = true;

        if (edge == VideoTextEdge.None)
        {
            _move = (true, index, overlay.At, point, pixelTicks, false);
            PlayheadMoved?.Invoke(this, TimeAt(point.X));
        }
        else
        {
            bool isStart = edge == VideoTextEdge.Start;
            _trim = (index, isStart, isStart ? overlay.Part.Start : overlay.Part.End, point.X, pixelTicks * overlay.Part.Speed, true);
        }
    }

    // The part pressed moving, once it has gone far enough: a part of the second track any way, one of the first only
    // up out of it, before a section is dragged; true while it moves
    private bool DragPart(Point point)
    {
        if (_move is not { } move)
        {
            return false;
        }

        if (!move.IsMoving)
        {
            int reach = LogicalToDeviceUnits(EdgeReach);
            bool starts = move.FromSecondTrack
                ? Math.Abs(point.X - move.Down.X) > reach || Math.Abs(point.Y - move.Down.Y) > reach
                : point.Y < Strip.Top && _section is not { IsDragging: true };

            if (!starts)
            {
                return false;
            }

            _move = move with { IsMoving = true };
            _section = null;
        }

        _movePoint = point;
        Cursor = Cursors.SizeAll;
        Invalidate();

        return true;
    }

    // Where a part moved is let go: on which track, and where its start goes
    private (bool ToSecondTrack, TimeSpan At) DropOf(
        (bool FromSecondTrack, int Index, TimeSpan Start, Point Down, double TicksPerPixel, bool IsMoving) move,
        Point point)
    {
        TimeSpan at = move.Start + TimeSpan.FromTicks((long)((point.X - move.Down.X) * move.TicksPerPixel));

        return (point.Y < Strip.Top, at < TimeSpan.Zero ? TimeSpan.Zero : at);
    }

    // The section from where the press was to this x, once it's a drag
    private bool DragSection(int x, bool isDone)
    {
        if (_section is not { } section)
        {
            return false;
        }

        if (!section.IsDragging && Math.Abs(x - section.X) <= LogicalToDeviceUnits(EdgeReach))
        {
            return !isDone;
        }

        _section = isDone ? null : section with { IsDragging = true };
        SectionDragged?.Invoke(this, new VideoSectionDragModel(section.From, TimeAt(x), isDone));

        return true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_soundDrag is { } soundDrag)
        {
            SoundDragged?.Invoke(this, SoundDragOf(soundDrag, e.X, isDone: false));

            return;
        }

        if (_drawingDrag is { } drawingDrag)
        {
            DrawingDragged?.Invoke(this, DrawingDragOf(drawingDrag, e.X, isDone: false));

            return;
        }

        if (_trim is { } trim)
        {
            TrimRequested?.Invoke(this, TrimOf(trim, e.X, isDone: false));

            return;
        }

        if (_markerDrag is bool marker)
        {
            MarkerMoved?.Invoke(this, new VideoMarkerDragModel(marker, TimeAt(e.X), IsDone: false));

            return;
        }

        if (_isScrubbing)
        {
            PlayheadMoved?.Invoke(this, TimeAt(e.X));

            return;
        }

        if (DragPart(e.Location) || DragSection(e.X, isDone: false))
        {
            return;
        }

        Cursor = e.Y >= SoundRow.Top ? CursorOf(SoundAt(e.Location))
            : e.Y >= DrawingRow.Top ? CursorOf(DrawingAt(e.Location))
            : MarkerAt(e.Location) is not null ? Cursors.SizeWE
            : e.Y >= Ruler.Bottom && e.Y < Strip.Top ? CursorOf(OverlayAt(e.Location))
            : e.Y >= Strip.Top && EdgeAt(e.X) is not null ? Cursors.SizeWE : Cursors.Default;
    }

    // Moved in the middle, an end dragged near it
    private static Cursor CursorOf((int Index, VideoTextEdge Edge)? item) => item switch
    {
        (_, VideoTextEdge.None) => Cursors.SizeAll,
        not null => Cursors.SizeWE,
        _ => Cursors.Default,
    };

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (_soundDrag is { } soundDrag)
        {
            _soundDrag = null;
            SoundDragged?.Invoke(this, SoundDragOf(soundDrag, e.X, isDone: true));
        }

        if (_drawingDrag is { } drawingDrag)
        {
            _drawingDrag = null;
            DrawingDragged?.Invoke(this, DrawingDragOf(drawingDrag, e.X, isDone: true));
        }

        if (_trim is { } trim)
        {
            _trim = null;
            TrimRequested?.Invoke(this, TrimOf(trim, e.X, isDone: true));
        }

        if (_markerDrag is bool marker)
        {
            _markerDrag = null;
            MarkerMoved?.Invoke(this, new VideoMarkerDragModel(marker, TimeAt(e.X), IsDone: true));
        }

        if (_move is { IsMoving: true } move)
        {
            _move = null;
            (bool toSecondTrack, TimeSpan at) = DropOf(move, e.Location);
            Invalidate();
            PartMoved?.Invoke(this, new VideoPartMoveModel(move.FromSecondTrack, move.Index, toSecondTrack, at));
        }

        _move = null;
        DragSection(e.X, isDone: true);
        _section = null;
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

        if (!Capture && _soundDrag is { } soundDrag)
        {
            _soundDrag = null;
            SoundDragged?.Invoke(this, SoundDragOf(soundDrag, PointToClient(MousePosition).X, isDone: true));
        }

        if (!Capture && _drawingDrag is { } drawingDrag)
        {
            _drawingDrag = null;
            DrawingDragged?.Invoke(this, DrawingDragOf(drawingDrag, PointToClient(MousePosition).X, isDone: true));
        }

        if (!Capture && _markerDrag is bool marker)
        {
            _markerDrag = null;
            MarkerMoved?.Invoke(this, new VideoMarkerDragModel(marker, TimeAt(PointToClient(MousePosition).X), IsDone: true));
        }

        if (!Capture && _section is not null)
        {
            DragSection(PointToClient(MousePosition).X, isDone: true);
            _section = null;
        }

        // A part moved stays where it was
        if (!Capture && _move is not null)
        {
            _move = null;
            Invalidate();
        }

        _isScrubbing = false;
    }

    /// <summary>
    ///     The menu a right-click here shows, ready: a marker's, or a part's, which is selected first; null for none.
    /// </summary>
    internal ContextMenuStrip? MenuAt(Point point)
    {
        if (MarkerAt(point) is bool marker && _markers is { } markers)
        {
            _menuMarkerIsStart = marker;
            _splitAtMarkerItem.Enabled = VideoCuts.CanSplit(_segments, marker ? markers.Start : markers.End);
            _markerSplitSectionItem.Enabled = CanSplitSection();
            _cutShadedItem.Enabled = markers.IsShading(Length);
            _resetMarkersItem.Enabled = markers.IsShading(Length);

            return _markerMenu;
        }

        if (point.Y >= Ruler.Bottom && point.Y < Strip.Top)
        {
            if (OverlayAt(point) is not (int overlay, _))
            {
                return null;
            }

            OverlaySelected?.Invoke(this, overlay);
            _menuIndex = overlay;

            return _overlayMenu;
        }

        if (point.Y < Strip.Top || point.Y >= Strip.Bottom)
        {
            return null;
        }

        if (SegmentAt(TimeAt(point.X)) is not int index)
        {
            return null;
        }

        SegmentSelected?.Invoke(this, index);
        _menuIndex = index;
        _moveUpItem.Enabled = !_segments[index].IsBlank;
        _splitSectionItem.Enabled = CanSplitSection();

        // A video needs a part
        _deleteSegmentItem.Enabled = _segments.Count > 1;
        _deleteSegmentItem.Text = _segments.Count > 1 ? "&Delete this part" : "&Delete this part (the only one)";

        return _segmentMenu;
    }

    // A section is selected, and a split at one of its ends would make a part
    private bool CanSplitSection() =>
        _markers is { } markers && markers.IsShading(Length)
        && (VideoCuts.CanSplit(_segments, markers.Start) || VideoCuts.CanSplit(_segments, markers.End));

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
        DrawSecondTrack(graphics);

        for (int index = 0; index < _segments.Count; index++)
        {
            DrawSegment(graphics, index);
        }

        DrawGaps(graphics);
        DrawMoving(graphics);

        DrawDrawings(graphics);
        DrawSounds(graphics);

        DrawMarkers(graphics);
        DrawPlayhead(graphics);
    }

    // What the markers leave out darkened, under each marker's line, with its tab on the ruler pointing inward
    private void DrawMarkers(Graphics graphics)
    {
        if (_markers is not { } markers)
        {
            return;
        }

        Rectangle strip = Strip;
        float top = SecondTrack.Top;
        float bottom = SoundRow.Bottom;
        float start = XOf(markers.Start);
        float end = XOf(markers.End);

        using (var shade = new HatchBrush(HatchStyle.WideDownwardDiagonal, Color.FromArgb(150, 0, 0, 0), Color.FromArgb(190, 0, 0, 0)))
        {
            if (start > strip.Left)
            {
                graphics.FillRectangle(shade, RectangleF.FromLTRB(strip.Left, top, start, bottom));
            }

            if (end < strip.Right)
            {
                graphics.FillRectangle(shade, RectangleF.FromLTRB(end, top, strip.Right, bottom));
            }
        }

        var color = Color.FromArgb(64, 196, 255);
        using var pen = new Pen(color, LogicalToDeviceUnits(2));
        using var brush = new SolidBrush(color);
        int tab = LogicalToDeviceUnits(9);
        Rectangle ruler = Ruler;
        float tabTop = ruler.Top + LogicalToDeviceUnits(4);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        foreach ((float x, int inward) in new[] { (start, 1), (end, -1) })
        {
            graphics.DrawLine(pen, x, tabTop, x, bottom);

            // A flag: square on the line's side, pointed inward
            graphics.FillPolygon(brush, [
                new PointF(x, tabTop),
                new PointF(x + inward * tab, tabTop),
                new PointF(x + inward * tab * 1.5f, tabTop + tab / 2f),
                new PointF(x + inward * tab, tabTop + tab),
                new PointF(x, tabTop + tab),
            ]);
        }

        graphics.SmoothingMode = SmoothingMode.Default;
    }

    private static VideoTrimModel TrimOf(
        (int Index, bool IsStart, TimeSpan Source, int X, double TicksPerPixel, bool OnSecondTrack) trim,
        int x,
        bool isDone)
    {
        // At the timeline's scale when the drag started: it changes as the part grows or shrinks
        TimeSpan source = trim.Source + TimeSpan.FromTicks((long)((x - trim.X) * trim.TicksPerPixel));

        return new VideoTrimModel(trim.Index, trim.IsStart, source, isDone) { OnSecondTrack = trim.OnSecondTrack };
    }

    private static VideoDrawingDragModel DrawingDragOf(
        (int Index, VideoTextEdge Edge, VideoDrawingModel Drawing, int X, double TicksPerPixel) drag,
        int x,
        bool isDone)
    {
        TimeSpan moved = TimeSpan.FromTicks((long)((x - drag.X) * drag.TicksPerPixel));
        VideoDrawingModel drawing = drag.Edge switch
        {
            VideoTextEdge.Start => drag.Drawing with { Start = drag.Drawing.Start + moved },
            VideoTextEdge.End => drag.Drawing with { End = drag.Drawing.End + moved },
            _ => drag.Drawing with { Start = drag.Drawing.Start + moved, End = drag.Drawing.End + moved },
        };

        return new VideoDrawingDragModel(drag.Index, drawing, drag.Edge, isDone);
    }

    // What a drawing has, for its bar: "Arrow, Text, Step"
    internal static string DescriptionOf(VideoDrawingModel drawing) =>
        string.Join(", ", drawing.Annotations
            .Select(annotation => annotation switch
            {
                ArrowAnnotationModel => "Arrow",
                RectangleAnnotationModel => "Rectangle",
                TextAnnotationModel => "Text",
                BlurAnnotationModel => "Blur",
                StepAnnotationModel => "Step",
                EmojiAnnotationModel => "Emoji",
                HighlightAnnotationModel or StrokeAnnotationModel { IsHighlight: true } => "Highlight",
                _ => "Pen",
            })
            .Distinct());

    private void DrawDrawings(Graphics graphics)
    {
        Rectangle row = DrawingRow;

        using (var fill = new SolidBrush(Color.FromArgb(40, 40, 40)))
        {
            graphics.FillRectangle(fill, row);
        }

        using var format = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };

        if (_drawings.Count == 0)
        {
            using var label = new SolidBrush(Color.FromArgb(120, 120, 120));
            graphics.DrawString("Drawings: Draw (D) draws arrows, boxes, steps... over the frame at the playhead", Font, label, row, format);

            return;
        }

        using var bar = new SolidBrush(Color.FromArgb(123, 72, 160));
        using var ink = new SolidBrush(Color.White);
        using var selected = new Pen(Color.FromArgb(255, 196, 0), LogicalToDeviceUnits(2)) { Alignment = PenAlignment.Inset };
        int gap = LogicalToDeviceUnits(1);

        for (int index = 0; index < _drawings.Count; index++)
        {
            RectangleF box = DrawingBoxOf(index);
            box.Inflate(0, -gap);
            graphics.FillRectangle(bar, box);
            var inside = RectangleF.Inflate(box, -LogicalToDeviceUnits(4), 0);

            if (inside.Width > LogicalToDeviceUnits(8))
            {
                graphics.DrawString(DescriptionOf(_drawings[index]), Font, ink, inside, format);
            }

            if (_selectedDrawing == index)
            {
                graphics.DrawRectangle(selected, box.X, box.Y, Math.Max(1, box.Width - 1), box.Height - 1);
            }
        }
    }

    // A sound's start dragged moves where in its file it starts with it, so what plays at its end stays
    private static VideoSoundDragModel SoundDragOf(
        (int Index, VideoTextEdge Edge, VideoSoundModel Sound, int X, double TicksPerPixel) drag,
        int x,
        bool isDone)
    {
        TimeSpan moved = TimeSpan.FromTicks((long)((x - drag.X) * drag.TicksPerPixel));
        VideoSoundModel sound = drag.Edge switch
        {
            VideoTextEdge.Start => drag.Sound with { Start = drag.Sound.Start + moved, FileStart = drag.Sound.FileStart + moved },
            VideoTextEdge.End => drag.Sound with { End = drag.Sound.End + moved },
            _ => drag.Sound with { Start = drag.Sound.Start + moved, End = drag.Sound.End + moved },
        };

        return new VideoSoundDragModel(drag.Index, sound, drag.Edge, isDone);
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
        TimeSpan start = VideoCuts.StartOf(_segments, index);
        var box = RectangleF.FromLTRB(XOf(start), strip.Top, XOf(start + _segments[index].Duration), strip.Bottom);
        DrawPart(graphics, _segments[index], box, _selected == index);
    }

    // The second track's row, its parts, and its hint while it has none
    private void DrawSecondTrack(Graphics graphics)
    {
        Rectangle row = SecondTrack;

        using (var fill = new SolidBrush(Color.FromArgb(40, 40, 40)))
        {
            graphics.FillRectangle(fill, row);
        }

        if (_overlays.Count == 0)
        {
            using var format = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap,
            };
            using var label = new SolidBrush(Color.FromArgb(120, 120, 120));
            graphics.DrawString(
                "Second track: drag a part up here, or Add video... puts another file here; it covers the first track",
                Font, label, row, format);

            return;
        }

        for (int index = 0; index < _overlays.Count; index++)
        {
            DrawPart(graphics, _overlays[index].Part, OverlayBoxOf(index), _selectedOverlay == index);
        }
    }

    // The part being moved, see-through where it would go if let go now
    private void DrawMoving(Graphics graphics)
    {
        if (_move is not { IsMoving: true } move)
        {
            return;
        }

        VideoSegmentModel part = move.FromSecondTrack ? _overlays[move.Index].Part : _segments[move.Index];
        (bool toSecondTrack, TimeSpan at) = DropOf(move, _movePoint);
        Rectangle row = toSecondTrack ? SecondTrack : Strip;
        var box = RectangleF.FromLTRB(XOf(at), row.Top, XOf(at + part.Duration), row.Bottom);
        using var fill = new SolidBrush(Color.FromArgb(110, 255, 196, 0));
        using var border = new Pen(Color.FromArgb(255, 196, 0), LogicalToDeviceUnits(2)) { DashStyle = DashStyle.Dash };
        graphics.FillRectangle(fill, box);
        graphics.DrawRectangle(border, box.X, box.Y, Math.Max(1, box.Width - 1), box.Height - 1);
    }

    // A part, of either track, in its box: its file's pictures (black for a blank), its file's name when it isn't the
    // video opened, its speed when it isn't its own, and grips on its edges
    private void DrawPart(Graphics graphics, VideoSegmentModel segment, RectangleF box, bool isSelected)
    {
        float left = box.Left;
        float right = box.Right;

        using (var fill = new SolidBrush(segment.IsBlank ? Color.FromArgb(12, 12, 12) : Color.FromArgb(58, 58, 58)))
        {
            graphics.FillRectangle(fill, box);
        }

        // Tiles of the pictures: each tile shows the picture nearest the time of the file at its middle
        float tile = Math.Max(LogicalToDeviceUnits(16), box.Height * _aspect);
        GraphicsState state = graphics.Save();
        graphics.SetClip(box);
        graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;

        if (!segment.IsBlank && _thumbnailsByFile.TryGetValue(segment.File ?? string.Empty, out List<(TimeSpan Time, Image Image)>? pictures)
            && pictures.Count > 0)
        {
            for (float x = left; x < right; x += tile)
            {
                float middle = Math.Min(x + tile / 2, right);
                TimeSpan source = segment.Start + TimeSpan.FromTicks(
                    (long)(segment.FileLength.Ticks * (middle - left) / Math.Max(1, right - left)));
                graphics.DrawImage(Nearest(pictures, source), new RectangleF(x, box.Top, tile, box.Height));
            }
        }

        // What it is, when it isn't the video opened at its own speed, in a dark label at the top left
        string[] labels =
        [
            .. segment.IsBlank ? ["Blank"] : segment.File is string file ? [Path.GetFileName(file)] : Array.Empty<string>(),
            .. segment.Speed != 1 ? [VideoCuts.FormatSpeed(segment.Speed)] : Array.Empty<string>(),
        ];

        if (labels.Length > 0)
        {
            string text = string.Join("  ", labels);
            int padding = LogicalToDeviceUnits(3);
            SizeF size = graphics.MeasureString(text, Font);
            var label = new RectangleF(left + LogicalToDeviceUnits(8), box.Top + padding, size.Width + 2 * padding, size.Height);
            using var labelFill = new SolidBrush(Color.FromArgb(200, 20, 20, 20));
            using var labelText = new SolidBrush(segment.IsBlank ? Color.FromArgb(150, 150, 150) : Color.FromArgb(255, 196, 0));
            graphics.FillRectangle(labelFill, label);
            graphics.DrawString(text, Font, labelText, label.X + padding, label.Y);
        }

        graphics.Restore(state);

        // The parts apart, and the one selected in the accent color
        using var border = new Pen(isSelected ? Color.FromArgb(255, 196, 0) : Color.FromArgb(20, 20, 20),
            LogicalToDeviceUnits(isSelected ? 3 : 2));
        border.Alignment = PenAlignment.Inset;
        graphics.DrawRectangle(border, box.X, box.Y, Math.Max(1, box.Width - 1), box.Height - 1);

        // Grips on the edges, which drag
        using var grip = new SolidBrush(isSelected ? Color.FromArgb(255, 196, 0) : Color.FromArgb(200, 200, 200));
        int gripWidth = LogicalToDeviceUnits(3);
        int gripHeight = (int)Math.Min(LogicalToDeviceUnits(24), box.Height / 2);
        float gripTop = box.Top + (box.Height - gripHeight) / 2f;
        graphics.FillRectangle(grip, left + LogicalToDeviceUnits(2), gripTop, gripWidth, gripHeight);
        graphics.FillRectangle(grip, right - LogicalToDeviceUnits(2) - gripWidth, gripTop, gripWidth, gripHeight);
    }

    // How much of the file is left out at each place, in a label at the bottom of the strip there: the one at the edge
    // being dragged in the accent color, so a trim says what it hides as it goes
    private void DrawGaps(Graphics graphics)
    {
        if (_gaps.Count == 0)
        {
            return;
        }

        Rectangle strip = Strip;
        int padding = LogicalToDeviceUnits(3);
        float? dragged = _trim is { OnSecondTrack: false } trim && trim.Index < _segments.Count
            ? XOf(VideoCuts.StartOf(_segments, trim.Index) + (trim.IsStart ? TimeSpan.Zero : _segments[trim.Index].Duration))
            : null;

        foreach (VideoGapModel gap in _gaps)
        {
            float x = XOf(gap.At);
            bool isDragged = dragged is float at && Math.Abs(at - x) < 1.5f;
            string text = $"{VideoCuts.FormatLength(gap.Length)} cut";
            SizeF size = graphics.MeasureString(text, Font);
            float width = size.Width + 2 * padding;
            float left = Math.Clamp(x - width / 2, strip.Left, Math.Max(strip.Left, strip.Right - width));
            var label = new RectangleF(left, strip.Bottom - size.Height - padding, width, size.Height);

            using var fill = new SolidBrush(isDragged ? Color.FromArgb(255, 196, 0) : Color.FromArgb(215, 170, 40, 40));
            using var ink = new SolidBrush(isDragged ? Color.FromArgb(20, 20, 20) : Color.White);
            graphics.FillRectangle(fill, label);
            graphics.DrawString(text, Font, ink, label.X + padding, label.Y);
        }
    }

    private void DrawSounds(Graphics graphics)
    {
        Rectangle row = SoundRow;

        using (var fill = new SolidBrush(Color.FromArgb(40, 40, 40)))
        {
            graphics.FillRectangle(fill, row);
        }

        using var format = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };

        if (_sounds.Count == 0)
        {
            using var label = new SolidBrush(Color.FromArgb(120, 120, 120));
            graphics.DrawString("Sounds: Add sound puts a music or voice file at the playhead", Font, label, row, format);

            return;
        }

        using var ink = new SolidBrush(Color.White);
        using var selected = new Pen(Color.FromArgb(255, 196, 0), LogicalToDeviceUnits(2)) { Alignment = PenAlignment.Inset };
        int gap = LogicalToDeviceUnits(1);

        for (int index = 0; index < _sounds.Count; index++)
        {
            VideoSoundModel sound = _sounds[index];
            RectangleF box = SoundBoxOf(index);
            box.Inflate(0, -gap);

            // Green, dimmer as it's quieter
            using var bar = new SolidBrush(sound.Volume > 0 ? Color.FromArgb(46, 125, 50) : Color.FromArgb(70, 80, 70));
            graphics.FillRectangle(bar, box);

            string name = sound.Volume == 1 ? sound.Name : $"{sound.Name} ({VideoSounds.FormatVolume(sound.Volume)})";
            var inside = RectangleF.Inflate(box, -LogicalToDeviceUnits(4), 0);

            if (inside.Width > LogicalToDeviceUnits(8))
            {
                graphics.DrawString(name, Font, ink, inside, format);
            }

            if (_selectedSound == index)
            {
                graphics.DrawRectangle(selected, box.X, box.Y, Math.Max(1, box.Width - 1), box.Height - 1);
            }
        }
    }

    private void DrawPlayhead(Graphics graphics)
    {
        float x = XOf(_playhead);
        Rectangle strip = Strip;
        using var pen = new Pen(Color.FromArgb(235, 64, 52), LogicalToDeviceUnits(2));
        graphics.DrawLine(pen, x, Ruler.Top, x, SoundRow.Bottom + LogicalToDeviceUnits(4));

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

    private static Image Nearest(List<(TimeSpan Time, Image Image)> pictures, TimeSpan source)
    {
        // The list is in time order, so a binary search finds the two around it
        int low = 0;
        int high = pictures.Count - 1;

        while (low < high)
        {
            int middle = (low + high) / 2;

            if (pictures[middle].Time < source)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        if (low > 0 && (source - pictures[low - 1].Time).Duration() < (pictures[low].Time - source).Duration())
        {
            low--;
        }

        return pictures[low].Image;
    }
}
