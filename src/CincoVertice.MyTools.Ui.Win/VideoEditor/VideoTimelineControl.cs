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
    private const int SoundRowHeight = 34;

    // How high the drawings' row is, in pixels at 96 DPI
    private const int DrawingRowHeight = 26;

    // How high the second track is, in pixels at 96 DPI
    private const int SecondTrackHeight = 44;

    // How near a time a drag snaps to it, in pixels at 96 DPI
    private const int SnapReach = 8;

    // What the timeline shows, zoomed in or all of it; read through View, which keeps it inside the video
    private VideoTimelineViewModel _view = VideoTimelineViewModel.Whole;

    // The times a drag snaps to, gathered when it starts, and the one it's snapped to now, drawn as a line
    private IReadOnlyList<TimeSpan> _snapTargets = [];
    private TimeSpan? _snapLine;

    private IReadOnlyList<VideoSegmentModel> _segments = [];
    private IReadOnlyList<VideoSoundModel> _sounds = [];

    // How loud each file is along it, by path; the video opened as ""
    private readonly Dictionary<string, VideoWaveformModel> _waveforms = new(StringComparer.OrdinalIgnoreCase);

    // Where a voice being recorded started; null when none is
    private TimeSpan? _recordingStart;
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
    private IReadOnlyList<(TimeSpan Start, TimeSpan End)> _waits = [];
    private IReadOnlyList<VideoOverlayModel> _overlays = [];
    private int? _selectedOverlay;
    private TimeSpan _playhead;
    private float _aspect = 16f / 9;

    // An edge being dragged: which, of which track, where it was in the file, where the mouse went down, the time a
    // pixel was then and the part's speed, where the edge was on the timeline, and whether it snaps (a first track's
    // start doesn't: the parts after it move, not the edge)
    private (int Index, bool IsStart, TimeSpan Source, int X, double PixelTicks, double Speed, bool OnSecondTrack, TimeSpan EdgeAt, bool Snaps)? _trim;
    private bool _isScrubbing;

    // A part pressed, which a drag moves: from which track, which, where it started, where the mouse went down,
    // whether it's moving yet, and whether it moves along its track (one of the first only when it was selected before
    // the press; else once the pointer goes up out of it); then where it'd go
    private (bool FromSecondTrack, int Index, TimeSpan Start, Point Down, double TicksPerPixel, bool IsMoving, bool Along)? _move;
    private (bool ToSecondTrack, TimeSpan At) _moveDrop;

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
    private readonly ToolStripMenuItem _splitHereItem = new("&Split here") { ShortcutKeyDisplayString = "S" };
    private readonly ToolStripMenuItem _overlaySplitHereItem = new("&Split here") { ShortcutKeyDisplayString = "S" };
    private readonly ToolStripMenuItem _splitSectionItem = new("Split at &both ends of the selection");
    private readonly ToolStripMenuItem _markerSplitSectionItem = new("Split at &both markers");
    private readonly ToolStripMenuItem _moveUpItem = new("&Move to the second track");
    private readonly ContextMenuStrip _overlayMenu = new();
    private readonly ToolStripMenuItem _moveDownItem = new("&Move to the first track");
    private readonly ToolStripMenuItem _deleteOverlayItem = new("&Delete this part") { ShortcutKeyDisplayString = "Del" };

    // How a part of the second track is heard, and seen: over the whole picture, or small in a corner at a size
    private readonly ToolStripMenuItem _soundItem = new("&Sound");
    private readonly ToolStripMenuItem _ownSoundItem = new("&Its own sound only");
    private readonly ToolStripMenuItem _bothSoundsItem = new("Its sound &and the first track's");
    private readonly ToolStripMenuItem _firstSoundItem = new("The &first track's sound only");
    private readonly ToolStripMenuItem _pictureItem = new("&Picture");
    private readonly ToolStripMenuItem _wholePictureItem = new("&Whole picture");
    private readonly ToolStripMenuItem[] _cornerItems =
    [
        new("Small at the &top left") { Tag = VideoCorner.TopLeft },
        new("Small at the top &right") { Tag = VideoCorner.TopRight },
        new("Small at the &bottom left") { Tag = VideoCorner.BottomLeft },
        new("Small at the bottom ri&ght") { Tag = VideoCorner.BottomRight },
    ];
    private readonly ToolStripMenuItem[] _sizeItems =
    [
        new("&Small (a quarter of the width)") { Tag = VideoInsetModel.Small },
        new("&Medium (a third)") { Tag = VideoInsetModel.Medium },
        new("&Large (half)") { Tag = VideoInsetModel.Large },
    ];
    // How long a part fades in and out, on either track's menu (an item has one menu)
    private readonly ToolStripMenuItem _fadeInItem = FadeItem("Fade &in");
    private readonly ToolStripMenuItem _fadeOutItem = FadeItem("Fade &out");
    private readonly ToolStripMenuItem _overlayFadeInItem = FadeItem("Fade &in");
    private readonly ToolStripMenuItem _overlayFadeOutItem = FadeItem("Fade &out");
    private bool _menuMarkerIsStart;
    private int _menuIndex;

    // Where a part's menu was opened, which its Split here splits at
    private TimeSpan _menuTime;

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
        _segmentMenu.Items.AddRange(
            [_splitHereItem, _splitSectionItem, _moveUpItem, new ToolStripSeparator(), _fadeInItem, _fadeOutItem, new ToolStripSeparator(), _deleteSegmentItem]);
        _deleteSegmentItem.Click += (_, _) => SegmentDeleteRequested?.Invoke(this, EventArgs.Empty);
        _splitHereItem.Click += (_, _) => SplitHere();
        _overlaySplitHereItem.Click += (_, _) => SplitHere();
        _moveUpItem.Click += (_, _) => MoveFromMenu(fromSecondTrack: false);
        _overlayMenu.Items.AddRange(
            [_overlaySplitHereItem, new ToolStripSeparator(), _pictureItem, _soundItem, _overlayFadeInItem, _overlayFadeOutItem, new ToolStripSeparator(), _moveDownItem, _deleteOverlayItem]);
        WireFade(_fadeInItem, onSecondTrack: false, isIn: true);
        WireFade(_fadeOutItem, onSecondTrack: false, isIn: false);
        WireFade(_overlayFadeInItem, onSecondTrack: true, isIn: true);
        WireFade(_overlayFadeOutItem, onSecondTrack: true, isIn: false);
        _moveDownItem.Click += (_, _) => MoveFromMenu(fromSecondTrack: true);
        _deleteOverlayItem.Click += (_, _) => SegmentDeleteRequested?.Invoke(this, EventArgs.Empty);
        _soundItem.DropDownItems.AddRange([_ownSoundItem, _bothSoundsItem, _firstSoundItem]);
        _ownSoundItem.Click += (_, _) => ChangeLook(VideoOverlaySound.Own, null);
        _bothSoundsItem.Click += (_, _) => ChangeLook(VideoOverlaySound.Both, null);
        _firstSoundItem.Click += (_, _) => ChangeLook(VideoOverlaySound.FirstTrack, null);
        _pictureItem.DropDownItems.Add(_wholePictureItem);
        _pictureItem.DropDownItems.Add(new ToolStripSeparator());
        _pictureItem.DropDownItems.AddRange(_cornerItems);
        _pictureItem.DropDownItems.Add(new ToolStripSeparator());
        _pictureItem.DropDownItems.AddRange(_sizeItems);
        _wholePictureItem.Click += (_, _) => ChangeLook(null, inset => null);

        foreach (ToolStripMenuItem corner in _cornerItems)
        {
            corner.Click += (_, _) => ChangeLook(null, inset => (inset ?? VideoInsetModel.Default) with
            {
                Corner = (VideoCorner)corner.Tag!,
            });
        }

        foreach (ToolStripMenuItem size in _sizeItems)
        {
            size.Click += (_, _) => ChangeLook(null, inset => (inset ?? VideoInsetModel.Default) with
            {
                Size = (double)size.Tag!,
            });
        }
    }

    // The part of the second track a menu was opened on, heard or seen otherwise: a sound given replaces its own, a
    // change of its corner or size (null for the whole picture) its inset
    private void ChangeLook(VideoOverlaySound? sound, Func<VideoInsetModel?, VideoInsetModel?>? inset)
    {
        if (_menuIndex >= _overlays.Count)
        {
            return;
        }

        VideoOverlayModel overlay = _overlays[_menuIndex];
        OverlayLookChanged?.Invoke(this, new VideoOverlayLookModel(
            _menuIndex,
            sound ?? overlay.Sound,
            inset is null ? overlay.Inset : inset(overlay.Inset)));
    }

    // The menu's ticks, as the part is heard and seen
    private void ShowLook(VideoOverlayModel overlay)
    {
        _ownSoundItem.Checked = overlay.Sound == VideoOverlaySound.Own;
        _bothSoundsItem.Checked = overlay.Sound == VideoOverlaySound.Both;
        _firstSoundItem.Checked = overlay.Sound == VideoOverlaySound.FirstTrack;
        _wholePictureItem.Checked = overlay.Inset is null;

        foreach (ToolStripMenuItem corner in _cornerItems)
        {
            corner.Checked = overlay.Inset?.Corner == (VideoCorner)corner.Tag!;
        }

        foreach (ToolStripMenuItem size in _sizeItems)
        {
            size.Checked = overlay.Inset is { } inset && Math.Abs(inset.Size - (double)size.Tag!) < 0.001;
        }
    }

    // None, then each length offered
    private static ToolStripMenuItem FadeItem(string text)
    {
        var item = new ToolStripMenuItem(text);
        item.DropDownItems.Add(new ToolStripMenuItem("&None") { Tag = TimeSpan.Zero });

        foreach (TimeSpan length in VideoFades.Lengths)
        {
            item.DropDownItems.Add(new ToolStripMenuItem($"{length.TotalSeconds:0.#} s") { Tag = length });
        }

        return item;
    }

    private void WireFade(ToolStripMenuItem item, bool onSecondTrack, bool isIn)
    {
        foreach (ToolStripMenuItem length in item.DropDownItems.OfType<ToolStripMenuItem>())
        {
            length.Click += (_, _) => FadeRequested?.Invoke(
                this, new VideoFadeRequestModel(onSecondTrack, _menuIndex, isIn, (TimeSpan)length.Tag!));
        }
    }

    // The fade menus' ticks, as the part fades, and only the lengths it has room for; none for a part that doesn't
    // fade: a blank, or a part shown small
    private static void ShowFades(ToolStripMenuItem fadeIn, ToolStripMenuItem fadeOut, VideoSegmentModel part, bool canFade)
    {
        (TimeSpan inLength, TimeSpan outLength) = VideoFades.LengthsOf(part);
        fadeIn.Enabled = fadeOut.Enabled = canFade;
        ShowLengths(fadeIn, inLength, VideoFades.Longest(part, isIn: true));
        ShowLengths(fadeOut, outLength, VideoFades.Longest(part, isIn: false));
    }

    private static void ShowLengths(ToolStripMenuItem item, TimeSpan current, TimeSpan longest)
    {
        foreach (ToolStripMenuItem length in item.DropDownItems.OfType<ToolStripMenuItem>())
        {
            var wanted = (TimeSpan)length.Tag!;
            length.Checked = wanted == current;
            length.Enabled = wanted <= longest;
        }
    }

    /// <summary>Raised from a part's menu, to fade it in or out this long (zero for none).</summary>
    public event EventHandler<VideoFadeRequestModel>? FadeRequested;

    /// <summary>Raised from a part of the second track's menu, to hear or see it otherwise.</summary>
    public event EventHandler<VideoOverlayLookModel>? OverlayLookChanged;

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

    /// <summary>
    ///     Raised from a part's Split here, after <see cref="PlayheadMoved"/> put the playhead where the menu was opened,
    ///     and the part was selected.
    /// </summary>
    public event EventHandler? SplitRequested;

    // The part a menu was opened on, split where it was opened: the playhead goes there, and the part there is split
    private void SplitHere()
    {
        PlayheadMoved?.Invoke(this, _menuTime);
        SplitRequested?.Invoke(this, EventArgs.Empty);
    }

    // The time a menu opened here splits at: the playhead's when it's this near, so a split put on a frame with the
    // keys isn't moved by a pixel of the mouse
    private TimeSpan SplitTimeAt(int x) =>
        Math.Abs(x - XOf(_playhead)) <= LogicalToDeviceUnits(5) ? _playhead : TimeAt(x);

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
    internal Rectangle SoundRow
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

    /// <summary>The waits found, marked over the first track while they're asked about; none to clear.</summary>
    public void ShowWaits(IReadOnlyList<(TimeSpan Start, TimeSpan End)> waits)
    {
        _waits = waits;
        Invalidate();
        Update();
    }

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

        // Zoomed in, the view follows it when it goes out of sight, as when playing
        VideoTimelineViewModel view = VideoTimelineZoom.Showing(View, Length, time);

        if (view != View)
        {
            _playhead = time;
            ShowView(view);

            return;
        }

        // Only the strips under the old and the new playhead
        InvalidatePlayhead();
        _playhead = time;
        InvalidatePlayhead();

        // The voice being recorded grows to it
        if (_recordingStart is not null)
        {
            Invalidate(SoundRow);
        }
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

    /// <summary>Where a voice being recorded started, drawn up to the playhead on the sound row; null for none.</summary>
    public void ShowRecording(TimeSpan? start)
    {
        _recordingStart = start;
        Invalidate();
    }

    /// <summary>How loud a file is along it: null for the video opened, else a video added or a sound's path.</summary>
    public void ShowWaveform(string? file, VideoWaveformModel waveform)
    {
        _waveforms[file ?? string.Empty] = waveform;
        Invalidate();
    }

    /// <summary>What the timeline shows, kept inside the video as its length changes.</summary>
    internal VideoTimelineViewModel View => _view = VideoTimelineZoom.Fitted(_view, Length);

    /// <summary>True while it shows less than the whole video.</summary>
    [Browsable(false)]
    public bool IsZoomed => View.Zoom > 1;

    /// <summary>Whether drags snap to the times things start and end at (Shift held, they don't either way).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SnapEnabled { get; set; } = true;

    // How long a time a pixel is, at the zoom now
    private double PixelTicks => View.VisibleOf(Length).Ticks / (double)Math.Max(1, Strip.Width);

    /// <summary>Where a time is drawn: outside the strip for a time not shown.</summary>
    internal float XOf(TimeSpan time)
    {
        Rectangle strip = Strip;
        VideoTimelineViewModel view = View;
        double visible = Math.Max(1, view.VisibleOf(Length).Ticks);

        return strip.Left + (float)(strip.Width * (time - view.Start).Ticks / visible);
    }

    /// <summary>The time drawn at this x, brought inside the video.</summary>
    internal TimeSpan TimeAt(int x)
    {
        Rectangle strip = Strip;
        VideoTimelineViewModel view = View;
        double part = (x - strip.Left) / (double)Math.Max(1, strip.Width);
        var time = TimeSpan.FromTicks(view.Start.Ticks + (long)(view.VisibleOf(Length).Ticks * part));

        return time < TimeSpan.Zero ? TimeSpan.Zero : time > Length ? Length : time;
    }

    /// <summary>Zoomed in a step, around the playhead when it shows, else the middle.</summary>
    public void ZoomIn() => ZoomBy(VideoTimelineZoom.Step, KeyZoomAnchor());

    /// <summary>Zoomed out a step.</summary>
    public void ZoomOut() => ZoomBy(1 / VideoTimelineZoom.Step, KeyZoomAnchor());

    /// <summary>The whole video shown.</summary>
    public void ZoomToFit() => ShowView(VideoTimelineViewModel.Whole);

    private TimeSpan KeyZoomAnchor()
    {
        float x = XOf(_playhead);

        return x >= Strip.Left && x <= Strip.Right ? _playhead : TimeAt(Strip.Left + Strip.Width / 2);
    }

    private void ZoomBy(double factor, TimeSpan anchor) =>
        ShowView(VideoTimelineZoom.ZoomedAt(View, Length, factor, anchor));

    private void ShowView(VideoTimelineViewModel view)
    {
        view = VideoTimelineZoom.Fitted(view, Length);

        if (view == View)
        {
            return;
        }

        _view = view;
        Invalidate();
    }

    // Ctrl and the wheel zoom around the pointer; the wheel alone scrolls, once zoomed in
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        double notches = e.Delta / 120.0;

        if ((ModifierKeys & Keys.Control) != 0)
        {
            ZoomBy(Math.Pow(VideoTimelineZoom.Step, notches), TimeAt(e.X));
        }
        else if (IsZoomed)
        {
            TimeSpan visible = View.VisibleOf(Length);
            ShowView(VideoTimelineZoom.ScrolledBy(View, Length, TimeSpan.FromTicks((long)(-notches * visible.Ticks / 8))));
        }

        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }
    }

    // The times a drag snaps to, but those given (what's dragged); a part of the first track's end dragged snaps only
    // to the first track's edges before it, as those after it move with it
    private void StartSnapping(IReadOnlyCollection<TimeSpan> except, TimeSpan? firstTrackBefore = null)
    {
        var targets = new List<TimeSpan> { TimeSpan.Zero, _playhead };
        TimeSpan edge = TimeSpan.Zero;

        foreach (VideoSegmentModel segment in _segments)
        {
            edge += segment.Duration;

            if (firstTrackBefore is not TimeSpan before || edge < before)
            {
                targets.Add(edge);
            }
        }

        if (firstTrackBefore is null)
        {
            targets.Add(Length);
        }

        targets.AddRange(_overlays.SelectMany(overlay => new[] { overlay.At, overlay.End }));
        targets.AddRange(_drawings.SelectMany(drawing => new[] { drawing.Start, drawing.End }));
        targets.AddRange(_sounds.SelectMany(sound => new[] { sound.Start, sound.End }));

        if (_markers is { } markers)
        {
            targets.Add(markers.Start);
            targets.Add(markers.End);
        }

        _snapTargets = [.. targets.Where(target => !except.Contains(target)).Distinct()];
        _snapLine = null;
    }

    // Snapping now: on, and Shift not held
    private bool IsSnapping => SnapEnabled && (ModifierKeys & Keys.Shift) == 0;

    private TimeSpan SnapReachTime => TimeSpan.FromTicks((long)(LogicalToDeviceUnits(SnapReach) * PixelTicks));

    // A time dragged, snapped to the target in reach, if one; the line shows where
    private TimeSpan Snapped(TimeSpan time)
    {
        TimeSpan? at = IsSnapping ? VideoSnap.Nearest(time, _snapTargets, SnapReachTime) : null;
        ShowSnapLine(at);

        return at ?? time;
    }

    // How far to move something dragged so one of its ends meets a target in reach, if one
    private TimeSpan SnappedBy(TimeSpan start, TimeSpan end)
    {
        (TimeSpan By, TimeSpan At)? snap = IsSnapping ? VideoSnap.SpanSnap(start, end, _snapTargets, SnapReachTime) : null;
        ShowSnapLine(snap?.At);

        return snap?.By ?? TimeSpan.Zero;
    }

    private void ShowSnapLine(TimeSpan? at)
    {
        if (at != _snapLine)
        {
            _snapLine = at;
            Invalidate();
        }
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
                StartSnapping([_sounds[sound].Start, _sounds[sound].End]);
                _soundDrag = (sound, soundEdge, _sounds[sound], e.X, PixelTicks);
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

                StartSnapping([_drawings[drawing].Start, _drawings[drawing].End, _playhead]);
                _drawingDrag = (drawing, drawingEdge, _drawings[drawing], e.X, PixelTicks);
                Capture = true;
            }
            else
            {
                DrawingSelected?.Invoke(this, null);
                PlayheadMoved?.Invoke(this, TimeAt(e.X));
            }

            return;
        }

        if (MarkerAt(e.Location) is bool marker && _markers is { } markers)
        {
            _markerDrag = marker;
            Capture = true;
            StartSnapping([marker ? markers.Start : markers.End]);
            MarkerMoved?.Invoke(this, new VideoMarkerDragModel(marker, Snapped(TimeAt(e.X)), IsDone: false));

            return;
        }

        double pixelTicks = PixelTicks;

        if (e.Y >= Ruler.Bottom && e.Y < Strip.Top)
        {
            PressSecondTrack(e.Location, pixelTicks);

            return;
        }

        if (e.Y >= Strip.Top && EdgeAt(e.X) is (int index, bool isStart))
        {
            VideoSegmentModel segment = _segments[index];
            TimeSpan edgeAt = VideoCuts.StartOf(_segments, index) + (isStart ? TimeSpan.Zero : segment.Duration);
            StartSnapping([edgeAt], firstTrackBefore: edgeAt);
            _trim = (index, isStart, isStart ? segment.Start : segment.End, e.X, pixelTicks, segment.Speed, false, edgeAt, !isStart);
            Capture = true;

            return;
        }

        // On the ruler a drag scrubs; on the pictures it moves the part along the track when it was selected already, else
        // selects a section once it moves past a click, or moves the part up to the second track once it goes up there
        Capture = true;
        TimeSpan time = TimeAt(e.X);

        int? pressed = e.Y >= Strip.Top ? SegmentAt(time) : null;

        if (e.Y >= Strip.Top)
        {
            StartSnapping([]);
            _section = (e.X, Snapped(time), false);
            ShowSnapLine(null);

            if (pressed is int part && !_segments[part].IsBlank)
            {
                _move = (false, part, VideoCuts.StartOf(_segments, part), e.Location, pixelTicks, false, part == _selected);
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

        StartSnapping([overlay.At, overlay.End]);

        if (edge == VideoTextEdge.None)
        {
            _move = (true, index, overlay.At, point, pixelTicks, false, true);
            PlayheadMoved?.Invoke(this, TimeAt(point.X));
        }
        else
        {
            bool isStart = edge == VideoTextEdge.Start;
            _trim = (index, isStart, isStart ? overlay.Part.Start : overlay.Part.End, point.X, pixelTicks,
                overlay.Part.Speed, true, isStart ? overlay.At : overlay.End, true);
        }
    }

    // The part pressed moving, once it has gone far enough: a part of the second track, or of the first selected before,
    // any way; another of the first only up out of it, before a section is dragged; true while it moves
    private bool DragPart(Point point)
    {
        if (_move is not { } move)
        {
            return false;
        }

        if (!move.IsMoving)
        {
            int reach = LogicalToDeviceUnits(EdgeReach);
            bool starts = move.Along
                ? Math.Abs(point.X - move.Down.X) > reach || Math.Abs(point.Y - move.Down.Y) > reach
                : point.Y < Strip.Top && _section is not { IsDragging: true };

            if (!starts)
            {
                return false;
            }

            _move = move with { IsMoving = true };
            _section = null;

            // A part of the first track snaps to anything; its own edges stay, as a blank's
            if (!move.FromSecondTrack)
            {
                StartSnapping([]);
            }
        }

        _moveDrop = DropOf(move, point);
        Cursor = Cursors.SizeAll;
        Invalidate();

        return true;
    }

    // Where a part moved is let go: on which track, and where its start goes, its start or end snapped
    private (bool ToSecondTrack, TimeSpan At) DropOf(
        (bool FromSecondTrack, int Index, TimeSpan Start, Point Down, double TicksPerPixel, bool IsMoving, bool Along) move,
        Point point)
    {
        TimeSpan at = move.Start + TimeSpan.FromTicks((long)((point.X - move.Down.X) * move.TicksPerPixel));
        TimeSpan length = move.FromSecondTrack ? _overlays[move.Index].Part.Duration : _segments[move.Index].Duration;
        at += SnappedBy(at, at + length);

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
        SectionDragged?.Invoke(this, new VideoSectionDragModel(section.From, Snapped(TimeAt(x)), isDone));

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
            MarkerMoved?.Invoke(this, new VideoMarkerDragModel(marker, Snapped(TimeAt(e.X)), IsDone: false));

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
            MarkerMoved?.Invoke(this, new VideoMarkerDragModel(marker, Snapped(TimeAt(e.X)), IsDone: true));
        }

        if (_move is { IsMoving: true } move)
        {
            (bool toSecondTrack, TimeSpan at) = DropOf(move, e.Location);
            _move = null;
            Invalidate();
            PartMoved?.Invoke(this, new VideoPartMoveModel(move.FromSecondTrack, move.Index, toSecondTrack, at));
        }

        _move = null;
        DragSection(e.X, isDone: true);
        _section = null;
        _isScrubbing = false;
        ShowSnapLine(null);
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

        if (!Capture)
        {
            ShowSnapLine(null);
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
            _menuTime = SplitTimeAt(point.X);
            _overlaySplitHereItem.Enabled = VideoTracks.CanSplit(_overlays, overlay, _menuTime);
            ShowLook(_overlays[overlay]);
            ShowFades(_overlayFadeInItem, _overlayFadeOutItem, _overlays[overlay].Part, _overlays[overlay].Inset is null);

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
        _menuTime = SplitTimeAt(point.X);
        _splitHereItem.Enabled = VideoCuts.CanSplit(_segments, _menuTime);
        _moveUpItem.Enabled = !_segments[index].IsBlank;
        ShowFades(_fadeInItem, _fadeOutItem, _segments[index], !_segments[index].IsBlank);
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

        // Zoomed in, what's past the strip's sides isn't drawn; the markers' flags reach a little further
        Rectangle strip = Strip;
        int margin = LogicalToDeviceUnits(12);
        graphics.SetClip(new Rectangle(strip.Left, 0, strip.Width, ClientSize.Height));
        DrawSecondTrack(graphics);

        for (int index = 0; index < _segments.Count; index++)
        {
            DrawSegment(graphics, index);
        }

        DrawGaps(graphics);
        DrawWaits(graphics);
        DrawMoving(graphics);

        DrawDrawings(graphics);
        DrawSounds(graphics);
        DrawRecording(graphics);
        DrawSnapLine(graphics);

        graphics.SetClip(new Rectangle(strip.Left - margin, 0, strip.Width + 2 * margin, ClientSize.Height));
        DrawMarkers(graphics);
        DrawPlayhead(graphics);
        graphics.ResetClip();
    }

    // The waits found, orange over the first track, with a border to tell two side by side apart
    private void DrawWaits(Graphics graphics)
    {
        if (_waits.Count == 0)
        {
            return;
        }

        Rectangle strip = Strip;
        using var fill = new HatchBrush(HatchStyle.BackwardDiagonal, Color.FromArgb(230, 255, 140, 0), Color.FromArgb(110, 255, 140, 0));
        using var border = new Pen(Color.FromArgb(255, 140, 0), LogicalToDeviceUnits(2)) { Alignment = PenAlignment.Inset };

        foreach ((TimeSpan start, TimeSpan end) in _waits)
        {
            var box = RectangleF.FromLTRB(XOf(start), strip.Top, Math.Max(XOf(start) + 2, XOf(end)), strip.Bottom);
            graphics.FillRectangle(fill, box);
            graphics.DrawRectangle(border, box.X, box.Y, box.Width, box.Height - 1);
        }
    }

    // Where a drag snapped, across the rows
    private void DrawSnapLine(Graphics graphics)
    {
        if (_snapLine is not TimeSpan at)
        {
            return;
        }

        float x = XOf(at);
        using var pen = new Pen(Color.FromArgb(255, 196, 0), LogicalToDeviceUnits(1)) { DashStyle = DashStyle.Dash };
        graphics.DrawLine(pen, x, SecondTrack.Top, x, SoundRow.Bottom);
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

    private VideoTrimModel TrimOf(
        (int Index, bool IsStart, TimeSpan Source, int X, double PixelTicks, double Speed, bool OnSecondTrack, TimeSpan EdgeAt, bool Snaps) trim,
        int x,
        bool isDone)
    {
        // At the timeline's scale when the drag started: it changes as the part grows or shrinks. Where the edge goes
        // on the timeline, snapped, then that far in the file at its speed
        TimeSpan edge = trim.EdgeAt + TimeSpan.FromTicks((long)((x - trim.X) * trim.PixelTicks));
        edge = trim.Snaps ? Snapped(edge) : edge;
        TimeSpan source = trim.Source + TimeSpan.FromTicks((long)((edge - trim.EdgeAt).Ticks * trim.Speed));

        return new VideoTrimModel(trim.Index, trim.IsStart, source, isDone) { OnSecondTrack = trim.OnSecondTrack };
    }

    // How far a drawing or a sound dragged moves: its ends snapped, the one dragged or the nearer of both
    private TimeSpan MovedBy(VideoTextEdge edge, TimeSpan start, TimeSpan end, int fromX, double ticksPerPixel, int x)
    {
        TimeSpan moved = TimeSpan.FromTicks((long)((x - fromX) * ticksPerPixel));

        return edge switch
        {
            VideoTextEdge.Start => Snapped(start + moved) - start,
            VideoTextEdge.End => Snapped(end + moved) - end,
            _ => moved + SnappedBy(start + moved, end + moved),
        };
    }

    private VideoDrawingDragModel DrawingDragOf(
        (int Index, VideoTextEdge Edge, VideoDrawingModel Drawing, int X, double TicksPerPixel) drag,
        int x,
        bool isDone)
    {
        TimeSpan moved = MovedBy(drag.Edge, drag.Drawing.Start, drag.Drawing.End, drag.X, drag.TicksPerPixel, x);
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
    private VideoSoundDragModel SoundDragOf(
        (int Index, VideoTextEdge Edge, VideoSoundModel Sound, int X, double TicksPerPixel) drag,
        int x,
        bool isDone)
    {
        TimeSpan moved = MovedBy(drag.Edge, drag.Sound.Start, drag.Sound.End, drag.X, drag.TicksPerPixel, x);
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
        VideoTimelineViewModel view = View;
        double from = view.Start.TotalSeconds;
        double seconds = view.VisibleOf(Length).TotalSeconds;

        // A mark every 1, 2, 5, 10... seconds of what shows, at least 70 pixels apart, with its time
        double[] steps = [0.1, 0.2, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 1800, 3600];
        double minimum = seconds * LogicalToDeviceUnits(70) / Math.Max(1, ruler.Width);
        double step = steps.FirstOrDefault(candidate => candidate >= minimum, steps[^1]);
        using var pen = new Pen(Color.FromArgb(110, 110, 110));
        using var brush = new SolidBrush(ForeColor);
        GraphicsState state = graphics.Save();
        graphics.SetClip(new Rectangle(ruler.Left, ruler.Top, ruler.Width + LogicalToDeviceUnits(12), ruler.Height));

        for (long mark = (long)Math.Floor(from / step); mark * step <= Math.Min(from + seconds, Length.TotalSeconds); mark++)
        {
            TimeSpan time = TimeSpan.FromSeconds(Math.Round(mark * step, 1));
            float x = XOf(time);
            graphics.DrawLine(pen, x, ruler.Bottom - LogicalToDeviceUnits(6), x, ruler.Bottom);
            string text = VideoCuts.Format(time);

            // Tenths only for steps under a second
            text = step < 1 ? text : text[..^2];
            graphics.DrawString(text, Font, brush, x + LogicalToDeviceUnits(2), ruler.Top + LogicalToDeviceUnits(2));
        }

        graphics.Restore(state);

        // Zoomed in, a bar along the ruler's bottom says which part of the video shows
        if (view.Zoom > 1)
        {
            int height = LogicalToDeviceUnits(3);
            var track = new RectangleF(ruler.Left, ruler.Bottom - height, ruler.Width, height);
            float left = ruler.Left + (float)(ruler.Width * view.Start.Ticks / Math.Max(1.0, Length.Ticks));
            using var back = new SolidBrush(Color.FromArgb(60, 60, 60));
            using var thumb = new SolidBrush(Color.FromArgb(64, 196, 255));
            graphics.FillRectangle(back, track);
            graphics.FillRectangle(thumb, left, track.Top, Math.Max(height, (float)(ruler.Width / view.Zoom)), height);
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
            DrawPart(graphics, _overlays[index].Part, OverlayBoxOf(index), _selectedOverlay == index, LookOf(_overlays[index]));
        }
    }

    /// <summary>True while a part is dragged, shown where it would go; for the tests.</summary>
    internal bool IsMovingPart => _move is { IsMoving: true };

    // A part of the second track's label for how it's seen and heard, when not over the whole of the first; null then
    private static string? LookOf(VideoOverlayModel overlay)
    {
        string[] looks =
        [
            .. overlay.Inset is VideoInsetModel inset ? [$"Small, {VideoInsets.NameOf(inset.Corner)}"] : Array.Empty<string>(),
            .. overlay.Sound switch
            {
                VideoOverlaySound.Both => ["Both sounds"],
                VideoOverlaySound.FirstTrack => ["Muted"],
                _ => Array.Empty<string>(),
            },
        ];

        return looks.Length > 0 ? string.Join(", ", looks) : null;
    }

    // The part being moved, see-through where it would go if let go now
    private void DrawMoving(Graphics graphics)
    {
        if (_move is not { IsMoving: true } move)
        {
            return;
        }

        VideoSegmentModel part = move.FromSecondTrack ? _overlays[move.Index].Part : _segments[move.Index];
        (bool toSecondTrack, TimeSpan at) = _moveDrop;
        Rectangle row = toSecondTrack ? SecondTrack : Strip;
        var box = RectangleF.FromLTRB(XOf(at), row.Top, XOf(at + part.Duration), row.Bottom);
        using var fill = new SolidBrush(Color.FromArgb(110, 255, 196, 0));
        using var border = new Pen(Color.FromArgb(255, 196, 0), LogicalToDeviceUnits(2)) { DashStyle = DashStyle.Dash };
        graphics.FillRectangle(fill, box);
        graphics.DrawRectangle(border, box.X, box.Y, Math.Max(1, box.Width - 1), box.Height - 1);

        // Along the first track, a line where it goes among the others
        if (!move.FromSecondTrack && !toSecondTrack)
        {
            float x = XOf(VideoTracks.ReorderPlace(_segments, move.Index, at).Line);
            using var line = new Pen(Color.FromArgb(255, 196, 0), LogicalToDeviceUnits(3));
            graphics.DrawLine(line, x, Strip.Top - LogicalToDeviceUnits(4), x, Strip.Bottom);
        }
    }

    // A part's fades as shaded wedges at its ends, dark at the edge, with the line the picture's brightness follows
    private void DrawFades(Graphics graphics, VideoSegmentModel segment, RectangleF box)
    {
        (TimeSpan fadeIn, TimeSpan fadeOut) = VideoFades.LengthsOf(segment);

        if (segment.Duration <= TimeSpan.Zero || (fadeIn <= TimeSpan.Zero && fadeOut <= TimeSpan.Zero))
        {
            return;
        }

        using var shade = new SolidBrush(Color.FromArgb(150, 0, 0, 0));
        using var line = new Pen(Color.FromArgb(230, 230, 230), LogicalToDeviceUnits(1));
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        if (fadeIn > TimeSpan.Zero)
        {
            float x = box.Left + (float)(box.Width * fadeIn.Ticks / segment.Duration.Ticks);
            graphics.FillPolygon(shade, [new PointF(box.Left, box.Top), new PointF(x, box.Top), new PointF(box.Left, box.Bottom)]);
            graphics.DrawLine(line, box.Left, box.Bottom, x, box.Top);
        }

        if (fadeOut > TimeSpan.Zero)
        {
            float x = box.Right - (float)(box.Width * fadeOut.Ticks / segment.Duration.Ticks);
            graphics.FillPolygon(shade, [new PointF(box.Right, box.Top), new PointF(x, box.Top), new PointF(box.Right, box.Bottom)]);
            graphics.DrawLine(line, x, box.Top, box.Right, box.Bottom);
        }

        graphics.SmoothingMode = SmoothingMode.Default;
    }

    // A part, of either track, in its box: its file's pictures (black for a blank), its file's name when it isn't the
    // video opened, its speed when it isn't its own, and grips on its edges
    private void DrawPart(Graphics graphics, VideoSegmentModel segment, RectangleF box, bool isSelected, string? look = null)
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
            // Only the tiles that show, which zoomed in are a few of many
            float first = left + MathF.Floor(Math.Max(0, Strip.Left - left) / tile) * tile;
            float last = Math.Min(right, Strip.Right);

            for (float x = first; x < last; x += tile)
            {
                float middle = Math.Min(x + tile / 2, right);
                TimeSpan source = segment.Start + TimeSpan.FromTicks(
                    (long)(segment.FileLength.Ticks * (middle - left) / Math.Max(1, right - left)));
                graphics.DrawImage(Nearest(pictures, source), new RectangleF(x, box.Top, tile, box.Height));
            }
        }

        // Its sound along the bottom, over a dark band so it reads over any picture; dimmer at another speed, which
        // plays it but saves the part silent
        if (!segment.IsBlank && _waveforms.TryGetValue(segment.File ?? string.Empty, out VideoWaveformModel? waveform))
        {
            var band = RectangleF.FromLTRB(left, box.Bottom - box.Height * 0.4f, right, box.Bottom);
            using (var shade = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
            {
                graphics.FillRectangle(shade, band);
            }

            band.Inflate(0, -LogicalToDeviceUnits(2));
            Color wave = segment.Speed == 1 ? Color.FromArgb(220, 130, 210, 255) : Color.FromArgb(110, 130, 210, 255);
            DrawWaveform(graphics, waveform, band, segment.Start, segment.End, wave);
        }

        DrawFades(graphics, segment, box);

        // What it is, when it isn't the video opened at its own speed, in a dark label at the top left
        string[] labels =
        [
            .. segment.IsBlank ? ["Blank"] : segment.File is string file ? [Path.GetFileName(file)] : Array.Empty<string>(),
            .. segment.Speed != 1 ? [VideoCuts.FormatSpeed(segment.Speed)] : Array.Empty<string>(),
            .. look is null ? Array.Empty<string>() : [look],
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

    // The voice being recorded, a red bar from where it started to the playhead, over the sounds
    private void DrawRecording(Graphics graphics)
    {
        if (_recordingStart is not TimeSpan start || _playhead <= start)
        {
            return;
        }

        Rectangle row = SoundRow;
        float left = Math.Max(XOf(start), Strip.Left);
        float right = Math.Min(XOf(_playhead), Strip.Right);

        if (right <= left)
        {
            return;
        }

        var box = new RectangleF(left, row.Top + LogicalToDeviceUnits(2), right - left, row.Height - LogicalToDeviceUnits(4));
        using var fill = new SolidBrush(Color.FromArgb(200, 198, 40, 40));
        using var ink = new SolidBrush(Color.White);
        using var format = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        graphics.FillRectangle(fill, box);
        graphics.DrawString("Recording...", Font, ink, box, format);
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
            graphics.DrawString("Sounds: Add sound puts a music or voice file at the playhead, or Record voice records one", Font, label, row, format);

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

            // Its sound, over the part of its file it plays, under its name
            if (_waveforms.TryGetValue(sound.Path, out VideoWaveformModel? waveform))
            {
                RectangleF inner = RectangleF.Inflate(box, 0, -LogicalToDeviceUnits(2));
                Color wave = sound.Volume > 0 ? Color.FromArgb(150, 200, 255, 200) : Color.FromArgb(90, 200, 220, 200);
                DrawWaveform(graphics, waveform, inner, sound.FileStart, sound.FileStart + (sound.End - sound.Start), wave);
            }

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

    // How loud a file is from one of its times to another, across a box: a line a pixel, up and down from the middle as
    // high as the loudest there. Only the pixels that show, which zoomed in are a few of many
    private void DrawWaveform(Graphics graphics, VideoWaveformModel waveform, RectangleF box, TimeSpan from, TimeSpan to, Color color)
    {
        float first = MathF.Floor(Math.Max(box.Left, Strip.Left));
        float last = Math.Min(box.Right, Strip.Right);
        float middle = box.Top + box.Height / 2;
        float half = box.Height / 2;
        double ticksPerPixel = (to - from).Ticks / (double)Math.Max(1, box.Width);
        using var pen = new Pen(color, 1);

        for (float x = first; x < last; x++)
        {
            TimeSpan start = from + TimeSpan.FromTicks((long)((x - box.Left) * ticksPerPixel));
            TimeSpan end = start + TimeSpan.FromTicks((long)Math.Max(1, ticksPerPixel));
            float height = (float)(waveform.PeakBetween(start, end) * half);

            if (height >= 0.5f)
            {
                graphics.DrawLine(pen, x, middle - height, x, middle + height);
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
