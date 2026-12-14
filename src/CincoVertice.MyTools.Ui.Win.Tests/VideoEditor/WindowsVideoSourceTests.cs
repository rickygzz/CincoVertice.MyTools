using System.Drawing;
using CincoVertice.MyTools.Ui.Snipping.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Interfaces;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using CincoVertice.MyTools.Ui.Win.VideoEditor.Services;
using Windows.Media.Editing;
using Windows.Media.MediaProperties;
using Windows.Storage;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.VideoEditor;

/// <summary>
///     With Windows' own editing, on a video it makes first: two seconds red, two green, two blue. No screen needed.
/// </summary>
[Trait("Category", "Desktop")]
public sealed class WindowsVideoSourceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "WindowsVideoSourceTests_" + Guid.NewGuid());

    public WindowsVideoSourceTests()
    {
        Directory.CreateDirectory(_folder);
    }

    private string Input => Path.Combine(_folder, "colors.mp4");

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Windows' objects may hold the files until they're collected; the temporary folder is cleaned up anyway
        }
    }

    [Fact]
    public async Task Open_GivesItsLengthAndSize_AndFramesAtTheirTimes()
    {
        // Arrange
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);

        // Act
        VideoInfoModel video = await source.OpenAsync(Input);
        using Bitmap red = ImageOf(await source.FrameAtAsync(null, TimeSpan.FromSeconds(1), 320, 240));
        using Bitmap blue = ImageOf(await source.FrameAtAsync(null, TimeSpan.FromSeconds(5), 320, 240));
        IReadOnlyList<byte[]> pictures = await source.FramesAtAsync(null, [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3)], 60);

        // Assert
        Assert.InRange(video.Duration.TotalSeconds, 5.9, 6.1);
        Assert.Equal((320, 240), (video.Width, video.Height));
        Assert.True(video.FramesPerSecond > 0);
        AssertNear(Color.Red, red.GetPixel(160, 120));
        AssertNear(Color.Blue, blue.GetPixel(160, 120));
        Assert.Equal(2, pictures.Count);
        using Bitmap small = ImageOf(pictures[1]);
        Assert.Equal(60, small.Height);
        AssertNear(Color.Lime, small.GetPixel(small.Width / 2, 30));
    }

    [Fact]
    public async Task Frames_PastTheEnd_AreTheLastOne_NotAnError()
    {
        // Arrange: Windows refuses a picture outside the composition with an ArgumentException
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        VideoInfoModel video = await source.OpenAsync(Input);

        // Act
        IReadOnlyList<byte[]> pictures = await source.FramesAtAsync(null, [video.Duration + TimeSpan.FromSeconds(30)], 60);
        using Bitmap last = ImageOf(await source.FrameAtAsync(null, video.Duration + TimeSpan.FromSeconds(30), 320, 240));

        // Assert: the last color, blue
        using Bitmap small = ImageOf(pictures.Single());
        AssertNear(Color.Blue, small.GetPixel(small.Width / 2, 30));
        AssertNear(Color.Blue, last.GetPixel(160, 120));
    }

    [Fact]
    public async Task Open_AFileThatIsntAVideo_SaysSo()
    {
        // Arrange
        string text = Path.Combine(_folder, "notes.mp4");
        await File.WriteAllTextAsync(text, "not a video", TestContext.Current.CancellationToken);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);

        // Act & Assert
        await Assert.ThrowsAsync<VideoException>(() => source.OpenAsync(text));
    }

    [Fact]
    public async Task Export_WritesThePartsOneAfterTheOther_WithoutWhatWasCut()
    {
        // Arrange: the red and the blue kept, the green cut
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        string output = Path.Combine(_folder, "cut.mp4");
        var reported = new List<double>();

        // Act
        await source.ExportAsync(
            new VideoEditModel([new(TimeSpan.Zero, TimeSpan.FromSeconds(2)), new(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(6))]),
            output,
            new Progress(reported),
            TestContext.Current.CancellationToken);

        // Assert
        using var cut = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        VideoInfoModel video = await cut.OpenAsync(output);
        Assert.InRange(video.Duration.TotalSeconds, 3.8, 4.2);
        using Bitmap first = ImageOf(await cut.FrameAtAsync(null, TimeSpan.FromSeconds(1), 320, 240));
        using Bitmap second = ImageOf(await cut.FrameAtAsync(null, TimeSpan.FromSeconds(3), 320, 240));
        AssertNear(Color.Red, first.GetPixel(160, 120));
        AssertNear(Color.Blue, second.GetPixel(160, 120));
        Assert.Empty(Directory.GetFiles(_folder, "*.tmp"));
    }

    [Fact]
    public async Task Export_AsAGif_HasThePartsFrames()
    {
        // Arrange: the green kept, 5 frames a second
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default with { GifFramesPerSecond = 5 });
        await source.OpenAsync(Input);
        string gif = Path.Combine(_folder, "green.gif");

        // Act
        await source.ExportAsync(
            new VideoEditModel([new(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4))]),
            gif,
            new Progress([]),
            TestContext.Current.CancellationToken);

        // Assert
        using var image = (Bitmap)Image.FromFile(gif);
        Assert.InRange(image.GetFrameCount(System.Drawing.Imaging.FrameDimension.Time), 10, 11);
        AssertNear(Color.Lime, image.GetPixel(160, 120));
    }

    [Fact]
    public async Task Export_AsAGif_HasEachFramesOwnPicture_AcrossAChangeOfColor()
    {
        // Arrange: the whole video at 10 frames a second, so the green starts at frame 20, inside a batch of reads
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default with { GifFramesPerSecond = 10 });
        await source.OpenAsync(Input);
        string gif = Path.Combine(_folder, "colors.gif");

        // Act
        await source.ExportAsync(
            new VideoEditModel([new(S(0), S(6))]),
            gif,
            new Progress([]),
            TestContext.Current.CancellationToken);

        // Assert
        IReadOnlyList<Color> colors = GifColors(gif);
        Assert.Equal(60, colors.Count);
        AssertNear(Color.Red, colors[19]);
        AssertNear(Color.Lime, colors[21]);
        AssertNear(Color.Lime, colors[39]);
        AssertNear(Color.Blue, colors[41]);
    }

    [Fact]
    public async Task Export_AsAGif_HasTheDrawings_OnlyWhileTheyShow()
    {
        // Arrange: a thick white box from 0.5 s to 1.5 s of the red
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default with { GifFramesPerSecond = 4 });
        await source.OpenAsync(Input);
        var box = new CincoVertice.MyTools.Ui.Snipping.Models.RectangleAnnotationModel(new Rectangle(40, 40, 200, 120), Color.White, 16, 0);
        var edit = new VideoEditModel([new(TimeSpan.Zero, TimeSpan.FromSeconds(2))])
        {
            Drawings = [new VideoDrawingModel([box], S(0.5), S(1.5))],
        };
        var inside = new Point(48, 100);
        string gif = Path.Combine(_folder, "drawn.gif");

        // Act
        await source.ExportAsync(edit, gif, new Progress([]), TestContext.Current.CancellationToken);

        // Assert: white on the box's edge in some frames, red in the first
        using var animation = (Bitmap)Image.FromFile(gif);
        System.Drawing.Imaging.FrameDimension time = System.Drawing.Imaging.FrameDimension.Time;
        var colors = new List<Color>();

        for (int frame = 0; frame < animation.GetFrameCount(time); frame++)
        {
            animation.SelectActiveFrame(time, frame);
            colors.Add(animation.GetPixel(inside.X, inside.Y));
        }

        Assert.Contains(colors, color => color.G > 200 && color.B > 200);
        AssertNear(Color.Red, colors[0]);
    }

    [Fact]
    public async Task Export_APartAtAnotherSpeed_PlaysInItsNewTime_BesideTheOthers()
    {
        // Arrange: the red as it is (2 s), the green 4 times as fast (0.5 s), the blue at half speed (4 s)
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        string output = Path.Combine(_folder, "speeds.mp4");
        var reported = new List<double>();
        var edit = new VideoEditModel(
            [new(S(0), S(2)), new(S(2), S(4), 4), new(S(4), S(6), 0.5)]);

        // Act
        await source.ExportAsync(edit, output, new Progress(reported), TestContext.Current.CancellationToken);

        // Assert
        using var saved = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        VideoInfoModel video = await saved.OpenAsync(output);
        Assert.InRange(video.Duration.TotalSeconds, 6.3, 6.7);
        AssertNear(Color.Red, await PixelAtAsync(saved, S(1)));
        AssertNear(Color.Lime, await PixelAtAsync(saved, S(2.25)));
        AssertNear(Color.Blue, await PixelAtAsync(saved, S(3)));
        AssertNear(Color.Blue, await PixelAtAsync(saved, S(6.2)));
        Assert.Contains(reported, percent => percent is > 0 and <= 50);
        Assert.All(reported, percent => Assert.InRange(percent, 0, 100));
    }

    [Fact]
    public async Task Export_APartAtAnotherSpeed_HasEachFramesOwnPicture()
    {
        // Arrange: 1.5 times as fast, so the green starts at 1.33 s, not where a second of frames starts
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        string output = Path.Combine(_folder, "faster.mp4");

        // Act
        await source.ExportAsync(
            new VideoEditModel([new(S(0), S(6), 1.5)]),
            output,
            new Progress([]),
            TestContext.Current.CancellationToken);

        // Assert
        using var saved = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        VideoInfoModel video = await saved.OpenAsync(output);
        Assert.InRange(video.Duration.TotalSeconds, 3.8, 4.2);
        AssertNear(Color.Red, await PixelAtAsync(saved, S(1.2)));
        AssertNear(Color.Lime, await PixelAtAsync(saved, S(1.5)));
        AssertNear(Color.Lime, await PixelAtAsync(saved, S(2.5)));
        AssertNear(Color.Blue, await PixelAtAsync(saved, S(2.8)));
    }

    [Fact]
    public async Task Export_TheWholeVideoTwiceAsFast_AsAGif_TakesHalfTheTime()
    {
        // Arrange: 6 s at 2x, 5 frames a second
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default with { GifFramesPerSecond = 5 });
        await source.OpenAsync(Input);
        string gif = Path.Combine(_folder, "fast.gif");

        // Act
        await source.ExportAsync(
            new VideoEditModel([new(S(0), S(6), 2)]),
            gif,
            new Progress([]),
            TestContext.Current.CancellationToken);

        // Assert: 3 s of frames, a second of each color
        IReadOnlyList<Color> colors = GifColors(gif);
        Assert.InRange(colors.Count, 15, 16);
        AssertNear(Color.Red, colors[2]);
        AssertNear(Color.Lime, colors[7]);
        AssertNear(Color.Blue, colors[12]);
    }

    [Fact]
    public async Task Export_AVideoWithSound_KeepsItsSound_WithAPartAtAnotherSpeedBetween()
    {
        // Arrange: the colors with a tone under them; the green made twice as fast, which has no sound
        string silent = Path.Combine(_folder, "silent.mp4");
        await WriteColorsAsync(silent);
        await WriteWithToneAsync(silent, Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        string output = Path.Combine(_folder, "sound.mp4");

        // Act
        await source.ExportAsync(
            new VideoEditModel([new(S(0), S(2)), new(S(2), S(4), 2), new(S(4), S(6))]),
            output,
            new Progress([]),
            TestContext.Current.CancellationToken);

        // Assert
        StorageFile file = await StorageFile.GetFileFromPathAsync(output);
        MediaClip clip = await MediaClip.CreateFromFileAsync(file);
        Assert.InRange(clip.OriginalDuration.TotalSeconds, 4.8, 5.2);
        Assert.NotEmpty(clip.EmbeddedAudioTracks);
        using var saved = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await saved.OpenAsync(output);
        AssertNear(Color.Lime, await PixelAtAsync(saved, S(2.5)));
        AssertNear(Color.Blue, await PixelAtAsync(saved, S(4)));
    }

    [Fact]
    public async Task Play_GivesFramesAsItPlays_AtItsPosition_WithAFasterPart_ToTheEnd()
    {
        // Arrange: the red 4 times as fast (0.5 s), then the green and the blue as they are: 4.5 s
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        var edit = new VideoEditModel([new(S(0), S(2), 4), new(S(2), S(6))]);
        var seen = new List<(double Position, Color Color)>();

        // Act
        using IVideoPlayback playback = source.Play(edit, S(0), 160, 120);
        var clock = System.Diagnostics.Stopwatch.StartNew();

        while (!playback.IsEnded && clock.Elapsed < TimeSpan.FromSeconds(15))
        {
            await Task.Delay(15, TestContext.Current.CancellationToken);
            TimeSpan position = playback.Position;

            if (playback.TakeFrame() is VideoFrameModel frame)
            {
                int middle = (frame.Height / 2 * frame.Width + frame.Width / 2) * 4;
                seen.Add((position.TotalSeconds, Color.FromArgb(frame.Pixels[middle + 2], frame.Pixels[middle + 1], frame.Pixels[middle])));
            }
        }

        // Assert: to the end in about its time, with frames all the way, each of the color its place has
        Assert.Null(playback.Problem);
        Assert.True(playback.IsEnded);
        Assert.Equal(S(4.5), playback.Position);
        Assert.InRange(clock.Elapsed.TotalSeconds, 3.5, 8);
        Assert.True(seen.Count > 50, $"Only {seen.Count} frames");
        Assert.All(seen.Where(frame => frame.Position is > 0.8 and < 2.3), frame => AssertNear(Color.Lime, frame.Color));
        Assert.All(seen.Where(frame => frame.Position is > 2.8 and < 4.3), frame => AssertNear(Color.Blue, frame.Color));
    }

    [Fact]
    public async Task Play_FromATime_AndSeeking_GoOnFromThere()
    {
        // Arrange
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);

        // Act: from the blue, then back to the red
        using IVideoPlayback playback = source.Play(new VideoEditModel([new(S(0), S(6))]), S(4.5), 160, 120);
        Color blue = await NextFrameColorAsync(playback);
        playback.Seek(S(0.2));
        await Task.Delay(300, TestContext.Current.CancellationToken);
        playback.TakeFrame();
        Color red = await NextFrameColorAsync(playback);

        // Assert
        AssertNear(Color.Blue, blue);
        AssertNear(Color.Red, red);
        Assert.InRange(playback.Position.TotalSeconds, 0.2, 2);
    }

    [Fact]
    public async Task Export_WithADrawing_WritesItOnlyWhileItShows_AndABlurTakesTheColorAroundIt()
    {
        // Arrange: a thick white box from 0.5 s to 1.5 s of the red, and a blur over the middle of the green
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        var box = new CincoVertice.MyTools.Ui.Snipping.Models.RectangleAnnotationModel(new Rectangle(40, 40, 200, 120), Color.White, 16, 0);
        var blur = new CincoVertice.MyTools.Ui.Snipping.Models.BlurAnnotationModel(new Rectangle(120, 80, 80, 80));
        var edit = new VideoEditModel([new(S(0), S(6))])
        {
            Drawings = [new VideoDrawingModel([box], S(0.5), S(1.5)), new VideoDrawingModel([blur], S(2.5), S(3.5))],
        };
        string output = Path.Combine(_folder, "drawn.mp4");

        // Act
        await source.ExportAsync(edit, output, new Progress([]), TestContext.Current.CancellationToken);

        // Assert: white on the box's edge while it shows; the blur as green as around it
        using var saved = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await saved.OpenAsync(output);
        using Bitmap before = ImageOf(await saved.FrameAtAsync(null, S(0.2), 320, 240));
        using Bitmap during = ImageOf(await saved.FrameAtAsync(null, S(1), 320, 240));
        using Bitmap after = ImageOf(await saved.FrameAtAsync(null, S(1.8), 320, 240));
        using Bitmap blurred = ImageOf(await saved.FrameAtAsync(null, S(3), 320, 240));
        AssertNear(Color.Red, before.GetPixel(48, 100));
        AssertNear(Color.White, during.GetPixel(48, 100));
        AssertNear(Color.Red, during.GetPixel(160, 120));
        AssertNear(Color.Red, after.GetPixel(48, 100));
        AssertNear(Color.Lime, blurred.GetPixel(160, 120));
    }

    [Fact]
    public async Task SoundLength_IsHowLongTheFilePlays_AndAFileThatIsntASound_SaysSo()
    {
        // Arrange
        string wav = Path.Combine(_folder, "tone.wav");
        WriteTone(wav, 3);
        string text = Path.Combine(_folder, "notes.mp3");
        await File.WriteAllTextAsync(text, "not a sound", TestContext.Current.CancellationToken);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);

        // Act & Assert
        Assert.InRange((await source.SoundLengthAsync(wav)).TotalSeconds, 2.9, 3.1);
        await Assert.ThrowsAsync<VideoException>(() => source.SoundLengthAsync(text));
    }

    [Fact]
    public async Task Waveform_IsHowLoudTheSoundIs_EveryHundredthOfASecond_AndNoneForAVideoWithoutSound()
    {
        // Arrange: 3 s of a tone at a quarter of full scale (8000 of 32768), and a video with no sound
        string wav = Path.Combine(_folder, "tone.wav");
        WriteTone(wav, 3);
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);

        // Act
        VideoWaveformModel? tone = await source.WaveformAsync(wav, TestContext.Current.CancellationToken);
        VideoWaveformModel? silent = await source.WaveformAsync(Input, TestContext.Current.CancellationToken);
        string withTone = Path.Combine(_folder, "with tone.mp4");
        await WriteWithToneAsync(Input, withTone);
        VideoWaveformModel? video = await source.WaveformAsync(withTone, TestContext.Current.CancellationToken);

        // Assert: a quarter is 62 of 255
        Assert.NotNull(tone);
        Assert.Equal(VideoWaveformModel.DefaultPeaksPerSecond, tone.PeaksPerSecond);
        Assert.InRange(tone.Peaks.Length, 299, 301);
        Assert.All(tone.Peaks, peak => Assert.InRange(peak, 58, 64));
        Assert.InRange(tone.PeakBetween(S(1), S(2)), 0.23, 0.25);
        Assert.Null(silent);

        // The video's own sound, compressed: about as loud, all along its 6 s
        Assert.NotNull(video);
        Assert.InRange(video.Peaks.Length, 590, 610);
        Assert.InRange(video.PeakBetween(S(2), S(4)), 0.18, 0.32);
    }

    [Fact]
    public async Task Export_WithASound_GivesASilentVideoASoundTrack_AndKeepsItsLength()
    {
        // Arrange: 2 s of a 3 s tone, from 1 s into it, at 3 s of the video
        await WriteColorsAsync(Input);
        string wav = Path.Combine(_folder, "tone.wav");
        WriteTone(wav, 3);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        string output = Path.Combine(_folder, "music.mp4");
        var edit = new VideoEditModel([new(S(0), S(6))])
        {
            Sounds = [new VideoSoundModel(wav, S(3), S(5), S(1), S(3), 0.5)],
        };

        // Act
        await source.ExportAsync(edit, output, new Progress([]), TestContext.Current.CancellationToken);

        // Assert
        MediaClip saved = await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(output));
        Assert.NotEmpty(saved.EmbeddedAudioTracks);
        Assert.InRange(saved.OriginalDuration.TotalSeconds, 5.8, 6.2);
    }

    [Fact]
    public async Task Export_WithTheVideosSoundOff_AndNoSounds_HasNoSoundTrack()
    {
        // Arrange
        string silent = Path.Combine(_folder, "silent.mp4");
        await WriteColorsAsync(silent);
        await WriteWithToneAsync(silent, Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        string output = Path.Combine(_folder, "quiet.mp4");

        // Act
        await source.ExportAsync(
            new VideoEditModel([new(S(0), S(6))]) { VideoVolume = 0 },
            output,
            new Progress([]),
            TestContext.Current.CancellationToken);

        // Assert
        MediaClip saved = await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(output));
        Assert.Empty(saved.EmbeddedAudioTracks);
        Assert.InRange(saved.OriginalDuration.TotalSeconds, 5.8, 6.2);
    }

    [Fact]
    public void FileTimes_OfAPartAtAnotherSpeed_StepThroughTheFileAtItsSpeed_InsideThePart()
    {
        // 1 s of the file twice as fast at 10 frames a second: 5 frames, 0.2 s of the file apart
        Assert.Equal(
            [S(3), S(3.2), S(3.4), S(3.6), S(3.8)],
            VideoSpeedRenderer.FileTimes(new VideoSegmentModel(S(3), S(4), 2), 10));

        // Half speed: each time twice, and never the part's end, which is past its last frame
        IReadOnlyList<TimeSpan> slow = VideoSpeedRenderer.FileTimes(new VideoSegmentModel(S(0), S(0.2), 0.5), 10);
        Assert.Equal(4, slow.Count);
        Assert.All(slow, time => Assert.True(time < S(0.2)));

        // A part shorter than a frame still has one
        Assert.Single(VideoSpeedRenderer.FileTimes(new VideoSegmentModel(S(0), S(0.1), 16), 30));
    }

    [Fact]
    public async Task Export_Cancelled_LeavesNoFile()
    {
        // Arrange
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        string output = Path.Combine(_folder, "never.mp4");
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => source.ExportAsync(
            new VideoEditModel([new(TimeSpan.Zero, TimeSpan.FromSeconds(6))]),
            output,
            new Progress([]),
            cancel.Token));
        Assert.False(File.Exists(output));
        Assert.Empty(Directory.GetFiles(_folder, "*.tmp"));
    }

    [Fact]
    public async Task Export_WithASecondTrack_ShowsItsPartsOverTheFirst_BlackForBlanks_FromAnotherFileOfAnotherSize()
    {
        // Arrange: red, a blank, blue on the first track (6 s); a yellow file of another size on the second, at 2.5 s
        // for 1 s, and at twice its speed past the first track's end, from 6.5 s to 7.5 s
        await WriteColorsAsync(Input);
        string yellow = Path.Combine(_folder, "yellow.mp4");
        await WriteColorAsync(yellow, Windows.UI.Color.FromArgb(255, 255, 255, 0), S(2), 640, 360);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        await source.AddAsync(yellow);
        string output = Path.Combine(_folder, "tracks.mp4");
        var edit = new VideoEditModel([new(S(0), S(2)), VideoSegmentModel.Blank(S(2)), new(S(4), S(6))])
        {
            Overlays =
            [
                new VideoOverlayModel(new VideoSegmentModel(S(0), S(1)) { File = yellow }, S(2.5)),
                new VideoOverlayModel(new VideoSegmentModel(S(0), S(2), 2) { File = yellow }, S(6.5)),
            ],
        };

        // Act
        await source.ExportAsync(edit, output, new Progress([]), TestContext.Current.CancellationToken);

        // Assert
        using var saved = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        VideoInfoModel video = await saved.OpenAsync(output);
        Assert.InRange(video.Duration.TotalSeconds, 7.3, 7.7);
        Assert.Equal((320, 240), (video.Width, video.Height));
        AssertNear(Color.Red, await PixelAtAsync(saved, S(1)));
        AssertNear(Color.Black, await PixelAtAsync(saved, S(2.2)));
        AssertNear(Color.Yellow, await PixelAtAsync(saved, S(3)));
        AssertNear(Color.Black, await PixelAtAsync(saved, S(3.8)));
        AssertNear(Color.Blue, await PixelAtAsync(saved, S(5)));
        AssertNear(Color.Black, await PixelAtAsync(saved, S(6.2)));
        AssertNear(Color.Yellow, await PixelAtAsync(saved, S(7)));
    }

    [Fact]
    public async Task Play_WithASecondTrack_ShowsItsPart_OverAndPastTheFirst()
    {
        // Arrange: the red on the first track, 2 s of yellow on the second from 1 s: red, then yellow to 3 s
        await WriteColorsAsync(Input);
        string yellow = Path.Combine(_folder, "yellow.mp4");
        await WriteColorAsync(yellow, Windows.UI.Color.FromArgb(255, 255, 255, 0), S(2), 320, 240);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        await source.AddAsync(yellow);
        var edit = new VideoEditModel([new(S(0), S(2))])
        {
            Overlays = [new VideoOverlayModel(new VideoSegmentModel(S(0), S(2)) { File = yellow }, S(1))],
        };
        var seen = new List<(double Position, Color Color)>();

        // Act
        using IVideoPlayback playback = source.Play(edit, S(0), 160, 120);
        var clock = System.Diagnostics.Stopwatch.StartNew();

        while (!playback.IsEnded && clock.Elapsed < TimeSpan.FromSeconds(15))
        {
            await Task.Delay(15, TestContext.Current.CancellationToken);
            TimeSpan position = playback.Position;

            if (playback.TakeFrame() is VideoFrameModel frame)
            {
                int middle = (frame.Height / 2 * frame.Width + frame.Width / 2) * 4;
                seen.Add((position.TotalSeconds, Color.FromArgb(frame.Pixels[middle + 2], frame.Pixels[middle + 1], frame.Pixels[middle])));
            }
        }

        // Assert
        Assert.Null(playback.Problem);
        Assert.True(playback.IsEnded);
        Assert.Equal(S(3), playback.Position);
        Assert.All(seen.Where(frame => frame.Position is > 0.2 and < 0.8), frame => AssertNear(Color.Red, frame.Color));
        Assert.All(seen.Where(frame => frame.Position is > 1.3 and < 2.8), frame => AssertNear(Color.Yellow, frame.Color));
        Assert.Contains(seen, frame => frame.Position > 2.2);
    }

    [Fact]
    public async Task GreysAt_FindTheWaits_WhereTheColorStays_AndNoneWhereItChanges()
    {
        // Arrange: red, green and blue, 2 s each: each is still
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        IReadOnlyList<(int Segment, TimeSpan Time)> samples = VideoWaits.SampleTimes([new(S(0), S(6))]);
        var reported = new List<double>();

        // Act
        IReadOnlyList<byte[]> greys = await source.GreysAtAsync(
            [.. samples.Select(sample => sample.Time)],
            VideoWaits.SampleWidth,
            VideoWaits.SampleHeight,
            new Progress(reported),
            TestContext.Current.CancellationToken);
        IReadOnlyList<VideoWaitModel> waits = VideoWaits.Find(samples, greys);

        // Assert: a byte a pixel; a wait in each color, from its first sample to its last
        Assert.All(greys, grey => Assert.Equal(VideoWaits.SampleWidth * VideoWaits.SampleHeight, grey.Length));
        Assert.Equal(
            [new VideoWaitModel(0, S(0), S(1.5)), new VideoWaitModel(0, S(2), S(3.5)), new VideoWaitModel(0, S(4), S(5.999))],
            waits);
        Assert.Equal(100, reported[^1]);

        // A color changing every half second: no wait
        string flicker = Path.Combine(_folder, "flicker.mp4");
        var composition = new MediaComposition();

        for (int index = 0; index < 8; index++)
        {
            composition.Clips.Add(MediaClip.CreateFromColor(
                index % 2 == 0 ? Windows.UI.Color.FromArgb(255, 255, 0, 0) : Windows.UI.Color.FromArgb(255, 0, 0, 255),
                S(0.5)));
        }

        File.Create(flicker).Dispose();
        MediaEncodingProfile profile = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.Qvga);
        profile.Audio = null;
        await composition.RenderToFileAsync(await StorageFile.GetFileFromPathAsync(flicker), MediaTrimmingPreference.Precise, profile);
        await source.OpenAsync(flicker);
        IReadOnlyList<(int Segment, TimeSpan Time)> flickerSamples =
            [.. VideoWaits.SampleTimes([new(S(0), S(4))]).Select(sample => (sample.Segment, sample.Time + S(0.25)))];
        IReadOnlyList<byte[]> flickerGreys = await source.GreysAtAsync(
            [.. flickerSamples.Select(sample => sample.Time)], 32, 18, new Progress([]), TestContext.Current.CancellationToken);
        Assert.Empty(VideoWaits.Find(flickerSamples, flickerGreys));
    }

    [Fact]
    public async Task Export_WithAPartShownSmall_ShowsItInItsCorner_OverTheFirstTrack_AndPlayingShowsItToo()
    {
        // Arrange: a 16:9 yellow file a third as wide at the bottom right of the 320 by 240 colors, from 1 s for 2 s:
        // its box from (206.1, 172.8), 106.7 by 60, 7.2 pixels from the edges
        await WriteColorsAsync(Input);
        string yellow = Path.Combine(_folder, "yellow.mp4");
        await WriteColorAsync(yellow, Windows.UI.Color.FromArgb(255, 255, 255, 0), S(2), 640, 360);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        await source.AddAsync(yellow);
        string output = Path.Combine(_folder, "small.mp4");
        var edit = new VideoEditModel([new(S(0), S(6))])
        {
            Overlays =
            [
                new VideoOverlayModel(new VideoSegmentModel(S(0), S(2)) { File = yellow }, S(1)) { Inset = VideoInsetModel.Default },
            ],
        };

        // Act
        await source.ExportAsync(edit, output, new Progress([]), TestContext.Current.CancellationToken);

        // Assert: yellow in the box, the first track around it; then the first track alone
        using var saved = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        VideoInfoModel video = await saved.OpenAsync(output);
        Assert.InRange(video.Duration.TotalSeconds, 5.8, 6.2);
        using (Bitmap during = ImageOf(await saved.FrameAtAsync(null, S(1.5), 320, 240)))
        {
            AssertNear(Color.Yellow, during.GetPixel(259, 203));
            AssertNear(Color.Red, during.GetPixel(160, 120));
            AssertNear(Color.Red, during.GetPixel(259, 150));
        }

        using (Bitmap later = ImageOf(await saved.FrameAtAsync(null, S(2.5), 320, 240)))
        {
            AssertNear(Color.Yellow, later.GetPixel(259, 203));
            AssertNear(Color.Lime, later.GetPixel(160, 120));
        }

        AssertNear(Color.Blue, await PixelAtAsync(saved, S(5)));

        // Playing from inside it: the same, at half the size (but the first frame, from before the jump, measured);
        // the box shows the first track again once the part is over
        using IVideoPlayback playback = source.Play(edit, S(1.4), 160, 120);
        var seen = new List<(double Position, Color Box, Color Middle)>();
        var clock = System.Diagnostics.Stopwatch.StartNew();

        while (!playback.IsEnded && clock.Elapsed < TimeSpan.FromSeconds(10))
        {
            await Task.Delay(15, TestContext.Current.CancellationToken);
            double position = playback.Position.TotalSeconds;

            if (playback.TakeFrame() is VideoFrameModel frame)
            {
                seen.Add((position, PixelOf(frame, 129, 101), PixelOf(frame, 80, 60)));
            }
        }

        Assert.Null(playback.Problem);
        Assert.Contains(seen, frame => frame.Position is > 1.6 and < 1.9);
        Assert.All(seen.Where(frame => frame.Position is > 1.6 and < 1.9), frame =>
        {
            AssertNear(Color.Yellow, frame.Box);
            AssertNear(Color.Red, frame.Middle);
        });
        Assert.All(seen.Where(frame => frame.Position is > 4.3 and < 5.8), frame => AssertNear(Color.Blue, frame.Box));
    }

    [Fact]
    public async Task Export_APartWithItsOwnSoundOnly_SilencesTheFirstTrackUnderIt_AndWithBothSounds_KeepsIt()
    {
        // Arrange: the colors with a tone all along, and a silent yellow file small over it from 2 s to 4 s
        string silent = Path.Combine(_folder, "silent.mp4");
        await WriteColorsAsync(silent);
        await WriteWithToneAsync(silent, Input);
        string yellow = Path.Combine(_folder, "yellow.mp4");
        await WriteColorAsync(yellow, Windows.UI.Color.FromArgb(255, 255, 255, 0), S(2), 320, 240);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        await source.AddAsync(yellow);
        var small = new VideoOverlayModel(new VideoSegmentModel(S(0), S(2)) { File = yellow }, S(2)) { Inset = VideoInsetModel.Default };
        string own = Path.Combine(_folder, "own.mp4");
        string both = Path.Combine(_folder, "both.mp4");

        // Act
        await source.ExportAsync(
            new VideoEditModel([new(S(0), S(6))]) { Overlays = [small] }, own, new Progress([]), TestContext.Current.CancellationToken);
        await source.ExportAsync(
            new VideoEditModel([new(S(0), S(6))]) { Overlays = [small with { Sound = VideoOverlaySound.Both }] },
            both,
            new Progress([]),
            TestContext.Current.CancellationToken);

        // Assert: the loudest sample of each half second; the tone peaks at 8000
        IReadOnlyList<int> ownPeaks = Peaks(own);
        IReadOnlyList<int> bothPeaks = Peaks(both);
        Assert.All(ownPeaks.Take(3), peak => Assert.InRange(peak, 4000, 32767));
        Assert.All(ownPeaks.Skip(5).Take(2), peak => Assert.InRange(peak, 0, 400));
        Assert.All(ownPeaks.Skip(9).Take(2), peak => Assert.InRange(peak, 4000, 32767));
        Assert.All(bothPeaks.Skip(5).Take(2), peak => Assert.InRange(peak, 4000, 32767));
    }

    [Fact]
    public async Task Export_WithFades_DarkensThePictureAndQuietsTheSound_AlongEachFade()
    {
        // Arrange: the colors with a tone under them; 0-3 fading in and out for a second, then 3-6 fading in
        string silent = Path.Combine(_folder, "silent.mp4");
        await WriteColorsAsync(silent);
        await WriteWithToneAsync(silent, Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        string output = Path.Combine(_folder, "faded.mp4");
        VideoEditModel edit = new(
        [
            new(S(0), S(3)) { FadeIn = S(1), FadeOut = S(1) },
            new(S(3), S(6)) { FadeIn = S(1) },
        ]);

        // Act
        await source.ExportAsync(edit, output, new Progress([]), TestContext.Current.CancellationToken);

        // Assert: the picture as dark as the fade, at its middle and outside it (red, green and blue, 2 s each)
        using var saved = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await saved.OpenAsync(output);
        AssertNear(Color.FromArgb(128, 0, 0), await PixelAtAsync(saved, S(0.5)));
        AssertNear(Color.Red, await PixelAtAsync(saved, S(1.5)));
        AssertNear(Color.FromArgb(0, 128, 0), await PixelAtAsync(saved, S(2.5)));
        AssertNear(Color.FromArgb(0, 128, 0), await PixelAtAsync(saved, S(3.5)));
        AssertNear(Color.Blue, await PixelAtAsync(saved, S(5)));

        // The loudest sample of each half second: the tone peaks at 8000, half as loud halfway through a fade
        IReadOnlyList<int> peaks = Peaks(output);
        Assert.InRange(peaks[0], 0, 5500);
        Assert.All(peaks.Skip(2).Take(2), peak => Assert.InRange(peak, 7000, 32767));
        Assert.All(peaks.Skip(5).Take(2), peak => Assert.InRange(peak, 2500, 5500));
        Assert.All(peaks.Skip(8).Take(3), peak => Assert.InRange(peak, 7000, 32767));
    }

    [Fact]
    public async Task Export_SmallerAndSlower_HasThatSizeAndRate_WithTheDrawingsAndTheCornerPartScaledToIt()
    {
        // Arrange: a white box from 0.5 s to 1.5 s, and a yellow part at the bottom right from 1 s, over the 320 by 240
        // colors, saved at half the size and 10 frames a second
        await WriteColorsAsync(Input);
        string yellow = Path.Combine(_folder, "yellow.mp4");
        await WriteColorAsync(yellow, Windows.UI.Color.FromArgb(255, 255, 255, 0), S(2), 640, 360);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        await source.AddAsync(yellow);
        var box = new CincoVertice.MyTools.Ui.Snipping.Models.RectangleAnnotationModel(new Rectangle(40, 40, 200, 120), Color.White, 16, 0);
        var edit = new VideoEditModel([new(S(0), S(6))])
        {
            Overlays =
            [
                new VideoOverlayModel(new VideoSegmentModel(S(0), S(2)) { File = yellow }, S(1)) { Inset = VideoInsetModel.Default },
            ],
            Drawings = [new VideoDrawingModel([box], S(0.5), S(1.5))],
        };
        string output = Path.Combine(_folder, "smaller.mp4");

        // Act
        await source.ExportAsync(
            edit,
            output,
            new Progress([]),
            TestContext.Current.CancellationToken,
            new VideoSaveOptionsModel(160, 120, 10, 300_000, 96_000));

        // Assert: where they were at the full size, halved
        using var saved = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        VideoInfoModel video = await saved.OpenAsync(output);
        Assert.Equal((160, 120), (video.Width, video.Height));
        Assert.InRange(video.FramesPerSecond, 9.5, 10.5);
        Assert.InRange(video.Duration.TotalSeconds, 5.8, 6.2);
        using Bitmap both = ImageOf(await saved.FrameAtAsync(null, S(1.2), 160, 120));
        AssertNear(Color.White, both.GetPixel(24, 50));
        AssertNear(Color.Red, both.GetPixel(80, 60));
        AssertNear(Color.Yellow, both.GetPixel(129, 101));
    }

    [Fact]
    public async Task SampleBytesPerSecond_MeasuresAnMp4OrAGif_OfWhatPlays()
    {
        // Arrange
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        var edit = new VideoEditModel([new(S(0), S(1)), new(S(2), S(6))]);

        // Act
        double mp4 = await source.SampleBytesPerSecondAsync(
            edit, new VideoSaveOptionsModel(320, 240, 0, 1_000_000, 96_000), false, TestContext.Current.CancellationToken);
        double gif = await source.SampleBytesPerSecondAsync(
            edit, new VideoSaveOptionsModel(160, 120, 5, 0, 0), true, TestContext.Current.CancellationToken);

        // Assert: something, and never more than the MP4's bits allow (plain colors take far less)
        Assert.InRange(mp4, 100, 1_000_000 / 8.0);
        Assert.InRange(gif, 10, 100_000);
    }

    [Fact]
    public async Task FrameAt_OfAVideoAddedOfAnotherShape_KeepsItsProportions()
    {
        // Arrange
        await WriteColorsAsync(Input);
        string yellow = Path.Combine(_folder, "yellow.mp4");
        await WriteColorAsync(yellow, Windows.UI.Color.FromArgb(255, 255, 255, 0), S(2), 640, 360);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await source.OpenAsync(Input);
        await source.AddAsync(yellow);

        // Act
        using Bitmap frame = ImageOf(await source.FrameAtAsync(yellow, S(1), 320, 240));

        // Assert: as wide as asked, as high as its 16:9 makes it
        Assert.Equal(new Size(320, 180), frame.Size);
    }

    // The loudest sample of each half second of a video's sound, read as 16-bit samples by Media Foundation
    private static IReadOnlyList<int> Peaks(string path)
    {
        var peaks = new SortedDictionary<long, int>();
        Vortice.MediaFoundation.MediaFactory.MFStartup(false).CheckError();

        try
        {
            using Vortice.MediaFoundation.IMFSourceReader reader =
                Vortice.MediaFoundation.MediaFactory.MFCreateSourceReaderFromURL(path, null);

            using (Vortice.MediaFoundation.IMFMediaType type = Vortice.MediaFoundation.MediaFactory.MFCreateMediaType())
            {
                type.Set(Vortice.MediaFoundation.MediaTypeAttributeKeys.MajorType, Vortice.MediaFoundation.MediaTypeGuids.Audio).CheckError();
                type.Set(Vortice.MediaFoundation.MediaTypeAttributeKeys.Subtype, Vortice.MediaFoundation.AudioFormatGuids.Pcm).CheckError();
                type.Set(Vortice.MediaFoundation.MediaTypeAttributeKeys.AudioBitsPerSample, 16u).CheckError();
                reader.SetCurrentMediaType(Vortice.MediaFoundation.SourceReaderIndex.FirstAudioStream, type);
            }

            while (true)
            {
                using Vortice.MediaFoundation.IMFSample? sample = reader.ReadSample(
                    Vortice.MediaFoundation.SourceReaderIndex.FirstAudioStream,
                    Vortice.MediaFoundation.SourceReaderControlFlag.None,
                    out _,
                    out Vortice.MediaFoundation.SourceReaderFlag flags,
                    out long time);

                if (sample is null)
                {
                    if ((flags & Vortice.MediaFoundation.SourceReaderFlag.EndOfStream) != 0)
                    {
                        break;
                    }

                    continue;
                }

                using Vortice.MediaFoundation.IMFMediaBuffer buffer = sample.ConvertToContiguousBuffer();
                buffer.Lock(out nint pointer, out _, out int length);
                short[] samples = new short[length / 2];
                System.Runtime.InteropServices.Marshal.Copy(pointer, samples, 0, samples.Length);
                buffer.Unlock();
                long half = time / TimeSpan.FromSeconds(0.5).Ticks;
                peaks[half] = Math.Max(peaks.GetValueOrDefault(half), samples.Length == 0 ? 0 : samples.Max(value => Math.Abs((int)value)));
            }
        }
        finally
        {
            Vortice.MediaFoundation.MediaFactory.MFShutdown();
        }

        return [.. peaks.Values];
    }

    // The next frame the player gives, within 5 s
    private static async Task<VideoFrameModel> NextFrameAsync(IVideoPlayback playback)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();

        while (clock.Elapsed < TimeSpan.FromSeconds(5))
        {
            if (playback.TakeFrame() is VideoFrameModel frame)
            {
                return frame;
            }

            await Task.Delay(15, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"No frame; {playback.Problem}");
    }

    private static Color PixelOf(VideoFrameModel frame, int x, int y)
    {
        int at = (y * frame.Width + x) * 4;

        return Color.FromArgb(frame.Pixels[at + 2], frame.Pixels[at + 1], frame.Pixels[at]);
    }

    // One color, this long and this large, encoded as an MP4 by Windows
    private static async Task WriteColorAsync(string path, Windows.UI.Color color, TimeSpan length, int width, int height)
    {
        var composition = new MediaComposition();
        composition.Clips.Add(MediaClip.CreateFromColor(color, length));
        File.Create(path).Dispose();
        StorageFile file = await StorageFile.GetFileFromPathAsync(path);
        MediaEncodingProfile profile = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.Vga);
        profile.Audio = null;
        profile.Video.Width = (uint)width;
        profile.Video.Height = (uint)height;
        await composition.RenderToFileAsync(file, MediaTrimmingPreference.Precise, profile);
    }

    // Three colored clips, encoded as an MP4 by Windows
    private static async Task WriteColorsAsync(string path)
    {
        var composition = new MediaComposition();
        composition.Clips.Add(MediaClip.CreateFromColor(Windows.UI.Color.FromArgb(255, 255, 0, 0), TimeSpan.FromSeconds(2)));
        composition.Clips.Add(MediaClip.CreateFromColor(Windows.UI.Color.FromArgb(255, 0, 255, 0), TimeSpan.FromSeconds(2)));
        composition.Clips.Add(MediaClip.CreateFromColor(Windows.UI.Color.FromArgb(255, 0, 0, 255), TimeSpan.FromSeconds(2)));
        File.Create(path).Dispose();
        StorageFile file = await StorageFile.GetFileFromPathAsync(path);
        MediaEncodingProfile profile = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.Qvga);
        profile.Audio = null;
        profile.Video.Width = 320;
        profile.Video.Height = 240;
        await composition.RenderToFileAsync(file, MediaTrimmingPreference.Precise, profile);
    }

    // A WAV file of a 440 Hz tone, this many seconds long
    private static void WriteTone(string wav, int seconds)
    {
        const int rate = 44100;
        short[] samples = [.. Enumerable.Range(0, rate * seconds).Select(index => (short)(8000 * Math.Sin(2 * Math.PI * 440 * index / rate)))];

        using var writer = new BinaryWriter(File.Create(wav));
        writer.Write("RIFF"u8);
        writer.Write(36 + samples.Length * 2);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(rate);
        writer.Write(rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(samples.Length * 2);

        foreach (short sample in samples)
        {
            writer.Write(sample);
        }
    }

    // A video with sound: the one given, with a second of a 440 Hz tone over and over under it
    private async Task WriteWithToneAsync(string videoPath, string path)
    {
        string wav = Path.Combine(_folder, "tone.wav");
        WriteTone(wav, 1);

        var composition = new MediaComposition();
        composition.Clips.Add(await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(videoPath)));

        for (int second = 0; second < 6; second++)
        {
            BackgroundAudioTrack tone = await BackgroundAudioTrack.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(wav));
            tone.Delay = TimeSpan.FromSeconds(second);
            composition.BackgroundAudioTracks.Add(tone);
        }

        File.Create(path).Dispose();
        StorageFile file = await StorageFile.GetFileFromPathAsync(path);
        MediaEncodingProfile profile = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.Qvga);
        profile.Video.Width = 320;
        profile.Video.Height = 240;
        await composition.RenderToFileAsync(file, MediaTrimmingPreference.Precise, profile);
    }

    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    // The color in the middle of the next frame the player gives, within 5 s
    private static async Task<Color> NextFrameColorAsync(IVideoPlayback playback)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();

        while (clock.Elapsed < TimeSpan.FromSeconds(5))
        {
            if (playback.TakeFrame() is VideoFrameModel frame)
            {
                int middle = (frame.Height / 2 * frame.Width + frame.Width / 2) * 4;

                return Color.FromArgb(frame.Pixels[middle + 2], frame.Pixels[middle + 1], frame.Pixels[middle]);
            }

            await Task.Delay(15, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"No frame; {playback.Problem}");
    }

    // The color in the middle of each frame of a GIF
    private static IReadOnlyList<Color> GifColors(string gif)
    {
        using var image = (Bitmap)Image.FromFile(gif);
        System.Drawing.Imaging.FrameDimension time = System.Drawing.Imaging.FrameDimension.Time;
        var colors = new List<Color>();

        for (int frame = 0; frame < image.GetFrameCount(time); frame++)
        {
            image.SelectActiveFrame(time, frame);
            colors.Add(image.GetPixel(image.Width / 2, image.Height / 2));
        }

        return colors;
    }

    private static async Task<Color> PixelAtAsync(WindowsVideoSource source, TimeSpan time)
    {
        using Bitmap frame = ImageOf(await source.FrameAtAsync(null, time, 320, 240));

        return frame.GetPixel(160, 120);
    }

    private static Bitmap ImageOf(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var decoded = Image.FromStream(stream);

        return new Bitmap(decoded);
    }

    // The encoder blurs colors a little
    private static void AssertNear(Color expected, Color actual)
    {
        Assert.True(
            Math.Abs(expected.R - actual.R) < 40
            && Math.Abs(expected.G - actual.G) < 40
            && Math.Abs(expected.B - actual.B) < 40,
            $"Expected about {expected}, got {actual}");
    }

    private sealed class Progress(List<double> reported) : IProgress<double>
    {
        public void Report(double value) => reported.Add(value);
    }
}
