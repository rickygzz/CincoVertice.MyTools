using System.Drawing;
using System.Windows.Forms;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Behaviors;

public class FontSwapTests
{
    [Fact]
    public void AnEqualFont_KeepsTheOneTheBoxHas_SoItsNeverLeftAFreedOne()
    {
        // Arrange: a box, which keeps its own font when given an equal one
        using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-3000, 100) };
        using var box = new RichTextBox();
        form.Controls.Add(box);
        form.Show();
        Font first = FontSwap.Of(box, null, new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel));

        // Act: the same again, then another size
        Font same = FontSwap.Of(box, first, new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel));
        Size measured = TextRenderer.MeasureText("text", box.Font);
        Font larger = FontSwap.Of(box, same, new Font("Segoe UI", 20, FontStyle.Bold, GraphicsUnit.Pixel));

        // Assert: what the box has is what it was given, never freed, and measures
        Assert.Same(first, same);
        Assert.True(measured.Width > 0);
        Assert.Same(larger, box.Font);
        Assert.True(TextRenderer.MeasureText("text", box.Font).Width > measured.Width);
        larger.Dispose();
    }

    [Fact]
    public void AToolbarItem_KeepsItsFontToo()
    {
        // Arrange
        using var strip = new ToolStrip();
        var button = new ToolStripButton("B");
        strip.Items.Add(button);
        Font first = FontSwap.Of(button, null, new Font(strip.Font, FontStyle.Bold));

        // Act
        Font same = FontSwap.Of(button, first, new Font(strip.Font, FontStyle.Bold));

        // Assert
        Assert.Same(first, same);
        Assert.Same(first, button.Font);
        Assert.True(button.Font.SizeInPoints > 0);
        first.Dispose();
    }
}
