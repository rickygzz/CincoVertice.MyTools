using System.Drawing;
using System.Windows.Forms;
using CincoVertice.Common.WinApi.Libs.Enums;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Behaviors;

public sealed class ToolbarIconsTests
{
    [Fact]
    public void DrawGlyph_DrawsTheIconInTheColor()
    {
        // Act
        using Bitmap picture = ToolbarIcons.DrawGlyph(ToolbarGlyphs.Save, 32, Color.Red);

        // Assert
        Color[] ink = [.. Pixels(picture).Where(pixel => pixel.A > 200)];
        Assert.NotEmpty(ink);
        Assert.All(ink, pixel => Assert.True(pixel.R > 200 && pixel.G < 60 && pixel.B < 60, $"{pixel}"));
    }

    /// <summary>The tests' window is at one scaling; the icons were empty at 125% and 150%, and only there.</summary>
    [Theory]
    [InlineData(96)]
    [InlineData(120)]
    [InlineData(144)]
    [InlineData(168)]
    [InlineData(192)]
    [InlineData(216)]
    [InlineData(240)]
    [InlineData(288)]
    public void DrawGlyph_DrawsTheIcon_AtEveryScaling(int dpi)
    {
        // Act
        using Bitmap picture =
            ToolbarIcons.DrawGlyph(ToolbarGlyphs.Save, DpiFollower.Scaled(16, dpi), Color.Black);

        // Assert
        Assert.Contains(Pixels(picture), pixel => pixel.A > 200);
    }

    [Fact]
    public void Attach_ShowsIconsOnly_InTheToolbarsTextColor_AtTheScaling_AndAgainWhenTheColorChanges()
    {
        // Arrange
        using var form = new Form();
        using var bar = new ToolStrip { ForeColor = Color.Black };
        using var save = new ToolStripButton("&Save");
        using var speed = new ToolStripDropDownButton("Speed 2x");
        bar.Items.AddRange([save, speed]);
        form.Controls.Add(bar);
        var icons = new ToolbarIcons { { save, ToolbarGlyphs.Save } };
        icons.Add(speed, ToolbarGlyphs.Stopwatch, keepsText: true);

        // Act
        icons.Attach(form);

        // Assert
        int size = DpiFollower.Scaled(16, form.DeviceDpi);
        Assert.Equal(ToolStripItemDisplayStyle.Image, save.DisplayStyle);
        Assert.Equal(ToolStripItemDisplayStyle.ImageAndText, speed.DisplayStyle);
        Assert.True(save.AutoToolTip);
        Assert.Equal(new Size(size, size), save.Image?.Size);
        Assert.Contains(Pixels((Bitmap)save.Image!), pixel => pixel is { A: > 200, R: < 60, B: < 60 });

        // Act
        bar.ForeColor = Color.White;

        // Assert
        Assert.Contains(Pixels((Bitmap)save.Image!), pixel => pixel is { A: > 200, R: > 200, B: > 200 });
        Assert.DoesNotContain(Pixels((Bitmap)save.Image!), pixel => pixel is { A: > 200, R: < 60 });
    }

    [Fact]
    public void MenuItems_KeepTheirText_AndOneAddedOnceAttachedIsDrawnAtOnce_UntilRemoved()
    {
        // Arrange
        using var menu = new ContextMenuStrip();
        using var open = new ToolStripMenuItem("&Open");
        using var problems = new ToolStripMenuItem("Hotkey &problems (2)...");
        menu.Items.Add(open);
        var icons = new ToolbarIcons { { open, ToolbarGlyphs.Home } };
        icons.Attach(menu);

        // Act
        menu.Items.Add(problems);
        icons.Add(problems, ToolbarGlyphs.Warning);
        Image? drawn = problems.Image;
        icons.Remove(problems);

        // Assert
        Assert.Equal(ToolStripItemDisplayStyle.ImageAndText, open.DisplayStyle);
        Assert.NotNull(open.Image);
        Assert.NotNull(drawn);
        Assert.Null(problems.Image);
    }

    [Fact]
    public void Set_DrawsAnotherGlyph_AsPlayBecomingPause()
    {
        // Arrange
        using var form = new Form();
        using var bar = new ToolStrip();
        using var play = new ToolStripButton("Play");
        bar.Items.Add(play);
        form.Controls.Add(bar);
        var icons = new ToolbarIcons { { play, ToolbarGlyphs.Play } };
        icons.Attach(form);
        Color[] before = Pixels((Bitmap)play.Image!);

        // Act
        icons.Set(play, ToolbarGlyphs.Pause);

        // Assert
        Assert.NotEqual(before, Pixels((Bitmap)play.Image!));
    }

    [Fact]
    public void AltAndALetter_ClickTheButtonShownAsAnIcon_WhichWinFormsLeavesToButtonsShowingText()
    {
        // Arrange
        using var form = new Form
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-3000, -3000),
            ShowInTaskbar = false,
        };
        using var bar = new ToolStrip();
        using var theme = new ToolStripButton("&Dark");
        using var off = new ToolStripButton("&Off") { Enabled = false };
        bar.Items.AddRange([theme, off]);
        form.Controls.Add(bar);
        var icons = new ToolbarIcons { { theme, ToolbarGlyphs.Moon }, { off, ToolbarGlyphs.Close } };
        icons.Attach(form);
        int clicks = 0;
        theme.Click += (_, _) => clicks++;
        form.Show();

        // Act
        bool isD = Send(icons, bar, 'd');
        bool isX = Send(icons, bar, 'x');
        bool isO = Send(icons, bar, 'o');

        // Assert
        Assert.True(isD);
        Assert.False(isX);
        Assert.False(isO);
        Assert.Equal(1, clicks);
    }

    private static bool Send(ToolbarIcons icons, Control target, char letter)
    {
        Message message = Message.Create(target.Handle, (int)WM.WM_SYSCHAR, letter, 0);

        return icons.PreFilterMessage(ref message);
    }

    private static Color[] Pixels(Bitmap picture) =>
    [
        .. Enumerable.Range(0, picture.Width * picture.Height)
            .Select(i => picture.GetPixel(i % picture.Width, i / picture.Width)),
    ];
}
