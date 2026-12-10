using System.ComponentModel;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

/// <summary>
///     What to do with the waits found: speed them up or cut them, how much of each end to keep, and the shortest to
///     change; the line under them says what that would do, as the presenter's describe says it.
/// </summary>
public partial class VideoWaitsForm : Form
{
    // The speeds offered for waits: faster only
    private static readonly double[] _speeds = [.. VideoCuts.Speeds.Where(speed => speed > 1)];

    private readonly Func<VideoWaitOptionsModel, string> _describe;
    private readonly bool _isReady;

    public VideoWaitsForm(VideoWaitOptionsModel options, Func<VideoWaitOptionsModel, string> describe)
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        DpiFollower.Attach(this, _ => { });
        _describe = describe;
        SpeedBox.Items.AddRange([.. _speeds.Select(speed => (object)VideoCuts.FormatSpeed(speed))]);
        int speed = Array.IndexOf(_speeds, options.Speed);
        SpeedBox.SelectedIndex = speed >= 0 ? speed : Array.IndexOf(_speeds, VideoWaitOptionsModel.Default.Speed);
        CutRadio.Checked = options.Cut;
        SpeedUpRadio.Checked = !options.Cut;
        KeepBox.Value = Math.Clamp((decimal)options.Keep.TotalSeconds, KeepBox.Minimum, KeepBox.Maximum);
        MinBox.Value = Math.Clamp((decimal)options.MinLength.TotalSeconds, MinBox.Minimum, MinBox.Maximum);
        _isReady = true;
        ShowDescription();
    }

    /// <summary>The choices as they are now.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public VideoWaitOptionsModel Options => new(
        CutRadio.Checked,
        _speeds[Math.Max(0, SpeedBox.SelectedIndex)],
        TimeSpan.FromSeconds((double)KeepBox.Value),
        TimeSpan.FromSeconds((double)MinBox.Value));

    /// <summary>What the line under the choices says; for the tests.</summary>
    internal string Description => DescriptionLabel.Text;

    /// <summary>The choices' controls; for the tests.</summary>
    internal RadioButton Cut => CutRadio;

    internal NumericUpDown MinLength => MinBox;

    private void Choice_Changed(object? sender, EventArgs e)
    {
        SpeedBox.Enabled = SpeedUpRadio.Checked;
        ShowDescription();
    }

    private void ShowDescription()
    {
        if (_isReady)
        {
            DescriptionLabel.Text = _describe(Options);
        }
    }
}
