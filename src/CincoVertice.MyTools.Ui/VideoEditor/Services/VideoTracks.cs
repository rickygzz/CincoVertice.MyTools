using CincoVertice.MyTools.Ui.VideoEditor.Models;

namespace CincoVertice.MyTools.Ui.VideoEditor.Services;

/// <summary>
///     The two tracks: the first, parts one after the other (<see cref="VideoCuts"/>), blank where one went to the
///     second; the second, parts each at a time of their own, never over each other, covering the first where they
///     play. Moves parts between them and along the second. Lists are never changed in place.
/// </summary>
public static class VideoTracks
{
    /// <summary>How long the result plays: to the end of the first track, or of the last part of the second, the later.</summary>
    public static TimeSpan LengthOf(IReadOnlyList<VideoSegmentModel> segments, IReadOnlyList<VideoOverlayModel> overlays)
    {
        TimeSpan first = VideoCuts.LengthOf(segments);

        return overlays.Count == 0 ? first : Max(first, overlays.Max(overlay => overlay.End));
    }

    /// <summary>The part of the second track playing at this time, if one.</summary>
    public static int? OverlayAt(IReadOnlyList<VideoOverlayModel> overlays, TimeSpan time)
    {
        for (int index = 0; index < overlays.Count; index++)
        {
            if (overlays[index].Covers(time))
            {
                return index;
            }
        }

        return null;
    }

    /// <summary>
    ///     What is seen at this time of the result, over the whole picture: the part of the second track playing then,
    ///     unless it's shown small (<see cref="InsetAt"/>), else the first track's; null where nothing plays (a blank,
    ///     or past the first track's end). Its time in its file is inside it, at least a millisecond before its end,
    ///     since its end is past its last frame; at the first track's end, its last frame.
    /// </summary>
    public static (VideoSegmentModel Part, TimeSpan Source)? ShownAt(
        IReadOnlyList<VideoSegmentModel> segments,
        IReadOnlyList<VideoOverlayModel> overlays,
        TimeSpan time)
    {
        if (OverlayAt(overlays, time) is int index && overlays[index].Inset is null)
        {
            VideoOverlayModel overlay = overlays[index];
            VideoSegmentModel part = overlay.Part;

            return (part, Inside(part, part.Start + part.FileOffsetOf(time - overlay.At)));
        }

        // Past the first track: nothing, but at the end of a part of the second track that ends there, its last frame
        if (segments.Count == 0 || time > VideoCuts.LengthOf(segments))
        {
            VideoOverlayModel? ending = overlays.FirstOrDefault(overlay => overlay.End == time && overlay.Inset is null);

            return ending is null ? null : (ending.Part, Inside(ending.Part, ending.Part.End));
        }

        (int at, TimeSpan source) = VideoCuts.At(segments, time);
        VideoSegmentModel segment = segments[at];

        return segment.IsBlank ? null : (segment, Inside(segment, source));
    }

    /// <summary>
    ///     The part of the second track shown small at this time of the result, over what <see cref="ShownAt"/> gives,
    ///     and its time in its file, as there; also at its end, when that's the result's end.
    /// </summary>
    public static (VideoOverlayModel Overlay, TimeSpan Source)? InsetAt(
        IReadOnlyList<VideoOverlayModel> overlays,
        TimeSpan time,
        TimeSpan length)
    {
        VideoOverlayModel? overlay = overlays.FirstOrDefault(overlay => overlay.Inset is not null
            && (overlay.Covers(time) || (overlay.End == time && time == length)));

        return overlay is null
            ? null
            : (overlay, Inside(overlay.Part, overlay.Part.Start + overlay.Part.FileOffsetOf(time - overlay.At)));
    }

    /// <summary>
    ///     A part of the first track moved to the second, its start at <paramref name="at"/> (or the nearest time where
    ///     it fits): a blank as long is left where it was, so the rest of the first track keeps its times.
    /// </summary>
    public static (IReadOnlyList<VideoSegmentModel> Segments, IReadOnlyList<VideoOverlayModel> Overlays, int Index) ToSecondTrack(
        IReadOnlyList<VideoSegmentModel> segments,
        IReadOnlyList<VideoOverlayModel> overlays,
        int index,
        TimeSpan at)
    {
        VideoSegmentModel part = segments[index];

        if (part.IsBlank)
        {
            return (segments, overlays, -1);
        }

        var left = segments.ToList();
        left[index] = VideoSegmentModel.Blank(part.Duration);
        (IReadOnlyList<VideoOverlayModel> placed, int added) = Added(overlays, part, at);

        return (Merged(left), placed, added);
    }

    /// <summary>
    ///     A part of the second track moved to the first, at <paramref name="at"/>: into the blank there, as much of it as
    ///     the part needs, pushing what comes after only when the blank is too short; between two parts, before the one
    ///     there, or after it when past its middle; past the end, after a blank to there.
    /// </summary>
    public static (IReadOnlyList<VideoSegmentModel> Segments, IReadOnlyList<VideoOverlayModel> Overlays, int Index) ToFirstTrack(
        IReadOnlyList<VideoSegmentModel> segments,
        IReadOnlyList<VideoOverlayModel> overlays,
        int index,
        TimeSpan at)
    {
        VideoSegmentModel part = overlays[index].Part;
        var rest = overlays.ToList();
        rest.RemoveAt(index);
        (IReadOnlyList<VideoSegmentModel> placed, int added) = Inserted(segments, part, at);

        return (placed, rest, added);
    }

    /// <summary>A part of the second track moved to start at <paramref name="at"/>, or the nearest time where it fits.</summary>
    public static (IReadOnlyList<VideoOverlayModel> Overlays, int Index) Moved(
        IReadOnlyList<VideoOverlayModel> overlays,
        int index,
        TimeSpan at)
    {
        var rest = overlays.ToList();
        rest.RemoveAt(index);

        return Placed(rest, overlays[index], at);
    }

    /// <summary>A part put on the second track at <paramref name="at"/>, or the nearest time where it fits.</summary>
    public static (IReadOnlyList<VideoOverlayModel> Overlays, int Index) Added(
        IReadOnlyList<VideoOverlayModel> overlays,
        VideoSegmentModel part,
        TimeSpan at) =>
        Placed(overlays, new VideoOverlayModel(part, at), at);

    // A part of the second track, as it is seen and heard, put at a time or the nearest where it fits
    private static (IReadOnlyList<VideoOverlayModel> Overlays, int Index) Placed(
        IReadOnlyList<VideoOverlayModel> overlays,
        VideoOverlayModel overlay,
        TimeSpan at)
    {
        VideoOverlayModel added = overlay with { At = FreeTimeNear(overlays, overlay.Part.Duration, at) };
        var placed = overlays.ToList();
        placed.Add(added);
        placed.Sort((first, second) => first.At.CompareTo(second.At));

        // Never two at the same time, so the one at its time is it
        return (placed, placed.FindIndex(overlay => overlay.At == added.At));
    }

    /// <summary>
    ///     The start nearest <paramref name="at"/>, at zero or later, where something this long plays over none of
    ///     these.
    /// </summary>
    public static TimeSpan FreeTimeNear(IReadOnlyList<VideoOverlayModel> overlays, TimeSpan length, TimeSpan at)
    {
        IEnumerable<TimeSpan> candidates = overlays
            .SelectMany(overlay => new[] { overlay.End, overlay.At - length })
            .Prepend(at)
            .Select(time => Max(time, TimeSpan.Zero));

        return candidates
            .Where(start => overlays.All(overlay => start + length <= overlay.At || start >= overlay.End))
            .OrderBy(start => (start - at).Duration())
            .ThenBy(start => start)
            .First();
    }

    /// <summary>
    ///     A part of the second track with an edge moved to this time of its file, as <see cref="VideoCuts.Trimmed"/>
    ///     does on the first: its start moves when it plays too, so its end stays. Unchanged when that would put it
    ///     over another part, or before the start.
    /// </summary>
    public static IReadOnlyList<VideoOverlayModel> Trimmed(
        IReadOnlyList<VideoOverlayModel> overlays,
        int index,
        bool isStart,
        TimeSpan source,
        TimeSpan fileLength)
    {
        if (index < 0 || index >= overlays.Count)
        {
            return overlays;
        }

        VideoOverlayModel overlay = overlays[index];
        VideoSegmentModel part = VideoCuts.Trimmed([overlay.Part], 0, isStart, source, fileLength)[0];
        VideoOverlayModel trimmed = isStart
            ? overlay with { Part = part, At = overlay.End - part.Duration }
            : overlay with { Part = part };

        return Replaced(overlays, index, trimmed);
    }

    /// <summary>A part of the second track played at another speed, from the same start; unchanged when it then reaches the next.</summary>
    public static IReadOnlyList<VideoOverlayModel> WithSpeed(IReadOnlyList<VideoOverlayModel> overlays, int index, double speed)
    {
        if (index < 0 || index >= overlays.Count)
        {
            return overlays;
        }

        IReadOnlyList<VideoSegmentModel> sped = VideoCuts.WithSpeed([overlays[index].Part], 0, speed);

        return Replaced(overlays, index, overlays[index] with { Part = sped[0] });
    }

    /// <summary>True when the part of the second track playing at this time can be split there (<see cref="VideoCuts.CanSplit"/>).</summary>
    public static bool CanSplit(IReadOnlyList<VideoOverlayModel> overlays, int index, TimeSpan time) =>
        index >= 0 && index < overlays.Count && overlays[index].Covers(time)
        && VideoCuts.CanSplit([overlays[index].Part], time - overlays[index].At);

    /// <summary>A part of the second track made two at this time of the result; unchanged when it can't be.</summary>
    public static IReadOnlyList<VideoOverlayModel> Split(IReadOnlyList<VideoOverlayModel> overlays, int index, TimeSpan time)
    {
        if (!CanSplit(overlays, index, time))
        {
            return overlays;
        }

        VideoOverlayModel overlay = overlays[index];
        IReadOnlyList<VideoSegmentModel> parts = VideoCuts.Split([overlay.Part], time - overlay.At);
        var split = overlays.ToList();
        split[index] = overlay with { Part = parts[0] };
        split.Insert(index + 1, overlay with { Part = parts[1], At = overlay.At + parts[0].Duration });

        return split;
    }

    /// <summary>
    ///     Only what plays from <paramref name="start"/> to <paramref name="end"/>, as <see cref="VideoCuts.Between"/>
    ///     keeps of the first track: the parts of the second track outside go, those across either time are cut there,
    ///     and all start <paramref name="start"/> sooner. A piece shorter than <see cref="VideoCuts.MinLength"/> goes.
    /// </summary>
    public static IReadOnlyList<VideoOverlayModel> Between(IReadOnlyList<VideoOverlayModel> overlays, TimeSpan start, TimeSpan end)
    {
        var kept = new List<VideoOverlayModel>();

        foreach (VideoOverlayModel overlay in overlays)
        {
            TimeSpan from = Max(start, overlay.At);
            TimeSpan to = Min(end, overlay.End);

            if (to <= from)
            {
                continue;
            }

            VideoSegmentModel part = overlay.Part;
            VideoSegmentModel piece = part with
            {
                Start = part.Start + part.FileOffsetOf(from - overlay.At),
                End = Min(part.Start + part.FileOffsetOf(to - overlay.At), part.End),
            };

            if (piece.FileLength >= VideoCuts.MinLength)
            {
                kept.Add(overlay with { Part = piece, At = from - start });
            }
        }

        return kept;
    }

    /// <summary>
    ///     What plays, as one track of pieces one after the other: the second track's parts where they play, the
    ///     first's elsewhere (cut where those start and end), and blanks past the first's end up to a part of the second.
    ///     So a part of the second covers the first, its picture and its sound. Played and saved as this. Pieces that
    ///     go on from each other (the same file at the same speed, or two blanks) are one. A part played over the first
    ///     (<see cref="VideoOverlayModel.IsLayered"/>) leaves it in, cut where it starts and ends, and muted under it when
    ///     it has its own sound only: the source plays it over this.
    /// </summary>
    public static IReadOnlyList<VideoSegmentModel> Flattened(
        IReadOnlyList<VideoSegmentModel> segments,
        IReadOnlyList<VideoOverlayModel> overlays)
    {
        if (overlays.Count == 0)
        {
            return segments;
        }

        TimeSpan first = VideoCuts.LengthOf(segments);
        TimeSpan length = LengthOf(segments, overlays);
        var bounds = new SortedSet<TimeSpan> { TimeSpan.Zero, length };
        TimeSpan start = TimeSpan.Zero;

        foreach (VideoSegmentModel segment in segments)
        {
            start += segment.Duration;
            bounds.Add(start);
        }

        foreach (VideoOverlayModel overlay in overlays)
        {
            bounds.Add(overlay.At);
            bounds.Add(overlay.End);
        }

        TimeSpan[] times = [.. bounds.Where(time => time <= length)];
        var pieces = new List<VideoSegmentModel>();

        for (int index = 0; index + 1 < times.Length; index++)
        {
            TimeSpan from = times[index];
            TimeSpan to = times[index + 1];
            VideoSegmentModel piece;

            VideoOverlayModel? overlay = OverlayAt(overlays, from) is int covering ? overlays[covering] : null;

            if (overlay is { IsLayered: false })
            {
                piece = Slice(overlay.Part, from - overlay.At, to - overlay.At);
            }
            else if (from < first)
            {
                int at = VideoCuts.At(segments, from).Index;
                TimeSpan segmentStart = VideoCuts.StartOf(segments, at);
                piece = Slice(segments[at], from - segmentStart, to - segmentStart);

                // Under a part played over it with its own sound only
                if (overlay is { MutesFirstTrack: true } && !piece.IsBlank)
                {
                    piece = piece with { IsMuted = true };
                }
            }
            else
            {
                piece = VideoSegmentModel.Blank(to - from);
            }

            Append(pieces, piece);
        }

        return pieces;
    }

    // The piece of a part played from one time of it to another
    private static VideoSegmentModel Slice(VideoSegmentModel part, TimeSpan from, TimeSpan to)
    {
        if (part.IsBlank)
        {
            return VideoSegmentModel.Blank(to - from);
        }

        TimeSpan end = part.Start + part.FileOffsetOf(to);

        return part with { Start = part.Start + part.FileOffsetOf(from), End = end < part.End ? end : part.End };
    }

    // A piece after the others, made one with the last when it goes on from it
    private static void Append(List<VideoSegmentModel> pieces, VideoSegmentModel piece)
    {
        if (piece.FileLength <= TimeSpan.Zero)
        {
            return;
        }

        VideoSegmentModel? last = pieces.Count > 0 ? pieces[^1] : null;

        if (last is { IsBlank: true } && piece.IsBlank)
        {
            pieces[^1] = VideoSegmentModel.Blank(last.FileLength + piece.FileLength);
        }
        else if (last is { IsBlank: false } && !piece.IsBlank && last.File == piece.File && last.Speed == piece.Speed
            && last.IsMuted == piece.IsMuted
            && last.End == piece.Start)
        {
            pieces[^1] = last with { End = piece.End };
        }
        else
        {
            pieces.Add(piece);
        }
    }

    /// <summary>The list without this part.</summary>
    public static IReadOnlyList<VideoOverlayModel> Delete(IReadOnlyList<VideoOverlayModel> overlays, int index) =>
        [.. overlays.Where((_, other) => other != index)];

    /// <summary>
    ///     Where a part of the first track dragged along it goes when its start is let go at <paramref name="at"/>:
    ///     before the first of the other parts whose middle is past its own middle (<paramref name="Position"/>, among
    ///     the others), and the time of that place as the track is now, where the timeline shows a line.
    /// </summary>
    public static (int Position, TimeSpan Line) ReorderPlace(IReadOnlyList<VideoSegmentModel> segments, int index, TimeSpan at)
    {
        TimeSpan middle = at + segments[index].Duration / 2;
        int position = 0;
        TimeSpan line = TimeSpan.Zero;
        TimeSpan start = TimeSpan.Zero;

        for (int other = 0; other < segments.Count; other++)
        {
            TimeSpan end = start + segments[other].Duration;

            if (other != index)
            {
                if (start + segments[other].Duration / 2 >= middle)
                {
                    return (position, start);
                }

                position++;
                line = end;
            }

            start = end;
        }

        return (position, line);
    }

    /// <summary>
    ///     A part of the first track moved along it (<see cref="ReorderPlace"/>), the parts between closing up behind it,
    ///     and where it is now; unchanged, with its index, for a blank or a place it's already at.
    /// </summary>
    public static (IReadOnlyList<VideoSegmentModel> Segments, int Index) Reordered(
        IReadOnlyList<VideoSegmentModel> segments,
        int index,
        TimeSpan at)
    {
        if (index < 0 || index >= segments.Count || segments[index].IsBlank)
        {
            return (segments, index);
        }

        int position = ReorderPlace(segments, index, at).Position;

        if (position == index)
        {
            return (segments, index);
        }

        VideoSegmentModel part = segments[index];
        var result = segments.ToList();
        result.RemoveAt(index);
        result.Insert(position, part);
        IReadOnlyList<VideoSegmentModel> merged = Merged(result);

        // Blanks made one before it move it back; the part is the same object, never a blank
        for (int found = 0; found < merged.Count; found++)
        {
            if (ReferenceEquals(merged[found], part))
            {
                return (merged, found);
            }
        }

        return (merged, position);
    }

    /// <summary>Blanks side by side made one, and none of no length.</summary>
    public static IReadOnlyList<VideoSegmentModel> Merged(IReadOnlyList<VideoSegmentModel> segments)
    {
        var merged = new List<VideoSegmentModel>();

        foreach (VideoSegmentModel segment in segments)
        {
            if (segment.IsBlank && segment.FileLength <= TimeSpan.Zero)
            {
                continue;
            }

            if (segment.IsBlank && merged.Count > 0 && merged[^1].IsBlank)
            {
                merged[^1] = VideoSegmentModel.Blank(merged[^1].Duration + segment.Duration);
            }
            else
            {
                merged.Add(segment);
            }
        }

        return merged;
    }

    // A part put into the first track at a time, and where it went
    private static (IReadOnlyList<VideoSegmentModel> Segments, int Index) Inserted(
        IReadOnlyList<VideoSegmentModel> segments,
        VideoSegmentModel part,
        TimeSpan at)
    {
        TimeSpan length = VideoCuts.LengthOf(segments);
        var result = segments.ToList();

        if (at >= length || segments.Count == 0)
        {
            // Past the end: a blank up to where it was let go
            if (at > length)
            {
                result.Add(VideoSegmentModel.Blank(at - length));
            }

            result.Add(part);
            IReadOnlyList<VideoSegmentModel> appended = Merged(result);

            return (appended, appended.Count - 1);
        }

        (int index, _) = VideoCuts.At(segments, Max(at, TimeSpan.Zero));
        VideoSegmentModel there = segments[index];
        TimeSpan thereStart = VideoCuts.StartOf(segments, index);

        if (there.IsBlank)
        {
            // Into the blank: what's left before it, the part, and what's left of the blank after it
            TimeSpan before = Max(at, thereStart) - thereStart;
            TimeSpan after = Max(TimeSpan.Zero, there.Duration - before - part.Duration);
            result.RemoveAt(index);
            result.InsertRange(index, [VideoSegmentModel.Blank(before), part, VideoSegmentModel.Blank(after)]);
            // The track had no blanks side by side, so only the empty ones made here go
            return (Merged(result), before > TimeSpan.Zero ? index + 1 : index);
        }

        int position = at - thereStart > there.Duration / 2 ? index + 1 : index;
        result.Insert(position, part);

        return (result, position);
    }

    private static IReadOnlyList<VideoOverlayModel> Replaced(
        IReadOnlyList<VideoOverlayModel> overlays,
        int index,
        VideoOverlayModel changed)
    {
        var others = overlays.Where((_, other) => other != index).ToList();

        if (changed.At < TimeSpan.Zero || others.Any(other => changed.At < other.End && changed.End > other.At))
        {
            return overlays;
        }

        var result = overlays.ToList();
        result[index] = changed;

        return result;
    }

    // Inside the part, a millisecond before its end at most, where its last frame is
    private static TimeSpan Inside(VideoSegmentModel part, TimeSpan source) =>
        source < part.Start ? part.Start
        : source > part.End - TimeSpan.FromMilliseconds(1) ? Max(part.Start, part.End - TimeSpan.FromMilliseconds(1))
        : source;

    private static TimeSpan Max(TimeSpan first, TimeSpan second) => first > second ? first : second;

    private static TimeSpan Min(TimeSpan first, TimeSpan second) => first < second ? first : second;
}
