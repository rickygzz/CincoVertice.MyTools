using System.Drawing;
using CincoVertice.MyTools.Ui.Snipping.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.Win.VideoEditor.Services;
using Windows.Media.Editing;
using Windows.Media.MediaProperties;
using Windows.Storage;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.VideoEditor;

/// <summary>
///     With Windows' own editing, on a video it makes first: two seconds red, two green, two blue. No screen needed.
/// </summary>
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
        using Bitmap red = ImageOf(await source.FrameAtAsync(TimeSpan.FromSeconds(1), 320, 240));
        using Bitmap blue = ImageOf(await source.FrameAtAsync(TimeSpan.FromSeconds(5), 320, 240));
        IReadOnlyList<byte[]> pictures = await source.FramesAtAsync([TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3)], 60);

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
            new VideoEditModel([new(TimeSpan.Zero, TimeSpan.FromSeconds(2)), new(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(6))], []),
            output,
            new Progress(reported),
            TestContext.Current.CancellationToken);

        // Assert
        using var cut = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        VideoInfoModel video = await cut.OpenAsync(output);
        Assert.InRange(video.Duration.TotalSeconds, 3.8, 4.2);
        using Bitmap first = ImageOf(await cut.FrameAtAsync(TimeSpan.FromSeconds(1), 320, 240));
        using Bitmap second = ImageOf(await cut.FrameAtAsync(TimeSpan.FromSeconds(3), 320, 240));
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
            new VideoEditModel([new(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4))], []),
            gif,
            new Progress([]),
            TestContext.Current.CancellationToken);

        // Assert
        using var image = (Bitmap)Image.FromFile(gif);
        Assert.InRange(image.GetFrameCount(System.Drawing.Imaging.FrameDimension.Time), 10, 11);
        AssertNear(Color.Lime, image.GetPixel(160, 120));
    }

    [Fact]
    public async Task Export_WithATextOverTheVideo_WritesItOnlyWhileItShows_InTheMp4AndTheGif()
    {
        // Arrange: a big white text without a box, at the top left, from 0.5 s to 1.5 s of the red
        await WriteColorsAsync(Input);
        using var source = new WindowsVideoSource(() => RecordingSettingsModel.Default with { GifFramesPerSecond = 4 });
        await source.OpenAsync(Input);
        VideoTextModel text = new("█████", TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(1.5), 0.3, 0.2, 0.3, "#FFFFFF", false);
        var edit = new VideoEditModel([new(TimeSpan.Zero, TimeSpan.FromSeconds(2))], [text]);
        RectangleF box = VideoTextRenderer.BoundsOf(text, new RectangleF(0, 0, 320, 240));
        var inside = Point.Round(new PointF(box.Left + box.Width / 2, box.Top + box.Height / 2));
        string mp4 = Path.Combine(_folder, "titled.mp4");
        string gif = Path.Combine(_folder, "titled.gif");

        // Act
        await source.ExportAsync(edit, mp4, new Progress([]), TestContext.Current.CancellationToken);
        await source.ExportAsync(edit, gif, new Progress([]), TestContext.Current.CancellationToken);

        // Assert: white where the text is while it shows, red before and after, and red beside it
        using var titled = new WindowsVideoSource(() => RecordingSettingsModel.Default);
        await titled.OpenAsync(mp4);
        using Bitmap before = ImageOf(await titled.FrameAtAsync(TimeSpan.FromSeconds(0.2), 320, 240));
        using Bitmap during = ImageOf(await titled.FrameAtAsync(TimeSpan.FromSeconds(1), 320, 240));
        using Bitmap after = ImageOf(await titled.FrameAtAsync(TimeSpan.FromSeconds(1.8), 320, 240));
        AssertNear(Color.Red, before.GetPixel(inside.X, inside.Y));
        AssertNear(Color.White, during.GetPixel(inside.X, inside.Y));
        AssertNear(Color.Red, during.GetPixel(300, 220));
        AssertNear(Color.Red, after.GetPixel(inside.X, inside.Y));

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
            new VideoEditModel([new(TimeSpan.Zero, TimeSpan.FromSeconds(6))], []),
            output,
            new Progress([]),
            cancel.Token));
        Assert.False(File.Exists(output));
        Assert.Empty(Directory.GetFiles(_folder, "*.tmp"));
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
