using System.Drawing;
using System.Windows.Forms;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Behaviors;

public sealed class DarkToolStripsTests
{
    [Fact]
    public void Dark_DrawsBarsAndDropDownsDark_AndLight_AsWindowsDoes()
    {
        // Arrange
        using var bar = new ToolStrip();
        using var button = new ToolStripDropDownButton("&View");
        bar.Items.Add(button);

        // Act
        DarkToolStrips.Apply(isDark: true, bar, button.DropDown);

        // Assert
        foreach (ToolStrip strip in new[] { bar, button.DropDown })
        {
            Assert.IsType<DarkToolStripRenderer>(strip.Renderer);
            Assert.Equal(DarkColorTable.Background, strip.BackColor);
            Assert.Equal(DarkColorTable.Text, strip.ForeColor);
        }

        // Act
        DarkToolStrips.Apply(isDark: false, bar, button.DropDown);

        // Assert
        foreach (ToolStrip strip in new[] { bar, button.DropDown })
        {
            Assert.Equal(ToolStripRenderMode.ManagerRenderMode, strip.RenderMode);
            Assert.Equal(SystemColors.ControlText, strip.ForeColor);
        }
    }
}
