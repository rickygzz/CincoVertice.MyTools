using System.ComponentModel;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.VideoEditor.Services;

namespace CincoVertice.MyTools.Ui.Win.VideoEditor;

/// <summary>
///     What a text over the video says and how it looks: its size, color and dark box. Its times and place are set on
///     the timeline and the picture. Ctrl+Enter is OK, Esc cancels; Enter writes a new line.
/// </summary>
public partial class VideoTextForm : Form
{
    private readonly VideoTextModel _text;
    private string _color;

    public VideoTextForm(VideoTextModel text, bool isNew)
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        DpiFollower.Attach(this, _ => ShowColor());
        _text = text;
        _color = text.Color;
        Text = isNew ? "Add text" : "Change text";
        WordsBox.Text = text.Text.ReplaceLineEndings("\r\n");
        WordsBox.Select(WordsBox.TextLength, 0);
        SizeBox.Value = Math.Clamp((decimal)Math.Round(text.Size * 100), SizeBox.Minimum, SizeBox.Maximum);
        BackgroundBox.Checked = text.HasBackground;
        ShowColor();
    }

    /// <summary>The text as the window has it, with \n for each new line.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public VideoTextModel Result => _text with
    {
        Text = WordsBox.Text.ReplaceLineEndings("\n"),
        Size = Math.Clamp((double)SizeBox.Value / 100, VideoTexts.MinSize, VideoTexts.MaxSize),
        Color = _color,
        HasBackground = BackgroundBox.Checked,
    };

    /// <summary>The text box; for the tests.</summary>
    internal TextBox Box => WordsBox;

    /// <summary>A key pressed, as the window gets it; for the tests.</summary>
    internal bool Press(Keys keyData)
    {
        Message message = default;

        return ProcessCmdKey(ref message, keyData);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Enter))
        {
            DialogResult = DialogResult.OK;

            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    // A swatch of the color on the button
    private void ShowColor()
    {
        int side = LogicalToDeviceUnits(14);
        var swatch = new Bitmap(side, side);

        using (var graphics = Graphics.FromImage(swatch))
        using (var fill = new SolidBrush(VideoTextRenderer.ColorOf(_color)))
        {
            graphics.FillRectangle(fill, 0, 0, side, side);
            graphics.DrawRectangle(Pens.Gray, 0, 0, side - 1, side - 1);
        }

        Image? old = ColorButton.Image;
        ColorButton.Image = swatch;
        old?.Dispose();
    }

    private void ColorButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new ColorDialog { AnyColor = true, Color = VideoTextRenderer.ColorOf(_color), FullOpen = true };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _color = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
            ShowColor();
        }
    }
}
