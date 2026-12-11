using System.ComponentModel;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.Win.Behaviors;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

/// <summary>
///     How to save, asked before where: MP4 or GIF, the picture's size and frame rate, and for an MP4 its quality or a
///     size to fit in. Each format keeps its own size and rate while the other is shown. The line under them says how
///     large the result would be: at once what the presenter's describe says, then, after a pause, what its measure says,
///     cancelled when the choices change again or the dialog closes.
/// </summary>
public partial class VideoSaveForm : Form
{
    private readonly VideoSaveDialogModel _dialog;
    private readonly Func<VideoSaveChoicesModel, string> _describe;
    private readonly Func<VideoSaveChoicesModel, CancellationToken, Task<string>> _measure;
    private VideoSaveChoicesModel _choices;

    // False while the controls are being filled, whose events would read them half done
    private bool _isReady;
    private CancellationTokenSource? _measuring;

    public VideoSaveForm(
        VideoSaveDialogModel dialog,
        Func<VideoSaveChoicesModel, string> describe,
        Func<VideoSaveChoicesModel, CancellationToken, Task<string>> measure)
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        DpiFollower.Attach(this, _ => { });
        _dialog = dialog;
        _describe = describe;
        _measure = measure;
        _choices = dialog.Choices;
        AboutLabel.Text = dialog.About;
        QualityBox.Items.AddRange([.. dialog.Qualities.Select(quality => (object)quality.Label)]);
        QualityBox.SelectedIndex = Math.Max(0, dialog.Qualities.Select(quality => quality.Value).ToList().IndexOf(_choices.Quality));
        TargetBox.Value = Math.Clamp((decimal)_choices.TargetMegabytes, TargetBox.Minimum, TargetBox.Maximum);
        GifRadio.Checked = _choices.IsGif;
        Mp4Radio.Checked = !_choices.IsGif;
        ShowFormat();
        _isReady = true;
        ShowChoices();
    }

    /// <summary>The choices as they are now, for both formats, and the one chosen.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public VideoSaveChoicesModel Choices => _choices;

    /// <summary>What the line under the choices says; for the tests.</summary>
    internal string Estimate => EstimateLabel.Text;

    /// <summary>The choices' controls; for the tests.</summary>
    internal RadioButton Mp4 => Mp4Radio;

    internal RadioButton Gif => GifRadio;

    internal ComboBox SizeChoice => SizeBox;

    internal ComboBox QualityChoice => QualityBox;

    internal NumericUpDown TargetChoice => TargetBox;

    /// <summary>Measures the choices now, rather than after the pause; for the tests.</summary>
    internal Task MeasureNowAsync()
    {
        MeasureTimer.Stop();

        return MeasureAsync();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _measuring?.Cancel();
            _measuring?.Dispose();
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private static int IndexOf(IReadOnlyList<(int Value, string Label)> items, int value) =>
        Math.Max(0, items.Select(item => item.Value).ToList().IndexOf(value));

    private IReadOnlyList<(int Value, string Label)> Sizes => _choices.IsGif ? _dialog.GifSizes : _dialog.Sizes;

    private IReadOnlyList<(int Value, string Label)> FrameRates =>
        _choices.IsGif ? _dialog.GifFrameRates : _dialog.FrameRates;

    // The sizes and rates of the format chosen, at its own choices; a GIF has no quality
    private void ShowFormat()
    {
        bool wasReady = _isReady;
        _isReady = false;
        SizeLabel.Text = _choices.IsGif ? "&Width:" : "Picture &size:";
        SizeBox.Items.Clear();
        SizeBox.Items.AddRange([.. Sizes.Select(size => (object)size.Label)]);
        SizeBox.SelectedIndex = IndexOf(Sizes, _choices.IsGif ? _choices.GifWidth : _choices.Height);
        RateBox.Items.Clear();
        RateBox.Items.AddRange([.. FrameRates.Select(rate => (object)rate.Label)]);
        RateBox.SelectedIndex = IndexOf(FrameRates, _choices.IsGif ? _choices.GifFramesPerSecond : _choices.FramesPerSecond);
        QualityLabel.Enabled = QualityBox.Enabled = !_choices.IsGif;
        _isReady = wasReady;
    }

    private void Format_Changed(object? sender, EventArgs e)
    {
        // Each radio button raises it; only the one checked counts
        if (!_isReady || sender is RadioButton { Checked: false })
        {
            return;
        }

        _choices = _choices with { IsGif = GifRadio.Checked };
        ShowFormat();
        ShowChoices();
    }

    private void Choice_Changed(object? sender, EventArgs e)
    {
        if (!_isReady)
        {
            return;
        }

        int size = Sizes[Math.Max(0, SizeBox.SelectedIndex)].Value;
        int rate = FrameRates[Math.Max(0, RateBox.SelectedIndex)].Value;
        _choices = _choices.IsGif
            ? _choices with { GifWidth = size, GifFramesPerSecond = rate }
            : _choices with { Height = size, FramesPerSecond = rate };
        _choices = _choices with
        {
            Quality = _dialog.Qualities[Math.Max(0, QualityBox.SelectedIndex)].Value,
            TargetMegabytes = (double)TargetBox.Value,
        };
        ShowChoices();
    }

    // What the choices take at once; measured after a pause, so going through a list measures only where it stops
    private void ShowChoices()
    {
        if (!_isReady)
        {
            return;
        }

        bool fits = !_choices.IsGif && _choices.Quality == VideoSaveQuality.FitSize;
        TargetLabel.Enabled = TargetBox.Enabled = TargetUnitLabel.Enabled = fits;
        _measuring?.Cancel();
        EstimateLabel.Text = _describe(_choices);
        MeasureTimer.Stop();
        MeasureTimer.Start();
    }

    private async void MeasureTimer_Tick(object? sender, EventArgs e)
    {
        MeasureTimer.Stop();
        await MeasureAsync();
    }

    private async Task MeasureAsync()
    {
        // Only cancelled: a measure still running may read its token
        _measuring?.Cancel();
        var measuring = new CancellationTokenSource();
        _measuring = measuring;

        try
        {
            string estimate = await _measure(_choices, measuring.Token);

            if (!measuring.IsCancellationRequested && !IsDisposed)
            {
                EstimateLabel.Text = estimate;
            }
        }
        catch (OperationCanceledException)
        {
            // The choices changed, or the dialog closed
        }
    }

    private void VideoSaveForm_FormClosed(object? sender, FormClosedEventArgs e)
    {
        MeasureTimer.Stop();
        _measuring?.Cancel();
    }
}
