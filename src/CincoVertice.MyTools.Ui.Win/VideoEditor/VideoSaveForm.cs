using System.ComponentModel;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.Win.Behaviors;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

/// <summary>
///     How to save: the picture's size and frame rate, and for an MP4 its quality or a size to fit in. The line under
///     them says how large the result would be: at once what the presenter's describe says, then, after a pause, what its
///     measure says, cancelled when the choices change again or the dialog closes.
/// </summary>
public partial class VideoSaveForm : Form
{
    private readonly VideoSaveDialogModel _dialog;
    private readonly Func<VideoSaveChoicesModel, string> _describe;
    private readonly Func<VideoSaveChoicesModel, CancellationToken, Task<string>> _measure;
    private readonly bool _isReady;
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
        Text = dialog.IsGif ? "Save as a GIF" : "Save as an MP4";
        AboutLabel.Text = dialog.About;
        SizeBox.Items.AddRange([.. dialog.Sizes.Select(size => (object)size.Label)]);
        RateBox.Items.AddRange([.. dialog.FrameRates.Select(rate => (object)rate.Label)]);
        QualityBox.Items.AddRange([.. dialog.Qualities.Select(quality => (object)quality.Label)]);
        VideoSaveChoicesModel choices = dialog.Choices;
        SizeBox.SelectedIndex = IndexOf(dialog.Sizes, dialog.IsGif ? choices.GifWidth : choices.Height);
        RateBox.SelectedIndex = IndexOf(dialog.FrameRates, dialog.IsGif ? choices.GifFramesPerSecond : choices.FramesPerSecond);
        QualityBox.SelectedIndex = Math.Max(0, dialog.Qualities.Select(quality => quality.Value).ToList().IndexOf(choices.Quality));
        TargetBox.Value = Math.Clamp((decimal)choices.TargetMegabytes, TargetBox.Minimum, TargetBox.Maximum);

        if (dialog.IsGif)
        {
            // A GIF has no quality: the line goes up where it was, and the window is shorter by as much
            int rows = EstimateLabel.Top - QualityLabel.Top;
            QualityLabel.Visible = QualityBox.Visible = TargetLabel.Visible = TargetBox.Visible = TargetUnitLabel.Visible = false;

            foreach (Control control in (Control[])[EstimateLabel, SaveButton, CancelDialogButton])
            {
                control.Top -= rows;
            }

            ClientSize = new Size(ClientSize.Width, ClientSize.Height - rows);
        }

        _isReady = true;
        ShowChoices();
    }

    /// <summary>The choices as they are now.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public VideoSaveChoicesModel Choices
    {
        get
        {
            int size = _dialog.Sizes[Math.Max(0, SizeBox.SelectedIndex)].Value;
            int rate = _dialog.FrameRates[Math.Max(0, RateBox.SelectedIndex)].Value;

            return _dialog.IsGif
                ? _dialog.Choices with { GifWidth = size, GifFramesPerSecond = rate }
                : _dialog.Choices with
                {
                    Height = size,
                    FramesPerSecond = rate,
                    Quality = _dialog.Qualities[Math.Max(0, QualityBox.SelectedIndex)].Value,
                    TargetMegabytes = (double)TargetBox.Value,
                };
        }
    }

    /// <summary>What the line under the choices says; for the tests.</summary>
    internal string Estimate => EstimateLabel.Text;

    /// <summary>The choices' controls; for the tests.</summary>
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

    private void Choice_Changed(object? sender, EventArgs e) => ShowChoices();

    // What the choices take at once; measured after a pause, so going through a list measures only where it stops
    private void ShowChoices()
    {
        if (!_isReady)
        {
            return;
        }

        bool fits = !_dialog.IsGif && _dialog.Qualities[Math.Max(0, QualityBox.SelectedIndex)].Value == VideoSaveQuality.FitSize;
        TargetLabel.Enabled = TargetBox.Enabled = TargetUnitLabel.Enabled = fits;
        _measuring?.Cancel();
        EstimateLabel.Text = _describe(Choices);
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
            string estimate = await _measure(Choices, measuring.Token);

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
