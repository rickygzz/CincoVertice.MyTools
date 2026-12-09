using CincoVertice.MyTools.Ui.VideoEditor.Services;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

/// <summary>
///     A time, written 1:05.25, that its arrows (or Up and Down) step a frame at a time, and that can be typed as
///     seconds, m:ss or h:mm:ss (<see cref="VideoCuts.TryParse"/>). Its value is in seconds; only what the user does
///     raises <see cref="TimeEntered"/>, never <see cref="ShowTime"/>.
/// </summary>
public sealed class VideoTimeBox : NumericUpDown
{
    private bool _isShowing;

    public VideoTimeBox()
    {
        DecimalPlaces = 3;
        Increment = 1m / 30;
        Maximum = 0;
        TextAlign = HorizontalAlignment.Right;
    }

    /// <summary>Raised with the time the user typed or stepped to.</summary>
    public event EventHandler<TimeSpan>? TimeEntered;

    /// <summary>The time shown.</summary>
    public TimeSpan Time => TimeSpan.FromTicks((long)(Value * TimeSpan.TicksPerSecond));

    /// <summary>Shows this time, unless the user is typing one.</summary>
    public void ShowTime(TimeSpan time)
    {
        if (UserEdit)
        {
            return;
        }

        Show(() => Value = Math.Clamp(SecondsOf(time), Minimum, Maximum));
    }

    /// <summary>The longest time, and how far an arrow steps: one frame.</summary>
    public void ShowLimits(TimeSpan length, double framesPerSecond) => Show(() =>
    {
        Maximum = SecondsOf(length);
        Increment = framesPerSecond > 0 ? Math.Round(1m / (decimal)framesPerSecond, 6) : 1m / 30;
    });

    /// <summary>Types this text and presses Enter, as the user would; for tests.</summary>
    internal void Type(string text)
    {
        // Set in code, the text counts as typed and is read at once, as Enter would
        Text = text;

        if (UserEdit)
        {
            ValidateEditText();
        }
    }

    protected override void OnValueChanged(EventArgs e)
    {
        base.OnValueChanged(e);

        if (!_isShowing)
        {
            TimeEntered?.Invoke(this, Time);
        }
    }

    // ChangingText first, as NumericUpDown's own does: otherwise the text set counts as the user's typing
    protected override void UpdateEditText()
    {
        ChangingText = true;
        Text = VideoCuts.FormatPrecise(Time);
    }

    // Digits, the point (either one) and the colon; NumericUpDown's own refuses the colon
    protected override void OnTextBoxKeyPress(object? source, KeyPressEventArgs e)
    {
        e.Handled = !(char.IsDigit(e.KeyChar) || e.KeyChar is ':' or '.' or ',' || char.IsControl(e.KeyChar));
    }

    // A time typed: read as the editor writes it; anything else puts back the time it had
    protected override void ValidateEditText()
    {
        if (UserEdit && VideoCuts.TryParse(Text, out TimeSpan time))
        {
            UserEdit = false;
            decimal value = Math.Clamp(SecondsOf(time), Minimum, Maximum);

            // The same value raises nothing, but a time typed is entered all the same
            if (value == Value)
            {
                TimeEntered?.Invoke(this, Time);
            }
            else
            {
                Value = value;
            }
        }

        UserEdit = false;
        UpdateEditText();
    }

    private static decimal SecondsOf(TimeSpan time) => Math.Max(0, (decimal)time.Ticks / TimeSpan.TicksPerSecond);

    private void Show(Action change)
    {
        _isShowing = true;

        try
        {
            change();
        }
        finally
        {
            _isShowing = false;
        }

        UpdateEditText();
    }
}
